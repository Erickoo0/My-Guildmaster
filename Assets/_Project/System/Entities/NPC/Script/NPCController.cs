using Pathfinding;
using System;
using System.Collections.Generic;
using UnityEngine;
/// <summary>
/// Serialized lists of POI IDs defining where an NPC goes during each daily schedule period.
/// </summary>
[Serializable]
public class NPCScheduleData
{
	[HierarchySelector(typeof(PointOfInterest))]
	public List<string> HomePOIList;
	[HierarchySelector(typeof(PointOfInterest))]
	public List<string> SleepPOIList;
	[HierarchySelector(typeof(PointOfInterest))]
	public List<string> HobbyPOIList;
	[HierarchySelector(typeof(PointOfInterest))]
	public List<string> WorkPOIList;
}

/// <summary>
/// Core controller for an NPC entity. Owns movement/state references, current world location,
/// schedule POI data, and periodic evaluation of high-priority override states.
/// </summary>
public class NPCController : ControllerBase
{
	[Header("Movement Settings")]
	[HideInInspector] public AILerp aiLerp;

	[Header("References")]
	[SerializeReference, SubclassSelector] public BaseNPCIdleState IdleState;
	[SerializeReference, SubclassSelector] public BaseNPCHomeState HomeState;
	[SerializeReference, SubclassSelector] public BaseNPCSleepState SleepState;
	[SerializeReference, SubclassSelector] public BaseNPCHobbyState HobbyState;
	[SerializeReference, SubclassSelector] public BaseNPCWorkState WorkState;
	[SerializeReference, SubclassSelector] public List<BaseNPCOverrideWanderState> dormantOverrideStates = new List<BaseNPCOverrideWanderState>();
	[HideInInspector] public Rigidbody2D _rigidbody2D;

	[Header("NPC Schedule")]
	public GameLocation currentLocation;
	[field: SerializeField] public NPCScheduleData NpcScheduleData { get; private set; }

	[Header("Evaluation timers")]
	[HideInInspector] public float evaluationTimer = 0f;
	private float _evaluationInterval = 0.5f;
	private NPCScheduleController _scheduleController;
	public State OverrideState { get; private set; }
	public bool IsOverrideState => OverrideState != null;

	[Header("NPC Interaction")]
	public bool IsInteractable { get; set; } = true;

	protected override void Awake()
	{
		base.Awake();

		// 1. Cache movement, physics, and schedule components
		_scheduleController = GetComponent<NPCScheduleController>();
		_rigidbody2D = GetComponent<Rigidbody2D>();

		aiLerp = GetComponent<AILerp>();
		if (aiLerp != null)
		{
			aiLerp.canMove = false;
			aiLerp.updateRotation = false;
		}

		// 2. Bind controller and state machine references to all scheduled states
		IdleState?.Setup(this, StateMachine);
		HomeState?.Setup(this, StateMachine);
		SleepState?.Setup(this, StateMachine);
		HobbyState?.Setup(this, StateMachine);
		WorkState?.Setup(this, StateMachine);

		// 3. Bind controller and state machine references to all dormant override states
		foreach (BaseNPCOverrideWanderState overrideState in dormantOverrideStates)
			overrideState?.Setup(this, StateMachine);
	}

	protected virtual void Start()
	{
		// Start in IdleState only if no scheduled state was already entered during runtime spawning
		if (StateMachine.CurrentState == null)
			StateMachine.SetupState(IdleState);
	}

	protected override void Update()
	{
		if (PauseManager.IsGamePaused) return;

		base.Update();

		// Skip override polling while an override state is already active
		if (IsOverrideState) return;

		evaluationTimer += Time.deltaTime;
		if (evaluationTimer >= _evaluationInterval)
		{
			EvaluateOverrideStates();
			evaluationTimer = 0f;
		}
	}

	#region SCHEDULE_MANAGEMENT

	/// <summary>
	/// Replaces this NPC's work POI list with a new set of POI IDs and immediately redirects them
	/// if they are currently scheduled to work.
	/// </summary>
	public void SetWorkPOIs(IReadOnlyList<string> workPoiIds)
	{
		// 1. Ensure schedule data exists and assign a fresh copy so instances never share list references
		if (NpcScheduleData == null)
			NpcScheduleData = new NPCScheduleData();

		NpcScheduleData.WorkPOIList = workPoiIds != null
			? new List<string>(workPoiIds)
			: new List<string>();

		// 2. If the NPC is currently on their work shift and not overridden, re-enter WorkState immediately
		if (!IsOverrideState && _scheduleController != null && _scheduleController.CurrentScheduledState == WorkState)
		{
			StateMachine.ChangeState(WorkState);
		}
	}

	/// <summary>
	/// Immediately evaluates the NPC's schedule against the current world time.
	/// </summary>
	public void EvaluateCurrentSchedule()
	{
		_scheduleController?.EvaluateCurrentSchedule();
	}

	#endregion

	#region OVERRIDE_STATES

	/// <summary>
	/// Checks all dormant override states and activates the highest-priority one whose requirements are met.
	/// </summary>
	public void EvaluateOverrideStates()
	{
		// 1. Find the highest-priority override whose requirements pass
		IStateOverrider highestPriorityOverride = null;
		foreach (BaseNPCOverrideWanderState overrideState in dormantOverrideStates)
		{
			if (overrideState != null && overrideState.EvaluateRequirements())
			{
				if (highestPriorityOverride == null || overrideState.Priority > highestPriorityOverride.Priority)
					highestPriorityOverride = overrideState;
			}
		}

		// 2. Activate the winning override immediately if one was found
		if (highestPriorityOverride != null)
			SetOverrideState(highestPriorityOverride);
	}

	private void SetOverrideState(IStateOverrider newState)
	{
		OverrideState = newState as State;
		StateMachine.ChangeState(OverrideState);
		Debug.Log($"[{gameObject.name}] Entered override state: {newState.GetType().Name}");
	}

	/// <summary>
	/// Clears the active override state and returns the NPC to their current scheduled state (or IdleState).
	/// </summary>
	public void ClearOverrideState()
	{
		Debug.Log($"[{gameObject.name}] Exited override state");
		OverrideState = null;

		State fallbackState = _scheduleController?.CurrentScheduledState ?? IdleState;
		StateMachine.ChangeState(fallbackState);
	}

	#endregion
}
