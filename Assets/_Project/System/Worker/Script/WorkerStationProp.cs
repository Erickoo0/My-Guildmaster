using System;
using System.Collections.Generic;
using UnityEngine;
/// <summary>
/// Lightweight script to turn any physical object into an assignable worker station.
/// Useful for systems with global managers.
/// </summary>
public class WorkerStationProp : MonoBehaviour, IWorkerStation
{
	[Header("Worker Station Setup")]
	[SerializeField] private string _stationName = "New Station";
	[SerializeField] private WorkerAssignmentType _stationType;
	[SerializeField] private int _maxWorkerCount = 1;
	private readonly List<WorkerData> _assignedWorkersList = new List<WorkerData>();

	private void Start() => WorkerStationRegistry.Instance.RegisterStation(this);

	private void OnDestroy()
	{
		// Unassign workers from station
		for (int i = _assignedWorkersList.Count - 1; i >= 0; i--)
			_assignedWorkersList[i].AssignWorker(null);

		// Remove station from registry
		WorkerStationRegistry.Instance.UnregisterStation(this);
	}

	public string StationDisplayName => _stationName;
	public WorkerAssignmentType StationType => _stationType;
	public int WorkerMaxCount => _maxWorkerCount;
	public int WorkerCurrentCount => _assignedWorkersList.Count;
	public IReadOnlyList<WorkerData> AssignedWorkersList => _assignedWorkersList;
	public event Action OnStationUpdated;

	public bool AssignWorker(WorkerData worker)
	{
		if (worker == null || _assignedWorkersList.Contains(worker) || _assignedWorkersList.Count >= _maxWorkerCount)
			return false;

		_assignedWorkersList.Add(worker);
		OnStationUpdated?.Invoke();
		return true;
	}

	public bool UnassignWorker(WorkerData worker)
	{
		if (worker == null || !_assignedWorkersList.Contains(worker))
			return false;

		_assignedWorkersList.Remove(worker);
		OnStationUpdated?.Invoke();
		return true;
	}
}
