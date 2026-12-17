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
/// Core controller for an NPC entity. Owns movement and state references, current world location,
/// schedule POI data, reactive/priority-based <see cref="NpcOverrideStateSo"/> evaluation,
/// mid-dialogue protection, <see cref="NPCRegistry"/> registration, and Save/Load position + location persistence.
/// </summary>
public class NPCController : ControllerBase, ISaveable
{
	private const float EvaluationInterval = 0.5f;

	[Header("Schedule States")]
	[SerializeReference, SubclassSelector] public BaseNPCIdleState IdleState;
	[SerializeReference, SubclassSelector] public BaseNPCHomeState HomeState;
	[SerializeReference, SubclassSelector] public BaseNPCSleepState SleepState;
	[SerializeReference, SubclassSelector] public BaseNPCHobbyState HobbyState;
	[SerializeReference, SubclassSelector] public BaseNPCWorkState WorkState;

	[Header("Override Profiles")]
	[SerializeField] private List<NpcOverrideStateSo> _overrideProfiles = new List<NpcOverrideStateSo>();

	[Header("NPC Schedule")]
	[field: SerializeField] public GameLocationSo CurrentLocation { get; set; }
	[field: SerializeField] public NPCScheduleData NpcScheduleData { get; private set; }

	[Header("Persistence")]
	[Tooltip("Saves and restores this NPC's exact world position and location. Uncheck on spawned worker prefabs.")]
	[SerializeField] private bool _saveWorldPosition = true;
	private DialogueManager _dialogueManager;
	private float _evaluationTimer;
	private bool _isCutsceneHeld;

	private Npc _npc;
	private NPCOverrideState _npcOverrideState;
	private NPCScheduleController _npcScheduleController;
	public AILerp AiLerp { get; private set; }
	public Rigidbody2D Rigidbody2D { get; private set; }
	public IStateOverrider ActiveOverrideState { get; private set; }
	public bool IsInOverrideState => ActiveOverrideState != null;
	public bool IsInteractable { get; set; } = true;
	public IReadOnlyList<NpcOverrideStateSo> OverrideProfiles => _overrideProfiles;
	public bool IsInDialogueWithPlayer
	{
		get
		{
			DialogueManager dialogueManager = _dialogueManager != null ? _dialogueManager : DialogueManager.Instance;
			return _npc != null
				&& dialogueManager != null
				&& dialogueManager.IsDialogueActive
				&& ReferenceEquals(dialogueManager.CurrentSpeaker, _npc);
		}
	}

	public int LoadPriority => 40;

	#region UNITY_LIFECYCLE

	protected override void Awake()
	{
		base.Awake();

		// 1. Cache movement, physics, dialogue, and schedule components
		_npc = GetComponent<Npc>();
		_npcScheduleController = GetComponent<NPCScheduleController>();
		Rigidbody2D = GetComponent<Rigidbody2D>();

		AiLerp = GetComponent<AILerp>();
		if (AiLerp != null)
		{
			AiLerp.canMove = false;
			AiLerp.updateRotation = false;
		}

		// 2. Bind controller and state machine references to all scheduled states
		IdleState?.Setup(this, StateMachine);
		HomeState?.Setup(this, StateMachine);
		SleepState?.Setup(this, StateMachine);
		HobbyState?.Setup(this, StateMachine);
		WorkState?.Setup(this, StateMachine);

		// 3. Create the single reusable runtime override state runner bound to whichever NpcOverrideStateSo wins
		_npcOverrideState = new NPCOverrideState();
		_npcOverrideState.Setup(this, StateMachine);
	}

	private void OnEnable()
	{
		NPCRegistry.Register(this);
		EventBus.OnGameFlagChanged += HandleFlagOrStatChanged;
		EventBus.OnGameStatChanged += HandleFlagOrStatChanged;
		EventBus.OnUpdateQuestRequested += HandleQuestsUpdated;
	}

