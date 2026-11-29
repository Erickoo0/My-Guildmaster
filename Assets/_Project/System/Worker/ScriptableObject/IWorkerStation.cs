using System;
using System.Collections.Generic;
/// <summary>
/// Interface for any station in the world that can accept workers being assigned to it.
/// </summary>
public interface IWorkerStation
{
	string StationDisplayName { get; }
	WorkerAssignmentType StationType { get; }
	int WorkerMaxCount { get; }
	int WorkerCurrentCount { get; }

	IReadOnlyList<WorkerData> AssignedWorkersList { get; }

	event Action OnStationUpdated;

	bool AssignWorker(WorkerData worker);

	bool UnassignWorker(WorkerData worker);
}
