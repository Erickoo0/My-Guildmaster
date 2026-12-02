using System;
using System.Collections.Generic;
using UnityEngine;
/// <summary>
/// Identifies the type of station or task a worker is currently assigned to.
/// </summary>
public enum WorkerAssignmentType
{
	None,
	Alchemy,
	Crafting,
	Research,
	Cooking,
	TrainingRoom,
	Mine,
	Lumbermill,
	Farm,
	DungeonTeam,
	SkillResearch
}

/// <summary>
/// Tracks a worker's availability and assignment state.
/// Upkeep penalties (IsHungry, IsUnpaid) are tracked independently on WorkerHired.
/// </summary>
public enum WorkerStatus
{
	Available,
	Assigned,
	Unavailable
}

/// <summary>
/// Manages the worker system.
/// Handles recruitment, worker roster, station assignments, daily upkeep, and work speed multipliers.
/// </summary>
public class WorkerManager : MonoBehaviour
{

	[Header("References")]
	[SerializeField] private WorkerGenerationProfile _workerGenerationProfile;

	[Header("Worker NPC Spawning")]
	[SerializeField] private NPCController _workerNpcPrefab;
	[SerializeField] private Transform _spawnedWorkersParent;
	[HierarchySelector(typeof(PointOfInterest))]
	[SerializeField] private string _workerSpawnPOIId = "POI_Guild_Player_Interior_Entrance";
	[SerializeField] private GameLocation _defaultSpawnLocation = GameLocation.Guild_Player_Interior;
	[HierarchySelector(typeof(PointOfInterest))]
	[SerializeField] private List<string> _unassignedWorkPOIIds = new List<string>
	{
		"POI_Guild_Player_Interior_Entrance"
	};

	private readonly List<WorkerHired> _hiredWorkersList = new List<WorkerHired>();
	private readonly List<WorkerHired> _recruitPoolList = new List<WorkerHired>();
	private readonly Dictionary<WorkerHired, NPCController> _spawnedWorkerNpcs = new Dictionary<WorkerHired, NPCController>();
	private bool _isConsumingFood;

	private WorkerRecruitGenerator _workerRecruitGenerator;
	public static WorkerManager Instance { get; private set; }

	public int CurrentSustenance { get; private set; }
	public int StoredSustenanceSurplus { get; private set; }
	public IReadOnlyList<WorkerHired> HiredWorkersList => _hiredWorkersList;
	public IReadOnlyList<WorkerHired> RecruitPoolList => _recruitPoolList;

	private void Awake()
	{
		if (Instance != null && Instance != this)
		{
			Destroy(gameObject);
			return;
		}
		Instance = this;

		// Create the recruit generator with the configured generation profile
		_workerRecruitGenerator = new WorkerRecruitGenerator(_workerGenerationProfile);
	}

	private void Start()
	{
		// 1. Subscribe to time, inventory, and worker request events
		EventBus.OnDayChanged += HandleDayChanged;
		EventBus.OnWorkerHireRequested += HireWorker;
		EventBus.OnWorkerReleaseRequested += ReleaseWorker;
		EventBus.OnWorkerAssignRequested += AssignWorker;

		if (ItemStoragePlayer.Instance != null)
			ItemStoragePlayer.Instance.OnSlotUpdated += HandleInventoryChanged;

		// 2. Initialize starting recruits and sustenance totals
		RefreshRecruitPool();
		RecalculateSustenance();
	}

	private void OnDestroy()
	{
		// Unsubscribe from all global and inventory events safely
		EventBus.OnDayChanged -= HandleDayChanged;
		EventBus.OnWorkerHireRequested -= HireWorker;
		EventBus.OnWorkerReleaseRequested -= ReleaseWorker;
		EventBus.OnWorkerAssignRequested -= AssignWorker;

		if (ItemStoragePlayer.Instance != null)
			ItemStoragePlayer.Instance.OnSlotUpdated -= HandleInventoryChanged;
	}

	#region SUSTENANCE_AND_UPKEEP

	private void HandleInventoryChanged(int slotIndex)
	{
		// Avoid recalculating mid-batch while daily upkeep is draining multiple food slots
		if (_isConsumingFood)
			return;

		RecalculateSustenance();
	}

