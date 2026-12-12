using System.Collections.Generic;
/// <summary>
/// Interface for any station in the world that can accept assigned workers.
/// </summary>
public interface IWorkerStation
{
	string StationID { get; }
	string StationDisplayName { get; }
	WorkerAssignmentType StationType { get; }
	int WorkerMaxCount { get; }
	int WorkerCurrentCount { get; }
	IReadOnlyList<WorkerHired> AssignedWorkersList { get; }
	IReadOnlyList<string> WorkPOIIds { get; }

	/// <summary>
	/// Attempts to add a worker to this station's slot list.
	/// </summary>
	bool AssignWorker(WorkerHired worker);

	/// <summary>
	/// Attempts to remove a worker from this station's slot list.
	/// </summary>
	bool UnassignWorker(WorkerHired worker);

	/// <summary>
	/// Calculates the combined work speed multiplier for workers assigned to this specific station.
	/// </summary>
	float GetWorkMultiplier();
}