	protected virtual void Start()
	{
		// 1. Subscribe to dialogue end events so overrides update immediately after speaking
		if (DialogueManager.Instance != null)
		{
			_dialogueManager = DialogueManager.Instance;
			_dialogueManager.OnDialogueEnded += HandleDialogueEnded;
		}

		// 2. Start in IdleState only if no scheduled state was already entered during runtime spawning
		if (StateMachine.CurrentState == null)
			StateMachine.SetupState(IdleState);

		// 3. Evaluate overrides immediately so quest-giver NPCs don't wait 0.5s on startup
		EvaluateOverrideStates();
	}

	private void OnDisable()
	{
		_isCutsceneHeld = false;
		NPCRegistry.Unregister(this);
		EventBus.OnGameFlagChanged -= HandleFlagOrStatChanged;
		EventBus.OnGameStatChanged -= HandleFlagOrStatChanged;
		EventBus.OnUpdateQuestRequested -= HandleQuestsUpdated;
	}

	private void OnDestroy()
	{
		if (_dialogueManager != null)
		{
			_dialogueManager.OnDialogueEnded -= HandleDialogueEnded;
			_dialogueManager = null;
		}
	}

	protected override void Update()
	{
		// Do nothing if game is paused or in a cutscene
		if (PauseManager.IsGamePaused || _isCutsceneHeld) return;

		base.Update();

		// Periodic fallback poll for requirements without EventBus notifications (e.g., RequirementItem)
		_evaluationTimer += Time.deltaTime;
		if (_evaluationTimer >= EvaluationInterval)
		{
			EvaluateOverrideStates();
			_evaluationTimer = 0f;
		}
	}

	protected override void FixedUpdate()
	{
		// Do nothing (skip physics state ticks) while paused or in cutscene
		if (PauseManager.IsGamePaused || _isCutsceneHeld)
			return;

		base.FixedUpdate();
	}

	#endregion

	#region CUTSCENE_HELPERS

	/// <summary>
	/// Immediately warps this NPC to <paramref name="targetPOI"/>, clears velocity/animation,
	/// updates <see cref="CurrentLocation"/>, and faces the POI's configured direction.
	/// When <paramref name="holdInPlace"/> is true, freezes AI wandering until <see cref="ReleaseCutsceneHold"/> is called.
	/// </summary>
	public void TeleportToPOI(PointOfInterest targetPOI, bool holdInPlace = false)
	{
		if (targetPOI == null)
			return;

		// 1. Update Npc location before teleporting so LocationRouter matches new zone
		if (targetPOI.Location != null)
			CurrentLocation = targetPOI.Location;

		// 2. Stop active A* movement and warp cleanly to target POI
		if (AiLerp != null)
		{
			AiLerp.canSearch = false;
			AiLerp.canMove = false;
			AiLerp.Teleport(targetPOI.transform.position);
		} else
		{
			transform.position = targetPOI.transform.position;
		}

		if (Rigidbody2D != null)
			Rigidbody2D.linearVelocity = Vector2.zero;

		// 3. Reset walk animation and orient sprite towards POI's look direction
		EntityMover?.SetMoveDirection(Vector2.zero);
		EntityAnimator?.SetMoveAnimation(Vector2.zero);
		EntityAnimator?.FaceDirection(targetPOI.lookDirection);

		// 4. Freeze AI state ticks until the caller releases the hold
		if (holdInPlace)
			_isCutsceneHeld = true;
	}