	private void HandleDayChanged(object sender, TimeSpan time)
	{
		// 1. Process daily sustenance and salary upkeep for hired workers
		PayDailyUpkeep();

		// 2. Refresh available recruits for the new day
		RefreshRecruitPool();
	}

	/// <summary>
	/// Recalculates total sustenance available from carried-over surplus plus food in player inventory.
	/// </summary>
	private void RecalculateSustenance()
	{
		int newSustenance = StoredSustenanceSurplus + GetInventoryFoodSustenance();

		if (newSustenance != CurrentSustenance)
		{
			CurrentSustenance = newSustenance;
			EventBus.NotifyTotalSustenanceChanged(CurrentSustenance);
		}
	}

	/// <summary>
	/// Sums the sustenance value of all food items currently stored in player inventory.
	/// </summary>
	private int GetInventoryFoodSustenance()
	{
		if (ItemStoragePlayer.Instance == null)
			return 0;

		int inventorySustenance = 0;

		for (int i = 0; i < ItemStoragePlayer.Instance.StorageCapacity; i++)
		{
			ItemInstance item = ItemStoragePlayer.Instance.GetItem(i);
			if (item == null || item.DataSo == null)
				continue;

			if (item.DataSo.TryGetProperty(out ItemPropertyFood foodProperty) && foodProperty.SustenanceValue > 0)
				inventorySustenance += foodProperty.SustenanceValue*item.stackSize;
		}

		return inventorySustenance;
	}

	/// <summary>
	/// Calculates the combined daily salary of all hired workers.
	/// </summary>
	public int GetTotalDailySalary()
	{
		int totalSalary = 0;

		foreach (WorkerHired workerData in _hiredWorkersList)
			totalSalary += workerData.Salary;

		return totalSalary;
	}

	/// <summary>
	/// Calculates the combined daily sustenance required by all hired workers.
	/// </summary>
	public int GetTotalDailySustenance()
	{
		int totalSustenance = 0;

		foreach (WorkerHired workerData in _hiredWorkersList)
			totalSustenance += workerData.SustenanceRequiredPerDay;

		return totalSustenance;
	}

	/// <summary>
	/// Processes daily food and salary upkeep in hired roster order.
	/// Supports partial fulfillment: workers are fed and paid in order until resources run out.
	/// Leftover sustenance from consumed food items carries over in StoredSustenanceSurplus.
	/// </summary>
	private void PayDailyUpkeep()
	{
		// 1. Skip upkeep if there are no hired workers
		if (_hiredWorkersList.Count == 0)
			return;

		// 2. Feed workers in hired roster order using surplus first, then inventory food items
		_isConsumingFood = true;
		for (int i = 0; i < _hiredWorkersList.Count; i++)
		{
			WorkerHired workerData = _hiredWorkersList[i];
			bool wasFed = TryFeedWorker(workerData);
			workerData.SetHungry(!wasFed);
		}
		_isConsumingFood = false;

		// 3. Refresh total sustenance display once after batch food consumption
		RecalculateSustenance();

		// 4. Pay daily salaries in hired roster order using GoldManager
		for (int i = 0; i < _hiredWorkersList.Count; i++)
		{
			WorkerHired workerData = _hiredWorkersList[i];
			bool wasPaid = TryPayWorkerSalary(workerData);
			workerData.SetUnpaid(!wasPaid);
		}

		// 5. Notify UI and listeners that worker upkeep states updated
		EventBus.NotifyWorkerDataChanged();
	}

	private bool TryFeedWorker(WorkerHired workerData)
	{
		int required = workerData.SustenanceRequiredPerDay;
		if (required <= 0)
			return true;

		// 1. Verify combined surplus + inventory food can cover this worker's daily requirement
		int availableSustenance = StoredSustenanceSurplus + GetInventoryFoodSustenance();
		if (availableSustenance < required)
			return false;

		// 2. Consume inventory food items (lowest sustenance value first) until surplus covers requirement
		while (StoredSustenanceSurplus < required)
		{
			if (!TryConsumeLowestValueFoodItem(out int gainedSustenance))
				return false;

			StoredSustenanceSurplus += gainedSustenance;
		}

		// 3. Deduct required sustenance and retain any remainder as carryover surplus
		StoredSustenanceSurplus -= required;
		return true;
	}

