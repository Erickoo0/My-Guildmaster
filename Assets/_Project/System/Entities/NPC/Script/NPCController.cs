using Pathfinding;
using System;
using System.Collections.Generic;
using UnityEngine;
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

		_scheduleController = GetComponent<NPCScheduleController>();
		_rigidbody2D = GetComponent<Rigidbody2D>();

		aiLerp = GetComponent<AILerp>();
		if (aiLerp != null)
		{
			aiLerp.canMove = false;
			aiLerp.updateRotation = false;
		}

		// Setup all base states
		IdleState?.Setup(this, StateMachine);
		HomeState?.Setup(this, StateMachine);
		SleepState?.Setup(this, StateMachine);
		HobbyState?.Setup(this, StateMachine);
		WorkState?.Setup(this, StateMachine);

		// Setup all override states
		foreach (BaseNPCOverrideWanderState overrideState in dormantOverrideStates)
			overrideState?.Setup(this, StateMachine);
	}

	protected virtual void Start()
	{
		// Start by entering the spawn state only if no scheduled state was set during runtime spawning
		if (StateMachine.CurrentState == null)
			StateMachine.SetupState(IdleState);
	}

	protected override void Update()
	{
		base.Update();

		// If we are currently overriding the schedule, do not evaluate schedule shifts
		if (IsOverrideState) return;

		evaluationTimer += Time.deltaTime;
		if (evaluationTimer >= _evaluationInterval)
		{
			EvaluateOverrideStates();
			evaluationTimer = 0f;
		}
	}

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

	public void EvaluateOverrideStates()
	{
		IStateOverrider highestPriorityOverride = null;

		// Loops through the list of all override states for any valid ones
		// Selects the highest priority one
		foreach (BaseNPCOverrideWanderState overrideState in dormantOverrideStates)
		{
			if (overrideState.EvaluateRequirements())
			{
				if (highestPriorityOverride == null || overrideState.Priority > highestPriorityOverride.Priority)
				{
					highestPriorityOverride = overrideState;
				}
			}
		}

		// If an override state was found, trigger it immediately
		if (highestPriorityOverride != null)
			SetOverrideState(highestPriorityOverride);
	}

	private void SetOverrideState(IStateOverrider newState)
	{
		OverrideState = newState as State;
		StateMachine.ChangeState(OverrideState);
		Debug.Log("NPC is now in override state: " + newState.GetType().Name);
	}

	public void ClearOverrideState()
	{
		Debug.Log("NPC is no longer in override state");
		OverrideState = null;

		// Fallback safely to whatever the schedule says they should be doing right now
		if (_scheduleController != null)
			StateMachine.ChangeState(_scheduleController.CurrentScheduledState);
		else
			StateMachine.ChangeState(IdleState);
	}
}