	/// <summary>
	/// Releases a cutscene staging hold, evaluates any override profiles unlocked during the cutscene,
	/// and cleanly resumes A* navigation from the NPC's current location.
	/// </summary>
	public void ReleaseCutsceneHold()
	{
		if (!_isCutsceneHeld)
			return;

		_isCutsceneHeld = false;

		if (StateMachine == null)
			return;

		// 1. Capture pre-evaluation state so we know whether EvaluateOverrideStates() already entered a new state
		State previousState = StateMachine.CurrentState;
		NpcOverrideStateSo previousProfile = IsInOverrideState ? _npcOverrideState.ActiveOverrideProfile : null;

		// 2. Re-evaluate override profiles against any flags or quests modified during the cutscene
		EvaluateOverrideStates();

		// If EvaluateOverrideStates() has already assigned an override state to the NPC, then we don't need to do anything
		bool stateChanged = StateMachine.CurrentState != previousState;
		bool profileChanged = IsInOverrideState && _npcOverrideState.ActiveOverrideProfile != previousProfile;
		if (stateChanged || profileChanged)
			return;

		// 3. Re-enter the previous state before NPC entered cutscene so AILerp pathfinding can recalculate and resume cleanly

		// If we were previously in an override state, re-enter it
		if (IsInOverrideState)
			StateMachine.ChangeState(_npcOverrideState);
		else
		{
			// Find the scheduled state based on current time and enter it
			State resumeState = _npcScheduleController != null && _npcScheduleController.CurrentScheduledState != null
				? _npcScheduleController.CurrentScheduledState
				: IdleState;

			if (resumeState != null)
				StateMachine.ChangeState(resumeState);
		}
	}

	#endregion

	#region SAVE_LOAD

	/// <summary>
	/// Serializes this NPC's current world position and active location ID into <paramref name="saveData"/>.
	/// </summary>
	public void PopulateSaveData(SaveData saveData)
	{
		if (saveData == null || !_saveWorldPosition)
			return;

		// 1. Validate this NPC's unique entity ID
		string npcID = GetTargetID();
		if (string.IsNullOrEmpty(npcID))
			return;

		// 2. Guard against duplicate IDs overwriting another NPC's saved record
		for (int i = 0; i < saveData.SavedNpcsList.Count; i++)
		{
			if (saveData.SavedNpcsList[i].NpcID == npcID)
				return;
		}

		// 3. Record world position and zone ID
		saveData.SavedNpcsList.Add(new SavedNpc
		{
			NpcID = npcID,
			Position = transform.position,
			LocationID = CurrentLocation != null ? CurrentLocation.LocationID : string.Empty
		});
	}

	/// <summary>
	/// Restores saved position and zone, refreshes daily dialogues, syncs the schedule, and re-evaluates active overrides.
	/// </summary>
	public void LoadFromSaveData(SaveData saveData)
	{
		// 1. Restore saved world position and zone first so scheduled/override pathfinding starts accurately
		RestoreSavedPositionAndLocation(saveData);

		// 2. Refresh daily dialogues against restored flags and quests
		_npc?.EvaluateDailyDialogue();

		// 3. Sync schedule to the restored WorldTime hour
		_npcScheduleController?.EvaluateCurrentSchedule();

		// 4. Clear any pre-load override and evaluate against restored world state
		if (IsInOverrideState)
			ClearOverrideState();

		EvaluateOverrideStates();
	}

	private void RestoreSavedPositionAndLocation(SaveData saveData)
	{
		if (saveData == null || !_saveWorldPosition || saveData.SavedNpcsList == null)
			return;

		string npcID = GetTargetID();
		if (string.IsNullOrEmpty(npcID))
			return;

		for (int i = 0; i < saveData.SavedNpcsList.Count; i++)
		{
			SavedNpc savedNpc = saveData.SavedNpcsList[i];
			if (savedNpc.NpcID != npcID)
				continue;

			// 1. Restore CurrentLocation so LocationRouter knows which zone this NPC is in
			if (!string.IsNullOrEmpty(savedNpc.LocationID) && LocationManager.Instance != null)
			{
				GameLocationSo restoredLocation = LocationManager.Instance.GetLocationByID(savedNpc.LocationID);
				if (restoredLocation != null)
					CurrentLocation = restoredLocation;
			}

			// 2. Warp cleanly to the saved world position and clear residual velocity/animation
			if (AiLerp != null)
				AiLerp.Teleport(savedNpc.Position);
			else
				transform.position = savedNpc.Position;

			if (Rigidbody2D != null)
				Rigidbody2D.linearVelocity = Vector2.zero;

			EntityMover?.SetMoveDirection(Vector2.zero);
			EntityAnimator?.SetMoveAnimation(Vector2.zero);
			return;
		}
	}

