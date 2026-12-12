using System;
using System.Collections.Generic;
using UnityEngine;
/// <summary>
/// Reusable component that turns any world prop into an assignable worker station.
/// Handles station registration, work POI registration, worker slot management, and per-station speed multipliers.
/// </summary>
[RequireComponent(typeof(UniqueIdentifier))]
public class WorkerStationProp : MonoBehaviour, IWorkerStation
{
	[Header("Worker Station Setup")]
	[SerializeField] private string _stationName = "New Station";
	[SerializeField] private WorkerAssignmentType _stationType;
	[SerializeField] private int _maxWorkerCount = 1;

	[Header("Work Points")]
	[Tooltip("Walkable PointOfInterest spots where assigned workers stand. If left empty, child PointOfInterest components are used automatically.")]
	[SerializeField] private PointOfInterest[] _workPOIs;

	private readonly List<WorkerHired> _assignedWorkersList = new List<WorkerHired>();
	private readonly List<string> _workPOIIds = new List<string>();
	private UniqueIdentifier _uniqueID;

	#region PRIVATE_HELPERS

	private void InitializeWorkPOIs()
	{
		// 1. Clear cached work POI IDs
		_workPOIIds.Clear();

		// 2. Fallback to child PointOfInterest components if _workPOIs was not manually assigned in the Inspector
		PointOfInterest[] pointsToRegister = (_workPOIs != null && _workPOIs.Length > 0)
			? _workPOIs
			: GetComponentsInChildren<PointOfInterest>(true);

		if (pointsToRegister == null || pointsToRegister.Length == 0)
			return;

		// 3. Ensure each POI has a unique non-colliding ID and is registered in POIRegistry
		for (int i = 0; i < pointsToRegister.Length; i++)
		{
			PointOfInterest workPoi = pointsToRegister[i];
			if (workPoi == null)
				continue;

			if (string.IsNullOrEmpty(workPoi.ID) || POIRegistry.IsIDTakenByOther(workPoi.ID, workPoi))
			{
				string uniqueId = $"POI_Station_{_stationType}_{Guid.NewGuid():N}";
				workPoi.SetRuntimeID(uniqueId);
			} else if (workPoi.isActiveAndEnabled && !POIRegistry.IsRegistered(workPoi))
			{
				POIRegistry.Add(workPoi);
			}

			if (!string.IsNullOrEmpty(workPoi.ID))
				_workPOIIds.Add(workPoi.ID);
		}
	}

	#endregion

	#region UNITY_LIFECYCLE

	private void Awake()
	{
		_uniqueID = GetComponent<UniqueIdentifier>();
		InitializeWorkPOIs();
	}

	private void OnEnable()
	{
		// Register immediately so stations respawned by PlacementManager in LoadGame Pass 1
		// are already findable by WorkerManager in LoadGame Pass 2 on the same frame.
		if (WorkerStationRegistry.Instance != null)
			WorkerStationRegistry.Instance.RegisterStation(this);
	}

	private void Start()
	{
		// Safe fallback for pre-placed scene stations whose OnEnable ran before WorkerStationRegistry.Awake
		if (WorkerStationRegistry.Instance != null)
			WorkerStationRegistry.Instance.RegisterStation(this);
	}

	private void OnDestroy()
	{
		// Unassign all workers through WorkerManager so EventBus notifies open UIs and redirects worker NPCs
		if (WorkerManager.Instance != null)
		{
			WorkerManager.Instance.UnassignWorkersFromStation(this);
		} else
		{
			// Fallback during scene teardown if WorkerManager was already destroyed
			for (int i = _assignedWorkersList.Count - 1; i >= 0; i--)
				_assignedWorkersList[i].AssignWorker(null);
		}

		// Remove this station from the global station registry
		if (WorkerStationRegistry.Instance != null)
			WorkerStationRegistry.Instance.UnregisterStation(this);
	}

#if UNITY_EDITOR
	private void OnValidate() => _maxWorkerCount = Mathf.Max(0, _maxWorkerCount);
#endif

	#endregion

	#region PROPERTIES

	public string StationID
	{
		get
		{
			if (_uniqueID == null)
				_uniqueID = GetComponent<UniqueIdentifier>();

			return _uniqueID != null ? _uniqueID.ID : string.Empty;
		}
	}

	public string StationDisplayName => _stationName;
	public WorkerAssignmentType StationType => _stationType;
	public int WorkerMaxCount => _maxWorkerCount;
	public int WorkerCurrentCount => _assignedWorkersList.Count;
	public IReadOnlyList<WorkerHired> AssignedWorkersList => _assignedWorkersList;
	public IReadOnlyList<string> WorkPOIIds => _workPOIIds;

	#endregion

	#region PUBLIC_API

	/// <summary>
	/// Adds a worker to this station if capacity allows. Should be invoked through WorkerManager/_workerHired.
	/// </summary>
	public bool AssignWorker(WorkerHired worker)
	{
		if (worker == null || _assignedWorkersList.Contains(worker) || _assignedWorkersList.Count >= _maxWorkerCount)
			return false;

		_assignedWorkersList.Add(worker);
		return true;
	}

	/// <summary>
	/// Removes a worker from this station. Should be invoked through WorkerManager/_workerHired.
	/// </summary>
	public bool UnassignWorker(WorkerHired worker)
	{
		if (worker == null || !_assignedWorkersList.Contains(worker))
			return false;

		_assignedWorkersList.Remove(worker);
		return true;
	}

	/// <summary>
	/// Calculates the work speed multiplier contributed by workers assigned to this specific station.
	/// </summary>
	public float GetWorkMultiplier() => WorkerManager.CalculateLocalWorkMultiplier(_assignedWorkersList);

	#endregion
}
