using System;
using UnityEngine;
/// <summary>
/// Runtime data class for an individual hired worker.
/// Handles metadata, assignment, and live stats.
/// </summary>
[Serializable]
public class WorkerHired
{
	[Header("Identity")]
	[field: SerializeField] public string WorkerID { get; private set; }
	[field: SerializeField] public string WorkerName { get; private set; }
	[field: SerializeField] public Sprite WorkerPortrait { get; private set; }

	[Header("Stats")]
	[field: SerializeField] public int SkillLevel { get; private set; }
	[field: SerializeField] public int MaintenanceLevel { get; private set; }
	[field: SerializeField] public int Salary { get; private set; }
	[field: SerializeField] public int SustenanceRequiredPerDay { get; private set; }

	[Header("State")]
	[field: SerializeField] public WorkerAssignmentType AssignmentType { get; private set; }
	[field: SerializeField] public WorkerStatus Status { get; private set; }

	// Constructor
	public WorkerHired(
		string workerID, string workerName, Sprite workerPortrait,
		int skillLevel, int maintenanceLevel, int salary, int sustenanceRequiredPerDay
	)
	{
		// Pass all the data
		WorkerID = workerID;
		WorkerName = workerName;
		WorkerPortrait = workerPortrait;
		SkillLevel = skillLevel;
		MaintenanceLevel = maintenanceLevel;
		Salary = salary;
		SustenanceRequiredPerDay = sustenanceRequiredPerDay;

		AssignmentType = WorkerAssignmentType.None;
		Status = WorkerStatus.Available;
	}

	public IWorkerStation CurrentStation { get; private set; }

	public bool AssignWorker(IWorkerStation station)
	{
		// Prevent being assigned to current station
		if (CurrentStation == station)
			return false;

		// Prevent being assigned to a station that is already full
		if (station != null && !station.AssignWorker(this))
			return false;

		// 1. Unassign worker from previous station
		if (CurrentStation != null)
			CurrentStation.UnassignWorker(this);

		// 2. Set new station
		CurrentStation = station;
		AssignmentType = station == null ? WorkerAssignmentType.None : station.StationType;
		RefreshStatusFromAssignment();
		return true;
	}

	public void SetStatus(WorkerStatus status) => Status = status;

	public void RefreshStatusFromAssignment()
	{
		if (Status == WorkerStatus.Hungry || Status == WorkerStatus.Unpaid || Status == WorkerStatus.Unavailable)
			return;

		Status = AssignmentType == WorkerAssignmentType.None ? WorkerStatus.Available : WorkerStatus.Assigned;
	}

	public float GetWorkMultiplier()
	{
		// Calculate the skill bonus based off the workers skill level
		float skillBonus = SkillLevel*0.1f;
		// Apply a penality if the worker is hungry or unpaid
		float statusPenalty = Status == WorkerStatus.Hungry || Status == WorkerStatus.Unpaid ? 0.5f : 1f;

		// Return the work speed multiplier
		return Mathf.Max(0.1f, (1f + skillBonus)*statusPenalty);
	}
}
