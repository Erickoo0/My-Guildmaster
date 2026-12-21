using System;
using UnityEngine;
/// <summary>
/// Base class for all player skill execution states.
/// Handles skill compilation, weight-based animation playback, CastTime scaling, instant-cast scaling,
/// hold-to-cast canceling, dash-cancel during windup,and knockback interruption.
/// </summary>
[Serializable]
public abstract class PlayerSkillStateBase : State<ControllerPlayer>
{
	private const float InstantCastTotalDuration = 0.5f;

	[Header("Skill Meta Data")]
	[SerializeField, SkillIDSelector] protected string _skillID;
	[HideInInspector] public int CurrentSlotIndex = -1;
	protected bool HasTriggered;
	protected bool IsCasting;

	protected SkillData SkillData;
	protected SkillTree SkillTree;

	public SkillDataInstance SkillDataInstance { get; private set; }
	public SkillTree SkillTreeInstance => SkillTree;
	public float MpCost => SkillDataInstance != null ? SkillDataInstance.MpCost : 0f;

	#region SKILL_HOOKS

	/// <summary>
	/// Implemented by concrete player skill states to execute the skill when its animation event fires.
	/// </summary>
	protected abstract void HandleAnimationEvent();

	#endregion

	#region UNITY_LIFECYCLE

	public override void Setup(ControllerPlayer controller, StateMachine stateMachine)
	{
		base.Setup(controller, stateMachine);

		EventBus.OnSkillTreeLedgerChanged += HandleSkillTreeLedgerChanged;

		if (controller.SkillController?.SkillDatabase != null)
		{
			// 1. Resolve the base SkillData asset from the database
			SkillData = controller.SkillController.SkillDatabase.GetSkillDataByID<SkillData>(_skillID);
			if (SkillData != null)
			{
				// 2. Resolve the optional SkillTree associated with this skill
				SkillTree = controller.SkillController.SkillTreeDatabase != null
					? controller.SkillController.SkillTreeDatabase.GetSkillTreeByID(_skillID)
					: null;

				// 3. Compile the runtime SkillDataInstance with any active skill tree modifiers
				RefreshSkillDataInstance();
			} else
			{
				Debug.LogError($"PlayerSkillStateBase: SkillDatabase is missing SkillID {_skillID}");
			}
		} else
		{
			Debug.LogError("PlayerSkillStateBase: SkillController or SkillDatabase is null");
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

		// 1. Abort safely if skill metadata or slot binding is missing
		if (SkillData == null || SkillDataInstance == null || CurrentSlotIndex == -1)
		{
			Debug.LogWarning($"PlayerSkillStateBase: SkillData or CurrentSlotIndex is invalid for {controller.gameObject.name}");
			stateMachine.ChangeState(controller.IdleState);
			return;
		}

		// 2. Configure movement: rooted by default, or slow-walk if unlocked via skill tree perk
		if (SkillDataInstance.CastMoveSpeedMultiplier > 0f)
		{
			controller.EntityMover?.SetTemporarySpeedMultiplier(SkillDataInstance.CastMoveSpeedMultiplier);
			controller.EntityMover?.SetMoveDirection(controller.MovementInput);
		} else
		{
			controller.EntityMover?.SetMoveDirection(Vector2.zero);
		}

		// 3. Play the appropriate attack weight clip (instant casts reuse light, scaled to InstantCastTotalDuration time
		bool isInstantCast = SkillDataInstance.CastTime <= 0f;
		SkillAnimationWeight skillWeight = isInstantCast ? SkillAnimationWeight.Light : SkillDataInstance.AnimationWeight;
		controller.EntityAnimator?.PlayAttackAnimation(skillWeight);

		// 4. Scale Animator speed based off CastTime
		float castSpeedMultiplier = ComputeAnimationSpeedMultiplier(isInstantCast);
		controller.EntityAnimator?.SetAnimatorSpeed(castSpeedMultiplier);

		// 5. Display cast bar if set true and not an instant cast
		if (SkillDataInstance.DisplayCastBar && !isInstantCast)
		{
			IsCasting = true;
			controller.SkillController.CastBar?.BeginCast(SkillDataInstance.CastTime, SkillDataInstance.Name);
		}
	}

	public override void Update()
	{
		if (SkillDataInstance == null || CurrentSlotIndex == -1)
			return;

		// 1. Handle windup-only cancelation rules
		if (!HasTriggered)
		{

			// Knockback interupts active casts unless the player has an Uninteruptable skill perk
			if (controller.EntityMover != null && controller.EntityMover.IsKnockedBack && !SkillDataInstance.IsUninterruptible)
			{
				stateMachine.ChangeState(controller.IdleState);
				return;
			}

			// Dashing can immediately cancel cast windup
			if (controller.CanStartDash())
			{
				stateMachine.ChangeState(controller.DashState);
				return;
			}

			// Preserve hold-to-cast behavior. Releasing the skill key cancels cast-bar skills before trigger
			if (IsCasting && !controller.SkillController.IsSkillKeyHeld(CurrentSlotIndex))
			{
				State<ControllerPlayer> cancelNextState = controller.MovementInput != Vector2.zero ? controller.MoveState : controller.IdleState;
				stateMachine.ChangeState(cancelNextState);
				return;
			}
		}

		// 2. Update movement for skills with cast-while-moving perk
		if (SkillDataInstance.CastMoveSpeedMultiplier > 0f)
			controller.EntityMover?.SetMoveDirection(controller.MovementInput);
		else
			controller.EntityMover?.SetMoveDirection(Vector2.zero);

		// 3. Hide the cast bar once the skill's animation event has fired
		if (HasTriggered && IsCasting)
		{
			IsCasting = false;
			controller.SkillController.CastBar?.StopCast();
		}

		// 4. Return to Idle or Move state once full animation finishes
		if (!controller.EntityAnimator.IsAttackAnimationActive)
		{
			State<ControllerPlayer> nextState = controller.MovementInput != Vector2.zero ? controller.MoveState : controller.IdleState;
			stateMachine.ChangeState(nextState);
		}
	}

	public override void Exit()
	{
		controller.EntityAnimator.OnAnimationEventRequested -= HandleAnimationEvent;

		// 1. Stop any active cast bar display
		IsCasting = false;
		controller.SkillController.CastBar?.StopCast();

		// 2. Restores normal movement
		controller.EntityMover?.ClearTemporarySpeedMultiplier();
		controller.EntityMover?.SetMoveDirection(Vector2.zero);

		// 3. Restore normal animator speed, exit the skill clip, and clear any spell particle sprites
		controller.EntityAnimator.StopAttackAnimation();
	}

	#endregion

	#region HELPERS

	private float ComputeAnimationSpeedMultiplier(bool isInstantCast)
	{
		if (isInstantCast)
		{
			float clipLength = controller.EntityAnimator.GetCurrentClipLength();
			return clipLength > 0f ? clipLength/InstantCastTotalDuration : 1f;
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
		if (SkillData == null) return;

		// Compile with active skill tree modifiers when available, otherwise clone base SkillData
		SkillDataInstance = SkillTree != null
			? SkillTreeCompiler.CompileSkillDataInstance(SkillTree)
			: SkillData.CreateSkillDataInstance();
	}

	#endregion
}
