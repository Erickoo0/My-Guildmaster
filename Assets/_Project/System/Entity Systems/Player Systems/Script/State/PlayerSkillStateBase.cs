using System;
using UnityEngine;
/// <summary>
/// Base class for all player skill execution states.
/// Handles skill data compilation, cast-speed animation scaling, cast bar management,
/// animation event subscription, and live recompilation when skill tree upgrades change.
/// </summary>
[Serializable]
public abstract class PlayerSkillStateBase : State<ControllerPlayer>
{
	[Header("Spell Meta Data")]
	[SerializeField] protected string _skillID;
	[HideInInspector] public int CurrentSlotIndex = -1;

	protected bool HasTriggered;
	protected bool IsCasting;
	protected SkillData SkillDataSource;
	protected SkillTree SkillTree;

	public SkillDataInstance SkillDataInstance { get; private set; }
	public float MpCost => SkillDataInstance != null ? SkillDataInstance.MpCost : 0f;
	public SkillTree SkillTreeInstance => SkillTree;

	#region SKILL_HOOKS

	/// <summary>
	/// Implemented by concrete player skill states to execute the skill when its animation event fires.
	/// </summary>
	protected abstract void HandleAnimationEvent();

	#endregion

	#region STATE_LIFECYCLE

	public override void Setup(ControllerPlayer controller, StateMachine stateMachine)
	{
		base.Setup(controller, stateMachine);

		EventBus.OnSkillTreeLedgerChanged += HandleSkillTreeLedgerChanged;

		if (controller.SkillController?.SkillDatabase != null)
		{
			// 1. Resolve the base SkillData asset from the database
			SkillDataSource = controller.SkillController.SkillDatabase.GetSkillDataByID<SkillData>(_skillID);
			if (SkillDataSource != null)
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
		if (SkillDataSource == null || SkillDataInstance == null || CurrentSlotIndex == -1)
		{
			Debug.LogWarning($"PlayerSkillStateBase: SkillDataSource or CurrentSlotIndex is invalid for {controller.gameObject.name}");
			stateMachine.ChangeState(controller.IdleState);
			return;
		}

		// 2. Halt movement and immediately transition into the skill animation clip
		controller.EntityMover.SetMoveDirection(Vector2.zero);
		controller.EntityAnimator.SetSpellAnimation(SkillDataInstance.AnimationTag);
		controller.EntityAnimator.animator.Update(0f);

		// 3. Scale animator playback speed so the animation event aligns with CastTime
		float eventTime = controller.EntityAnimator.GetCurrentClipEventTime();
		float castSpeedMultiplier = SkillDataInstance.CastTime > 0f
			? eventTime/SkillDataInstance.CastTime
			: 1f;
		controller.EntityAnimator.animator.speed = castSpeedMultiplier;

		// 4. Begin cast bar feedback if this skill displays a cast bar
		if (SkillDataInstance.DisplayCastBar)
		{
			IsCasting = true;
			controller.SkillController.CastBar?.BeginCast(SkillDataInstance.CastTime, SkillDataInstance.Name);
		}
	}

	public override void Update()
	{
		if (SkillDataInstance == null || CurrentSlotIndex == -1) return;

		// 1. Cancel the cast if the player releases the skill keybind before execution
		if (!HasTriggered && IsCasting)
		{
			if (!controller.SkillController.IsSkillKeyHeld(CurrentSlotIndex))
			{
				controller.SkillController.CastBar?.StopCast();
				stateMachine.ChangeState(controller.IdleState);
				return;
			}
		}

		// 2. Hide the cast bar once the skill's animation event has fired
		if (HasTriggered && IsCasting)
		{
			IsCasting = false;
			controller.SkillController.CastBar?.StopCast();
		}

		// 3. Return to idle once the animation controller clears the skill tag
		if (!controller.EntityAnimator.animator.GetBool(SkillDataInstance.AnimationTag))
			stateMachine.ChangeState(controller.IdleState);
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