	#endregion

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
		if (!IsInOverrideState && _npcScheduleController != null && _npcScheduleController.CurrentScheduledState == WorkState)
		{
			StateMachine.ChangeState(WorkState);
		}
	}

	/// <summary>
	/// Immediately evaluates the NPC's schedule against the current world time.
	/// </summary>
	public void EvaluateCurrentSchedule()
	{
		_npcScheduleController?.EvaluateCurrentSchedule();
	}

	#endregion

	#region OVERRIDE_STATES

	/// <summary>
	/// Evaluates all configured <see cref="_overrideProfiles"/> and activates, preempts,
	/// or clears the active override state cleanly (lower Priority numbers win, matching ISaveable.LoadPriority).
	/// Skips changes while the player is actively talking to this NPC.
	/// </summary>
	public void EvaluateOverrideStates()
	{
		if (_npcOverrideState == null || StateMachine == null || !gameObject.activeInHierarchy)
			return;

		// 1. Never switch or cancel an override while in dialogue with the player
		if (IsInDialogueWithPlayer || _isCutsceneHeld)
			return;

		// 2. Find the highest-priority override whose requirements pass (lower Priority number wins)
		NpcOverrideStateSo winningProfile = null;
		if (_overrideProfiles != null)
		{
			for (int i = 0; i < _overrideProfiles.Count; i++)
			{
				NpcOverrideStateSo overrideProfile = _overrideProfiles[i];
				if (overrideProfile != null && overrideProfile.AreRequirementsMet())
				{
					if (winningProfile == null || overrideProfile.Priority < winningProfile.Priority)
						winningProfile = overrideProfile;
				}
			}
		}

		// 3. Reconcile winning profile with currently active profile (supports preemption and seamless handoff)
		NpcOverrideStateSo activeProfile = IsInOverrideState ? _npcOverrideState.ActiveOverrideProfile : null;

		if (winningProfile == null)
		{
			if (IsInOverrideState)
				ClearOverrideState();
			return;
		}

		if (winningProfile == activeProfile)
			return;

		_npcOverrideState.SetActiveProfile(winningProfile);
		SetOverrideState(_npcOverrideState);
	}

	/// <summary>
	/// Clears the active override state and returns the NPC to their current scheduled state (or IdleState).
	/// </summary>
	public void ClearOverrideState()
	{
		Debug.Log($"[{gameObject.name}] Exited override state");
		ActiveOverrideState = null;
		_npcOverrideState?.SetActiveProfile(null);

		State fallbackState = _npcScheduleController?.CurrentScheduledState ?? IdleState;
		StateMachine.ChangeState(fallbackState);
	}

	private void SetOverrideState(NPCOverrideState newState)
	{
		ActiveOverrideState = newState;
		StateMachine.ChangeState(newState);
		Debug.Log($"[{gameObject.name}] Entered override profile: {newState.ActiveOverrideProfile?.OverrideStateName}");
	}

	private void HandleFlagOrStatChanged(GameFlagSo _, bool __) => EvaluateOverrideStates();
	private void HandleFlagOrStatChanged(GameStatSo _, int __) => EvaluateOverrideStates();
	private void HandleQuestsUpdated() => EvaluateOverrideStates();

	private void HandleDialogueEnded(ISpeaker endedSpeaker)
	{
		if (_npc != null && ReferenceEquals(endedSpeaker, _npc))
			EvaluateOverrideStates();
	}

	#endregion
}
