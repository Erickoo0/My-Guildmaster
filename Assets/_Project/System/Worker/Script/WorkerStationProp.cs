using System.Collections.Generic;
using UnityEngine;
/// <summary>
/// Reusable component that turns any world prop into an assignable worker station.
/// Handles station registration, worker slot management, and per-station speed multipliers.
/// </summary>
public class WorkerStationProp : MonoBehaviour, IWorkerStation
{
	[Header("Worker Station Setup")]
	[SerializeField] private string _stationName = "New Station";
	[SerializeField] private WorkerAssignmentType _stationType;
	[SerializeField] private int _maxWorkerCount = 1;

	private readonly List<WorkerHired> _assignedWorkersList = new List<WorkerHired>();

	private void Start()
	{
		if (WorkerStationRegistry.Instance != null)
			WorkerStationRegistry.Instance.RegisterStation(this);
	}

	private void OnDestroy()
	{
		// 1. Unassign all workers through WorkerManager so EventBus notifies open UIs
		if (WorkerManager.Instance != null)
		{
			WorkerManager.Instance.UnassignWorkersFromStation(this);
		} else
		{
			// Fallback during scene teardown if WorkerManager was already destroyed
			for (int i = _assignedWorkersList.Count - 1; i >= 0; i--)
				_assignedWorkersList[i].AssignWorker(null);
		}

		// 2. Remove this station from the global station registry
		if (WorkerStationRegistry.Instance != null)
			WorkerStationRegistry.Instance.UnregisterStation(this);
	}

	private void OnValidate() => _maxWorkerCount = Mathf.Max(0, _maxWorkerCount);

	public string StationDisplayName => _stationName;
	public WorkerAssignmentType StationType => _stationType;
	public int WorkerMaxCount => _maxWorkerCount;
	public int WorkerCurrentCount => _assignedWorkersList.Count;
	public IReadOnlyList<WorkerHired> AssignedWorkersList => _assignedWorkersList;

	#region WORKER_STATION

	/// <summary>
	/// Adds a worker to this station if capacity allows. Should be invoked through WorkerManager/WorkerHired.
	/// </summary>
	public bool AssignWorker(WorkerHired worker)
	{
		if (worker == null || _assignedWorkersList.Contains(worker) || _assignedWorkersList.Count >= _maxWorkerCount)
			return false;

		_assignedWorkersList.Add(worker);
		return true;
	}

	/// <summary>
	/// Removes a worker from this station. Should be invoked through WorkerManager/WorkerHired.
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