	/// <summary>
	/// Consumes one unit of the lowest-sustenance food item in player inventory to minimize excess draw.
	/// </summary>
	private bool TryConsumeLowestValueFoodItem(out int gainedSustenance)
	{
		gainedSustenance = 0;

		if (ItemStoragePlayer.Instance == null)
			return false;

		int bestSlotIndex = -1;
		int lowestFoodValue = int.MaxValue;

		// 1. Find the inventory slot holding the lowest positive SustenanceValue food item
		for (int i = 0; i < ItemStoragePlayer.Instance.StorageCapacity; i++)
		{
			ItemInstance item = ItemStoragePlayer.Instance.GetItem(i);
			if (item == null || item.DataSo == null || item.stackSize <= 0)
				continue;

			if (item.DataSo.TryGetProperty(out ItemPropertyFood foodProperty)
				&& foodProperty.SustenanceValue > 0
				&& foodProperty.SustenanceValue < lowestFoodValue)
			{
				lowestFoodValue = foodProperty.SustenanceValue;
				bestSlotIndex = i;
			}
		}

		if (bestSlotIndex < 0)
			return false;

		// 2. Consume 1 item from the selected stack and update player storage
		ItemInstance chosenItem = ItemStoragePlayer.Instance.GetItem(bestSlotIndex);
		if (chosenItem.stackSize > 1)
		{
			chosenItem.stackSize -= 1;
			ItemStoragePlayer.Instance.SetItem(bestSlotIndex, chosenItem);
		} else
		{
			ItemStoragePlayer.Instance.SetItem(bestSlotIndex, null);
		}

		gainedSustenance = lowestFoodValue;
		return true;
	}

	private bool TryPayWorkerSalary(WorkerHired workerData)
	{
		if (workerData.Salary <= 0)
			return true;

		if (GoldManager.Instance == null)
			return false;

		return GoldManager.Instance.TrySpendGold(workerData.Salary);
	}

	#endregion

	#region RECRUITMENT_AND_ASSIGNMENT

	/// <summary>
	/// Clears and regenerates the recruit pool from the configured WorkerGenerationProfile.
	/// </summary>
	public void RefreshRecruitPool()
	{
		// 1. Clear existing recruit pool
		_recruitPoolList.Clear();

		if (_workerGenerationProfile == null)
		{
			Debug.LogWarning("WorkerManager: No WorkerGenerationProfile assigned.");
			EventBus.NotifyWorkerDataChanged();
			return;
		}

		// 2. Generate a new batch of recruits and populate the pool
		List<WorkerHired> generatedRecruitsList = _workerRecruitGenerator.GenerateRecruitPool();
		foreach (WorkerHired workerData in generatedRecruitsList)
		{
			if (workerData != null)
				_recruitPoolList.Add(workerData);
		}

		// 3. Notify UI and listeners that the recruit pool updated
		EventBus.NotifyWorkerDataChanged();
	}

	/// <summary>
	/// Spends gold for the recruit's HireCost, moves them into the hired roster, and spawns their world NPC.
	/// </summary>
	public void HireWorker(WorkerHired workerHired)
	{
		if (workerHired == null || !_recruitPoolList.Contains(workerHired))
			return;

		// 1. Deduct hiring cost via GoldManager before finalizing hire
		if (workerHired.HireCost > 0)
		{
			if (GoldManager.Instance == null || !GoldManager.Instance.TrySpendGold(workerHired.HireCost))
			{
				Debug.Log($"WorkerManager: Not enough gold to hire {workerHired.WorkerName} (Cost: {workerHired.HireCost}g).");
				return;
			}
		}

		// 2. Move worker from recruit pool to hired roster
		_recruitPoolList.Remove(workerHired);
		_hiredWorkersList.Add(workerHired);

		// 3. Spawn the worker's physical NPC inside the guild
		SpawnWorkerNpc(workerHired);

		// 4. Notify listeners that worker lists changed
		EventBus.NotifyWorkerDataChanged();
	}

