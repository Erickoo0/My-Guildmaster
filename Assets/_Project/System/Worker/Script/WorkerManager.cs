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

	private readonly List<WorkerHired> _hiredWorkersList = new List<WorkerHired>();
	private readonly List<WorkerHired> _recruitPoolList = new List<WorkerHired>();

	private WorkerRecruitGenerator _workerRecruitGenerator;
	public static WorkerManager Instance { get; private set; }

	public int CurrentSustenance { get; private set; }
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

	private void HandleInventoryChanged(int slotIndex) => RecalculateSustenance();

	private void HandleDayChanged(object sender, TimeSpan time) => PayDailyUpkeep();

	/// <summary>
	/// Recalculates total sustenance available across all food items in the player's inventory.
	/// </summary>
	private void RecalculateSustenance()
	{
		if (ItemStoragePlayer.Instance == null)
			return;

		int newSustenance = 0;

		// 1. Sum sustenance values of all food items in player storage
		for (int i = 0; i < ItemStoragePlayer.Instance.StorageCapacity; i++)
		{
			ItemInstance item = ItemStoragePlayer.Instance.GetItem(i);
			if (item == null || item.DataSo == null)
				continue;

			if (item.DataSo.TryGetProperty(out ItemPropertyFood foodProperty))
				newSustenance += foodProperty.SustenanceValue*item.stackSize;
		}

		// 2. Broadcast updated sustenance total only if it changed
		if (newSustenance != CurrentSustenance)
		{
			CurrentSustenance = newSustenance;
			EventBus.NotifyTotalSustenanceChanged(CurrentSustenance);
		}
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
	/// Evaluates daily food and salary upkeep for all hired workers and updates their upkeep flags.
	/// </summary>
	private void PayDailyUpkeep()
	{
		// 1. Skip upkeep if there are no hired workers
		if (_hiredWorkersList.Count == 0)
			return;

		// 2. Evaluate sustenance availability and update each worker's hunger flag
		int totalSustenanceRequired = GetTotalDailySustenance();
		bool hasEnoughSustenance = CurrentSustenance >= totalSustenanceRequired;

		foreach (WorkerHired workerData in _hiredWorkersList)
			workerData.SetHungry(!hasEnoughSustenance);

		// 3. TODO: Consume food items from storage when food consumption is implemented

		// 4. TODO: Check player gold, pay daily salary, and update workerData.SetUnpaid(...)

		// 5. Notify listeners that worker states may have changed
		EventBus.NotifyWorkerDataChanged();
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
	/// Moves a recruit from the recruit pool into the hired worker roster.
	/// </summary>
	public void HireWorker(WorkerHired workerHired)
	{
		if (workerHired == null || !_recruitPoolList.Contains(workerHired))
			return;

		// 1. Move worker from recruit pool to hired roster
		_recruitPoolList.Remove(workerHired);
		_hiredWorkersList.Add(workerHired);

		// 2. Notify listeners that worker lists changed
		EventBus.NotifyWorkerDataChanged();
	}

	/// <summary>
	/// Unassigns a hired worker from any active station and removes them from the roster.
	/// </summary>
	public void ReleaseWorker(WorkerHired workerHired)
	{
		if (workerHired == null || !_hiredWorkersList.Contains(workerHired))
			return;

		// 1. Unassign the worker from their current station
		workerHired.AssignWorker(null);

		// 2. Remove the worker from the hired roster
		_hiredWorkersList.Remove(workerHired);

		// 3. Notify listeners that worker lists changed
		EventBus.NotifyWorkerDataChanged();
	}

	/// <summary>
	/// Assigns a hired worker to a station (or unassigns them when station is null) and broadcasts the update.
	/// </summary>
	public void AssignWorker(WorkerHired workerHired, IWorkerStation station)
	{
		if (workerHired == null || !_hiredWorkersList.Contains(workerHired))
			return;

		if (workerHired.AssignWorker(station))
			EventBus.NotifyWorkerDataChanged();
	}

	/// <summary>
	/// Unassigns all workers currently assigned to a station (e.g., when that station is destroyed)
	/// and broadcasts a single worker data update.
	/// </summary>
	public void UnassignWorkersFromStation(IWorkerStation station)
	{
		if (station == null || station.WorkerCurrentCount == 0)
			return;

		// 1. Copy references before mutating the station's assigned worker list
		bool anyUnassigned = false;
		for (int i = station.AssignedWorkersList.Count - 1; i >= 0; i--)
		{
			WorkerHired worker = station.AssignedWorkersList[i];
			if (worker != null && worker.AssignWorker(null))
				anyUnassigned = true;
		}

		// 2. Broadcast a single update if at least one worker was unassigned
		if (anyUnassigned)
			EventBus.NotifyWorkerDataChanged();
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
