using System;
using UnityEngine;
/// <summary>
/// Base class for all AI entity (mob) skill execution states.
/// Handles skill compilation, pausing pathfinding, temporarily expanding leash range during casts,
/// cast-speed animation scaling, animation event subscription, and cooldown triggering.
/// </summary>
[Serializable]
public abstract class EntitySkillStateBase : EntityActionStateBase
{
	[Header("Attack Meta Data")]
	[SerializeField] protected string _skillID;

	protected float DefaultDetectionLostRange;
	protected bool HasTriggered;
	protected bool IsCasting;
	protected SkillData SkillDataSource;
	protected Vector2 SkillDirection;
	protected SkillTree SkillTree; // Usually null for non-player entities

	private bool _hasOverriddenTargetRange;

	public SkillDataInstance SkillDataInstance { get; private set; }
	public float SelectionWeight => SkillDataSource != null ? SkillDataSource.SelectionWeight : 0f;

	#region STATE_LIFECYCLE

	public override void Setup(ControllerEntity controllerEntity, StateMachine stateMachine)
	{
		base.Setup(controllerEntity, stateMachine);

		EventBus.OnSkillTreeLedgerChanged += HandleSkillTreeLedgerChanged;

		if (controllerEntity.SkillController?.SkillDatabase != null)
		{
			// 1. Resolve the base SkillData asset from the database
			SkillDataSource = controllerEntity.SkillController.SkillDatabase.GetSkillDataByID<SkillData>(_skillID);
			if (SkillDataSource != null)
			{
				// 2. Resolve the optional SkillTree associated with this skill (typically null for mobs)
				SkillTree = controllerEntity.SkillController.SkillTreeDatabase != null
					? controllerEntity.SkillController.SkillTreeDatabase.GetSkillTreeByID(_skillID)
					: null;

				// 3. Compile the runtime SkillDataInstance
				RefreshSkillDataInstance();
			} else
			{
				Debug.LogError($"EntitySkillStateBase: SkillDatabase is missing SkillID {_skillID}");
			}
		} else
		{
			Debug.LogError("EntitySkillStateBase: SkillController or SkillDatabase is null");
		}
	}

	/// <summary>
	/// Unsubscribes from global EventBus notifications when the owning skill controller is destroyed.
	/// </summary>
	public void OnDestroy() => EventBus.OnSkillTreeLedgerChanged -= HandleSkillTreeLedgerChanged;

	public override void Enter()
	{
		controller.EntityAnimator.OnAnimationEventRequested += HandleAnimationEvent;

		HasTriggered = false;
		IsCasting = false;
		_hasOverriddenTargetRange = false;

		// 1. Abort safely if skill data was not resolved
		if (SkillDataSource == null || SkillDataInstance == null)
		{
			Debug.LogWarning($"EntitySkillStateBase: SkillDataSource is null for {controller.gameObject.name}");
			stateMachine.ChangeState(controller.IdleState);
			return;
		}

		// 2. Pause AILerp pathfinding and stop residual rigidbody velocity
		if (controller.AILerp != null)
		{
			controller.AILerp.canSearch = false;
			controller.AILerp.canMove = false;
			controller.AILerp.destination = controller.transform.position;
		}

		if (controller._rigidBody2D != null)
			controller._rigidBody2D.linearVelocity = Vector2.zero;

		// 3. Temporarily widen target lost range so the mob finishes its committed attack
		DefaultDetectionLostRange = controller.TargetLostRange;
		controller.TargetLostRange = DefaultDetectionLostRange*4f;
		_hasOverriddenTargetRange = true;

		// 4. Face the target before starting the directional skill animation
		TryUpdateAttackDirection();
		controller.EntityAnimator.FaceDirection(SkillDirection);

		// 5. Halt EntityMover and force an immediate transition into the skill clip
		controller.EntityMover?.SetMoveDirection(Vector2.zero);
		controller.EntityAnimator.SetSpellAnimation(SkillDataInstance.AnimationTag);
		controller.EntityAnimator.animator.Update(0f);

		// 6. Scale animator playback speed so the animation event aligns with CastTime
		float eventTime = controller.EntityAnimator.GetCurrentClipEventTime();
		float castSpeedMultiplier = SkillDataInstance.CastTime > 0f
			? eventTime/SkillDataInstance.CastTime
			: 1f;
		controller.EntityAnimator.animator.speed = castSpeedMultiplier;

		// 7. Show cast bar UI if configured for this skill
		if (SkillDataInstance.DisplayCastBar)
		{
			IsCasting = true;
			controller.SkillController.CastBar?.BeginCast(SkillDataInstance.CastTime, SkillDataInstance.Name);
		}
	}