	/// <summary>
	/// Unassigns a hired worker from any active station, despawns their NPC, and removes them from the roster.
	/// </summary>
	public void ReleaseWorker(WorkerHired workerHired)
	{
		if (workerHired == null || !_hiredWorkersList.Contains(workerHired))
			return;

		// 1. Unassign the worker from their current station
		workerHired.AssignWorker(null);

		// 2. Despawn the worker's world NPC
		DespawnWorkerNpc(workerHired);

		// 3. Remove the worker from the hired roster
		_hiredWorkersList.Remove(workerHired);

		// 4. Notify listeners that worker lists changed
		EventBus.NotifyWorkerDataChanged();
	}

	/// <summary>
	/// Assigns a hired worker to a station (or unassigns them when station is null),
	/// updates their NPC's work POIs, and broadcasts the update.
	/// </summary>
	public void AssignWorker(WorkerHired workerHired, IWorkerStation station)
	{
		if (workerHired == null || !_hiredWorkersList.Contains(workerHired))
			return;

		if (workerHired.AssignWorker(station))
		{
			SyncWorkerNpcWorkPOIs(workerHired);
			EventBus.NotifyWorkerDataChanged();
		}
	}

	/// <summary>
	/// Unassigns all workers currently assigned to a station (e.g., when that station is destroyed),
	/// redirects their NPCs back to unassigned guild POIs, and broadcasts a single worker data update.
	/// </summary>
	public void UnassignWorkersFromStation(IWorkerStation station)
	{
		if (station == null || station.WorkerCurrentCount == 0)
			return;

		// 1. Unassign workers in reverse order while mutating the station's assigned list
		bool anyUnassigned = false;
		for (int i = station.AssignedWorkersList.Count - 1; i >= 0; i--)
		{
			WorkerHired worker = station.AssignedWorkersList[i];
			if (worker != null && worker.AssignWorker(null))
			{
				SyncWorkerNpcWorkPOIs(worker);
				anyUnassigned = true;
			}
		}

		// 2. Broadcast a single update if at least one worker was unassigned
		if (anyUnassigned)
			EventBus.NotifyWorkerDataChanged();
	}

	#endregion

	#region WORKER_NPC_MANAGEMENT

	/// <summary>
	/// Returns the active world NPCController for the given hired worker, or null if not spawned.
	/// </summary>
	public NPCController GetWorkerNpc(WorkerHired workerHired)
	{
		if (workerHired == null)
			return null;

		return _spawnedWorkerNpcs.TryGetValue(workerHired, out NPCController npc) ? npc : null;
	}

	/// <summary>
	/// Instantiates the generic worker NPC prefab at the guild entrance POI and initializes their identity and schedule.
	/// </summary>
	private void SpawnWorkerNpc(WorkerHired workerHired)
	{
		if (workerHired == null)
			return;

		if (_workerNpcPrefab == null)
		{
			Debug.LogWarning("WorkerManager: No worker NPC prefab assigned. Skipping NPC spawn.");
			return;
		}

		// 1. Resolve spawn position and GameLocation from the configured guild entrance POI
		Vector3 spawnPosition = transform.position;
		GameLocation spawnLocation = _defaultSpawnLocation;

		PointOfInterest spawnPoi = POIRegistry.GetPOIByID(_workerSpawnPOIId);
		if (spawnPoi != null)
		{
			spawnPosition = spawnPoi.transform.position;
			spawnLocation = spawnPoi.Location;
		} else
		{
			Debug.LogWarning($"WorkerManager: Spawn POI '{_workerSpawnPOIId}' not found in POIRegistry. Falling back to WorkerManager position.");
		}

		// 2. Instantiate the worker NPC prefab and set up world placement
		NPCController workerNpc = Instantiate(_workerNpcPrefab, spawnPosition, Quaternion.identity, _spawnedWorkersParent);
		workerNpc.gameObject.name = $"Worker_{workerHired.WorkerName}";
		workerNpc.currentLocation = spawnLocation;

		if (workerNpc.aiLerp != null)
			workerNpc.aiLerp.Teleport(spawnPosition);

		// 3. Apply the generated worker's name and portrait to the NPC component
		if (workerNpc.TryGetComponent(out Npc npcComponent))
			npcComponent.InitializeIdentity(workerHired.WorkerName, workerHired.WorkerPortrait);

		// 4. Register the spawned NPC, assign initial unassigned work POIs, and immediately evaluate current schedule
		_spawnedWorkerNpcs[workerHired] = workerNpc;
		SyncWorkerNpcWorkPOIs(workerHired);
		workerNpc.EvaluateCurrentSchedule();
	}

