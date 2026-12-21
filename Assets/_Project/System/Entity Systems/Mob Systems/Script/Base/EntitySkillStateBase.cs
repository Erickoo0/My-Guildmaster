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
	private const float INSTANT_CAST_TOTAL_DURATION = 0.5f;

	[Header("Attack Meta Data")]
	[SerializeField, SkillIDSelector] protected string _skillID;
	[Tooltip("Short cooldown applied if this mob's cast windup is interrupted by knockback (prevents instant re-cast spam).")]
	[SerializeField, Min(0f)] protected float _interruptCooldown = 1.5f;
	[Tooltip("Locks aim direction this many seconds before the trigger frame so players can fairly sidestep attacks.")]
	[SerializeField, Min(0f)] protected float _aimLockBeforeTrigger = 0.25f;

	protected float DefaultDetectionLostRange;
	protected bool HasLockedTargetPosition;
	protected bool HasTriggered;
	protected bool IsCasting;
	protected Vector3 LockedTargetPosition;
	protected SkillData SkillDataSource;
	protected Vector2 SkillDirection;
	protected SkillTree SkillTree; // Usually null for non-player entities

	private bool _hasOverriddenTargetRange;
	private bool _wasInterrupted;
	private float _windupRemainingTimer;

	protected bool IsAimLocked => HasTriggered || (_aimLockBeforeTrigger > 0f && _windupRemainingTimer <= _aimLockBeforeTrigger);
	public SkillDataInstance SkillDataInstance { get; private set; }
	public float SelectionWeight => SkillDataSource != null ? SkillDataSource.SelectionWeight : 0f;

	#region UNITY_LIFECYCLE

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


	public void OnDestroy() => EventBus.OnSkillTreeLedgerChanged -= HandleSkillTreeLedgerChanged;

	public override void Enter()
	{
		controller.EntityAnimator.OnAnimationEventRequested += HandleAnimationEvent;

		HasLockedTargetPosition = false;
		HasTriggered = false;
		IsCasting = false;
		_hasOverriddenTargetRange = false;
		_wasInterrupted = false;
		_windupRemainingTimer = 0f;

		// 1. Abort safely if skill data was not resolved
		if (SkillDataSource == null || SkillDataInstance == null)
		{
			Debug.LogWarning($"EntitySkillStateBase: SkillData is null for {controller.gameObject.name}");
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

		if (controller.Rigidbody2D != null)
			controller.Rigidbody2D.linearVelocity = Vector2.zero;

		// 3. Temporarily widen target lost range so the mob finishes its committed attack
		DefaultDetectionLostRange = controller.TargetLostRadius;
		controller.TargetLostRadius = DefaultDetectionLostRange*4f;
		_hasOverriddenTargetRange = true;

		// 4. Face the target before starting the directional skill animation
		TryUpdateAttackDirection();
		controller.EntityAnimator?.FaceDirection(SkillDirection);
		controller.EntityMover?.SetMoveDirection(Vector2.zero);

		// 5. Play the weight-based attack clip
		bool isInstantCast = SkillDataInstance.CastTime <= 0f;
		SkillAnimationWeight targetWeight = isInstantCast ? SkillAnimationWeight.Light : SkillDataInstance.AnimationWeight;
		controller.EntityAnimator?.PlayAttackAnimation(targetWeight);

		float castSpeedMultiplier = ComputeAnimationSpeedMultiplier(isInstantCast);
		controller.EntityAnimator?.SetAnimatorSpeed(castSpeedMultiplier);

		// Compute remaining windup duration so aim locks cleanly at _aimLockBeforeTrigger seconds before trigger
		float clipEventTime = controller.EntityAnimator != null ? controller.EntityAnimator.GetCurrentClipEventTime() : 0f;
		_windupRemainingTimer = isInstantCast
			? (castSpeedMultiplier > 0f ? clipEventTime/castSpeedMultiplier : INSTANT_CAST_TOTAL_DURATION)
			: SkillDataInstance.CastTime;

		// 6. Show cast bar UI if configured for this skill
		if (SkillDataInstance.DisplayCastBar && !isInstantCast)
		{
			IsCasting = true;
			controller.SkillController.CastBar?.BeginCast(SkillDataInstance.CastTime, SkillDataInstance.Name);
		}
	}

	public override void Update()
	{
		if (SkillDataInstance == null)
			return;

		// 1. Hide cast bar once the attack animation event has fired
		if (HasTriggered && IsCasting)
		{
			IsCasting = false;
			controller.SkillController.CastBar?.StopCast();
		}

		// 2. Return directly to Chase (or Idle if target lost) once the animation finishes
		if (!controller.EntityAnimator.IsAttackAnimationActive)
		{
			stateMachine.ChangeState(controller.GetPostActionState());
			return;
		}

		// 3. Interrupt windup into Chase if knocked back
		if (!HasTriggered && !SkillDataInstance.IsUninterruptible
			&& controller.EntityMover != null && controller.EntityMover.IsKnockedBack)
		{
			_wasInterrupted = true;
			stateMachine.ChangeState(controller.GetPostActionState());
			return;
		}

		// 4. Track the target during early windup, then lock aim for the final _aimLockBeforeTrigger seconds
		if (!HasTriggered)
		{
			_windupRemainingTimer -= Time.deltaTime;
			if (!IsAimLocked)
				TryUpdateAttackDirection();
		}
		controller.EntityAnimator.FaceDirection(SkillDirection);
	}

	public override void Exit()
	{
		controller.EntityAnimator.OnAnimationEventRequested -= HandleAnimationEvent;

		// 1. Stop any active cast bar display
		IsCasting = false;
		controller.SkillController.CastBar?.StopCast();

		// 2. Restore normal animator speed, exit the skill clip, and clear any spell particle sprites
		controller.EntityAnimator.StopAttackAnimation();

		// 3. Re-orient toward the target on exit
		if (TryUpdateAttackDirection())
		{
			controller.EntityAnimator.FaceDirection(SkillDirection);
			controller.EntityAnimator.Animator.Update(0f);
		}

		// 4. Restore the original target leash range if Enter() overrode it
		if (_hasOverriddenTargetRange)
		{
			controller.TargetLostRadius = DefaultDetectionLostRange;
			_hasOverriddenTargetRange = false;
		}

		// 5. Trigger full cooldown if executed, or brief recovery cooldown if interrupted by knockback
		if (HasTriggered)
		{
			controller.SkillController.TriggerSkillCooldown(_skillID);
		} else if (_wasInterrupted && _interruptCooldown > 0f)
		{
			float recoveryDuration = SkillDataInstance != null && SkillDataInstance.Cooldown > 0f
				? Mathf.Min(SkillDataInstance.Cooldown, _interruptCooldown)
				: _interruptCooldown;
			controller.SkillController.TriggerSkillCooldownOverride(_skillID, recoveryDuration);
		}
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
	/// Updates <see cref="SkillDirection"/> and <see cref="LockedTargetPosition"/> toward the controller's current target.
	/// Returns false if no target is assigned.
	/// </summary>
	protected bool TryUpdateAttackDirection()
	{
		if (controller.CurrentTarget == null)
			return false;

		LockedTargetPosition = controller.CurrentTarget.position;
		HasLockedTargetPosition = true;

		Vector2 raw = (Vector2)LockedTargetPosition - (Vector2)controller.transform.position;
		if (raw != Vector2.zero)
			SkillDirection = raw.normalized;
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

	#region HELPERS

	/// <summary>
	/// Computes the Animator playback speed multiplier for this skill.
	/// Instant casts scale the entire clip to finish in INSTANT_CAST_TOTAL_DURATION;
	/// normal casts scale the clip so its RequestAnimationEvent trigger frame lands at exactly CastTime.
	/// </summary>
	private float ComputeAnimationSpeedMultiplier(bool isInstantCast)
	{
		if (isInstantCast)
		{
			float clipLength = controller.EntityAnimator.GetCurrentClipLength();
			return clipLength > 0f ? clipLength/INSTANT_CAST_TOTAL_DURATION : 1f;
		}

		float eventTime = controller.EntityAnimator.GetCurrentClipEventTime();
		return eventTime > 0f ? eventTime/SkillDataInstance.CastTime : 1f;
	}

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
