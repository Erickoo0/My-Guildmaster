using System;
using System.Collections.Generic;
using UnityEngine;
/// <summary>
/// Runtime base state for conditional quest/event overrides driven by an <see cref="NpcOverrideStateSo"/> asset.
/// Navigates to the profile's target POIs, holds position on arrival, and optionally locks interaction while moving
/// or sets an arrival flag.
/// </summary>
[Serializable]
public abstract class BaseNPCOverrideWanderState : BaseNPCWanderState, IStateOverrider
{
	private NpcOverrideStateSo _activeOverrideProfile;

	public NpcOverrideStateSo ActiveOverrideProfile => _activeOverrideProfile;
	public int Priority => _activeOverrideProfile != null ? _activeOverrideProfile.Priority : int.MaxValue;

	#region STATE_LIFECYCLE

	/// <summary>
	/// Enters the override state and optionally disables interaction while traveling to the target POI.
	/// </summary>
	public override void Enter()
	{
		base.Enter();

		// Optionally disable player interaction while the NPC travels to the override spot
		if (_activeOverrideProfile != null && _activeOverrideProfile.DisableInteractionWhileMoving && _selectedPOI != null)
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

	#region PUBLIC_API

	/// <summary>
	/// Binds this override state to a new <see cref="NpcOverrideStateSo"/> profile.
	/// </summary>
	public void SetActiveProfile(NpcOverrideStateSo overrideStateProfile)
	{
		_activeOverrideProfile = overrideStateProfile;
		stateName = _activeOverrideProfile != null ? _activeOverrideProfile.OverrideStateName : string.Empty;
		walkInSequence = _activeOverrideProfile != null && _activeOverrideProfile.WalkInSequence;
		_currentPOIIndex = 0;
	}

	public DialogueGroup GetDialogueGroup() => _activeOverrideProfile != null ? _activeOverrideProfile.DialogueGroup : null;

	public string[] GetSpeechBubbles() => _activeOverrideProfile != null ? _activeOverrideProfile.SpeechBubbleDialogue : null;

	public bool AreRequirementsMet() => _activeOverrideProfile != null && _activeOverrideProfile.AreRequirementsMet();

	#endregion

	#region PROTECTED_OVERRIDES

	protected override List<string> GetTargetPOIList() => _activeOverrideProfile != null ? _activeOverrideProfile.TargetPOIList : new List<string>();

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
		if (controller.AiLerp != null)
		{
			controller.AiLerp.canSearch = false;
			controller.AiLerp.canMove = false;
		}

		controller.EntityMover?.SetMoveDirection(Vector2.zero);
		controller.EntityAnimator?.SetMoveAnimation(Vector2.zero);

		// 4. Restore interaction if it was disabled while moving
		if (_activeOverrideProfile != null && _activeOverrideProfile.DisableInteractionWhileMoving)
			controller.IsInteractable = true;

		// 5. Trigger optional arrival game flag
		if (_activeOverrideProfile != null && _activeOverrideProfile.SetFlagOnArrival
			&& _activeOverrideProfile.ArrivalFlag != null && GameFlagManager.Instance != null)
			GameFlagManager.Instance.SetGameFlag(_activeOverrideProfile.ArrivalFlag, true);
	}

	/// <summary>
	/// Exits this override state and returns the NPC to their scheduled state.
	/// </summary>
	protected void FinishOverride() => controller.ClearOverrideState();

	#endregion
}