	public override void Update()
	{
		if (SkillDataInstance == null) return;

		// 1. Hide cast bar once the attack animation event has fired
		if (HasTriggered && IsCasting)
		{
			IsCasting = false;
			controller.SkillController.CastBar?.StopCast();
		}

		// 2. Return to idle once the animation controller clears the skill bool parameter
		if (!controller.EntityAnimator.animator.GetBool(SkillDataInstance.AnimationTag))
		{
			stateMachine.ChangeState(controller.IdleState);
			return;
		}

		// 3. Interrupt into chase state if knocked back
		if (controller.EntityMover != null && controller.EntityMover.IsKnockedBack)
		{
			stateMachine.ChangeState(controller.ChaseState);
			return;
		}

		// 4. Continue tracking the target during windup before the skill fires
		if (!HasTriggered)
			TryUpdateAttackDirection();
		controller.EntityAnimator.FaceDirection(SkillDirection);
	}

	public override void Exit()
	{
		controller.EntityAnimator.OnAnimationEventRequested -= HandleAnimationEvent;

		// 1. Stop any active cast bar display
		IsCasting = false;
		controller.SkillController.CastBar?.StopCast();

		// 2. Restore normal animator speed, exit the skill animation clip, and clear any spell particle sprites
		controller.EntityAnimator.animator.speed = 1f;
		if (SkillDataInstance != null)
			controller.EntityAnimator.animator.SetBool(SkillDataInstance.AnimationTag, false);
		controller.EntityAnimator.animator.Update(0f);
		controller.EntityAnimator.RequestAnimationCancel();

		// 3. Re-orient toward the target on exit
		if (TryUpdateAttackDirection())
		{
			controller.EntityAnimator.FaceDirection(SkillDirection);
			controller.EntityAnimator.animator.Update(0f);
		}

		// 4. Restore the original target leash range if Enter() overrode it
		if (_hasOverriddenTargetRange)
		{
			controller.TargetLostRange = DefaultDetectionLostRange;
			_hasOverriddenTargetRange = false;
		}

		// 5. Start cooldown only if the skill actually executed
		if (HasTriggered)
			controller.SkillController.TriggerSkillCooldown(_skillID);
	}

	/// <summary>
	/// Returns true if all activation RequirementsList for this skill are currently satisfied.
	/// </summary>
	public bool CheckRequirementsMet(GameObject context) =>
		SkillDataInstance != null && SkillDataInstance.AreRequirementsMet(context);

	#endregion

	#region SKILL_HOOKS

	/// <summary>
	/// Implemented by concrete entity skill states to execute the attack when its animation event fires.
	/// </summary>
	protected abstract void HandleAnimationEvent();

	/// <summary>
	/// Updates <see cref="SkillDirection"/> toward the controller's current target.
	/// Returns false if no target is assigned.
	/// </summary>
	protected bool TryUpdateAttackDirection()
	{
		if (controller.CurrentTarget == null)
			return false;

		SkillDirection = ((Vector2)controller.CurrentTarget.position - (Vector2)controller.transform.position).normalized;
		return true;
	}

	/// <summary>
	/// Builds a <see cref="CombatContext"/> populated with this entity's caster reference,
	/// active skill data, and computed base damage for hitbox-based attacks.
	/// </summary>
	protected CombatContext CreateCombatContext()
	{
		return new CombatContext
		{
			User = controller.gameObject,
			EffectsList = SkillDataInstance.EffectsList,
			SkillDataInstance = SkillDataInstance,
			SkillDamageBase = DamageCalculator.ComputeBaseSkillDamage(SkillDataInstance, controller.StatProvider)
		};
	}

	#endregion

	#region SKILL_DATA

	private void HandleSkillTreeLedgerChanged(string skillDataID)
	{
		if (skillDataID != _skillID) return;
		RefreshSkillDataInstance();
	}

	private void RefreshSkillDataInstance()
	{
		if (SkillDataSource == null) return;

		// Compile with active skill tree modifiers when available, otherwise clone base SkillData
		SkillDataInstance = SkillTree != null
			? SkillTreeCompiler.CompileSkillDataInstance(SkillTree)
			: SkillDataSource.CreateSkillDataInstance();
	}

	#endregion
}
