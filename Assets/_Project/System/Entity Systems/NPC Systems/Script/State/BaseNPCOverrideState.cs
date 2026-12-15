using System;
using System.Collections.Generic;
using UnityEngine;
/// <summary>
/// Base class for conditional quest/event override states that temporarily take priority over an NPC's normal daily schedule.
/// Navigates to override target POIs, holds Position on arrival, and optionally locks interaction or sets a game flag.
/// </summary>
[Serializable]
public abstract class BaseNPCOverrideWanderState : BaseNPCWanderState, IStateOverrider
{
	[Header("Requirements")]
	[SerializeReference, SubclassSelector]
	public List<Requirement> requirements = new List<Requirement>();

	[Header("Target Destinations")]
	[HierarchySelector(typeof(PointOfInterest))]
	public List<string> targetPOIList = new List<string>();

	[Header("Override Dialogue Data")]
	[SerializeField] private DialogueGroup dialogueGroup;
	[SerializeField] private string[] speechBubbleDialogue;
	[SerializeField] private int priority = 10; // Higher priority overrides are evaluated first
	[SerializeField] private bool disableInteractionWhileMoving = false;

	[Header("Arrival Event Logic")]
	[SerializeField] private bool setFlagOnArrival = false;
	[SerializeField] private GameFlagSo arrivalFlag;

	private bool _isStateFinished = false;

	public int Priority => priority;

	#region PUBLIC_API

	public DialogueGroup GetDialogueGroup() => dialogueGroup;

	public string[] GetSpeechBubbles() => speechBubbleDialogue;

	/// <summary>
	/// Returns true when all configured RequirementsList are met and this override has not been permanently finished.
	/// </summary>
	public virtual bool EvaluateRequirements()
	{
		// 1. Keep the override dormant if no RequirementsList are configured or it has finished permanently
		if (_isStateFinished || requirements == null || requirements.Count == 0)
			return false;

		// 2. Verify every configured requirement is satisfied
		foreach (Requirement req in requirements)
		{
			if (req == null) continue;
			if (!req.IsMet()) return false;
		}

		return true;
	}

	/// <summary>
	/// Enters the override state and optionally disables interaction while traveling to the target POI.
	/// </summary>
	public override void Enter()
	{
		base.Enter();

		// Optionally disable player interaction while the NPC travels to the override spot
		if (disableInteractionWhileMoving)
			controller.IsInteractable = false;
	}

	/// <summary>
	/// Exits the override state and restores player interaction.
	/// </summary>
	public override void Exit()
	{
		base.Exit();

		// Guarantee interaction is restored if the override is interrupted before arrival
		controller.IsInteractable = true;
	}

	#endregion

	#region PROTECTED_OVERRIDES

	protected override List<string> GetPOITargetIDs() => targetPOIList;

	/// <summary>
	/// Continues across transit doorways until reaching the final override POI, then holds Position instead of entering IdleState.
	/// </summary>
	protected override void OnReachedDestination()
	{
		if (_selectedPOI == null) return;

		// 1. Run shared teleport or location/facing arrival logic
		ProcessPOIArrival();

		// 2. If we arrived at an intermediate transit door, continue walking toward the final destination
		if (_isMovingToTransit)
		{
			_isMovingToTransit = false;
			SetNewDestination();
			return;
		}

		// 3. Stop pathfinding and clear destination so Update stops re-firing arrival every frame
		_selectedPOI = null;
		if (controller.aiLerp != null)
		{
			controller.aiLerp.canSearch = false;
			controller.aiLerp.canMove = false;
		}

		controller.EntityMover?.SetMoveDirection(Vector2.zero);
		controller.EntityAnimator?.SetMoveAnimation(Vector2.zero);

		// 4. Restore interaction if it was disabled while moving
		if (disableInteractionWhileMoving)
			controller.IsInteractable = true;

		// 5. Trigger optional arrival game flag
		if (setFlagOnArrival && arrivalFlag != null && GameFlagManager.Instance != null)
			GameFlagManager.Instance.SetGameFlag(arrivalFlag, true);
	}

	/// <summary>
	/// Exits this override state and returns the NPC to their scheduled state.
	/// </summary>
	protected void FinishOverride(bool disablePermanently = false)
	{
		if (disablePermanently)
			_isStateFinished = true;

		controller.ClearOverrideState();
	}

	#endregion
}