	/// <summary>
	/// Destroys the spawned NPC GameObject for a released worker and removes it from tracking.
	/// </summary>
	private void DespawnWorkerNpc(WorkerHired workerHired)
	{
		if (workerHired == null || !_spawnedWorkerNpcs.TryGetValue(workerHired, out NPCController workerNpc))
			return;

		_spawnedWorkerNpcs.Remove(workerHired);

		if (workerNpc != null)
			Destroy(workerNpc.gameObject);
	}

	/// <summary>
	/// Updates a hired worker's NPC WorkPOIList to match their assigned station's work POIs
	/// (or falls back to unassigned guild POIs when not assigned to a station).
	/// </summary>
	private void SyncWorkerNpcWorkPOIs(WorkerHired workerHired)
	{
		if (workerHired == null || !_spawnedWorkerNpcs.TryGetValue(workerHired, out NPCController workerNpc) || workerNpc == null)
			return;

		// 1. Prefer the assigned station's work POI array when the worker is assigned to a station with valid POIs
		IReadOnlyList<string> targetWorkPOIs = null;
		if (workerHired.CurrentStation != null
			&& workerHired.CurrentStation.WorkPOIIds != null
			&& workerHired.CurrentStation.WorkPOIIds.Count > 0)
		{
			targetWorkPOIs = workerHired.CurrentStation.WorkPOIIds;
		} else if (_unassignedWorkPOIIds != null && _unassignedWorkPOIIds.Count > 0)
		{
			// 2. Fallback to configured unassigned guild hangout POIs
			targetWorkPOIs = _unassignedWorkPOIIds;
		} else if (!string.IsNullOrEmpty(_workerSpawnPOIId))
		{
			// 3. Final fallback to the guild entrance spawn POI so work state never receives an empty list
			targetWorkPOIs = new List<string>
			{
				_workerSpawnPOIId
			};
		}

		// 4. Push the updated work POIs to the NPC (immediately redirects them if currently on work schedule)
		workerNpc.SetWorkPOIs(targetWorkPOIs);
	}

	#endregion

	#region WORKER_QUERIES_AND_MULTIPLIERS

	/// <summary>
	/// Returns a list of all hired workers currently assigned to stations of the specified type.
	/// </summary>
	public List<WorkerHired> GetWorkersAssignedToStation(WorkerAssignmentType assignmentType)
	{
		List<WorkerHired> assignedWorkersList = new List<WorkerHired>();

		foreach (WorkerHired workerData in _hiredWorkersList)
		{
			if (workerData.AssignmentType == assignmentType)
				assignedWorkersList.Add(workerData);
		}

		return assignedWorkersList;
	}

	/// <summary>
	/// Shared helper that calculates the combined work speed multiplier for any collection of assigned workers.
	/// Used by individual stations (e.g., Alchemy) for per-station speed scaling.
	/// </summary>
	public static float CalculateLocalWorkMultiplier(IReadOnlyList<WorkerHired> assignedWorkersList)
	{
		// 1. Base multiplier with no assigned workers is 1.0
		if (assignedWorkersList == null || assignedWorkersList.Count == 0)
			return 1f;

		// 2. Add each worker's positive work bonus onto the base multiplier
		float totalMultiplier = 1f;
		for (int i = 0; i < assignedWorkersList.Count; i++)
		{
			WorkerHired workerData = assignedWorkersList[i];
			if (workerData != null)
				totalMultiplier += workerData.GetWorkBonus();
		}

		return totalMultiplier;
	}

	/// <summary>
	/// Calculates the combined work speed multiplier across all workers assigned to a global station type
	/// (e.g., Research). Iterates directly to avoid per-frame allocations in Update loops.
	/// </summary>
	public float CalculateGlobalWorkMultiplier(WorkerAssignmentType assignmentType)
	{
		float totalMultiplier = 1f;

		for (int i = 0; i < _hiredWorkersList.Count; i++)
		{
			WorkerHired workerData = _hiredWorkersList[i];
			if (workerData != null && workerData.AssignmentType == assignmentType)
				totalMultiplier += workerData.GetWorkBonus();
		}

		return totalMultiplier;
	}

	#endregion
}
