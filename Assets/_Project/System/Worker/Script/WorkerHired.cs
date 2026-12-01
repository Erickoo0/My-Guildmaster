using System;
using System.Collections.Generic;
using UnityEngine;
/// <summary>
/// Runtime data class representing an individual recruit or hired worker.
/// Tracks identity, stats, station assignment, availability, and upkeep flags.
/// </summary>
[Serializable]
public class WorkerHired
{
	private const float SkillBonusPerLevel = 0.1f;
	private const float UpkeepPenaltyMultiplier = 0.5f;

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
	[field: SerializeField] public bool IsHungry { get; private set; }
	[field: SerializeField] public bool IsUnpaid { get; private set; }

	// Constructor
	public WorkerHired(
		string workerID, string workerName, Sprite workerPortrait,
		int skillLevel, int maintenanceLevel, int salary, int sustenanceRequiredPerDay
	)
	{
		WorkerID = workerID;
		WorkerName = workerName;
		WorkerPortrait = workerPortrait;
		SkillLevel = skillLevel;
		MaintenanceLevel = maintenanceLevel;
		Salary = salary;
		SustenanceRequiredPerDay = sustenanceRequiredPerDay;

		AssignmentType = WorkerAssignmentType.None;
		Status = WorkerStatus.Available;
		IsHungry = false;
		IsUnpaid = false;
	}

	public IWorkerStation CurrentStation { get; private set; }

	#region ASSIGNMENT_AND_STATUS

	/// <summary>
	/// Assigns this worker to the target station, or unassigns them when station is null.
	/// </summary>
	public bool AssignWorker(IWorkerStation station)
	{
		// 1. Prevent reassigning to the station the worker is already on
		if (CurrentStation == station)
			return false;

		// 2. Claim a slot on the new station before leaving the previous station
		if (station != null && !station.AssignWorker(this))
			return false;

		// 3. Release the slot on the previous station
		if (CurrentStation != null)
			CurrentStation.UnassignWorker(this);

		// 4. Update current station reference, assignment type, and availability status
		CurrentStation = station;
		AssignmentType = station == null ? WorkerAssignmentType.None : station.StationType;
		RefreshStatusFromAssignment();
		return true;
	}

	public void SetHungry(bool isHungry) => IsHungry = isHungry;

	public void SetUnpaid(bool isUnpaid) => IsUnpaid = isUnpaid;

	/// <summary>
	/// Marks the worker as unavailable or restores their status based on current assignment.
	/// </summary>
	public void SetUnavailable(bool isUnavailable)
	{
		if (isUnavailable)
			Status = WorkerStatus.Unavailable;
		else
			Status = AssignmentType == WorkerAssignmentType.None ? WorkerStatus.Available : WorkerStatus.Assigned;
	}

	/// <summary>
	/// Updates Available/Assigned status from the worker's current assignment unless unavailable.
	/// </summary>
	public void RefreshStatusFromAssignment()
	{
		if (Status == WorkerStatus.Unavailable)
			return;

		Status = AssignmentType == WorkerAssignmentType.None ? WorkerStatus.Available : WorkerStatus.Assigned;
	}

	/// <summary>
	/// Builds a readable status string combining availability status with active upkeep penalties.
	/// </summary>
	public string GetStatusDisplayText()
	{
		// 1. Collect any active upkeep condition labels
		List<string> penalties = null;
		if (IsHungry)
		{
			penalties ??= new List<string>(2);
			penalties.Add("Hungry");
		}
		if (IsUnpaid)
		{
			penalties ??= new List<string>(2);
			penalties.Add("Unpaid");
		}

		// 2. Return base status alone if there are no upkeep penalties
		if (penalties == null)
			return Status.ToString();

		// 3. Append active penalties in parentheses
		return $"{Status} ({string.Join(", ", penalties)})";
	}

	#endregion

	#region WORK_MULTIPLIER

	/// <summary>
	/// Calculates the positive speed bonus contributed by this worker.
	/// Hungry and unpaid flags independently reduce this bonus without ever making it negative.
	/// </summary>
	public float GetWorkBonus()
	{
		// 1. Unavailable workers contribute no work speed bonus
		if (Status == WorkerStatus.Unavailable)
			return 0f;

		// 2. Calculate base bonus from skill level
		float skillBonus = SkillLevel*SkillBonusPerLevel;

		// 3. Apply upkeep penalties independently for hunger and unpaid wages
		float upkeepPenalty = 1f;
		if (IsHungry)
			upkeepPenalty *= UpkeepPenaltyMultiplier;
		if (IsUnpaid)
			upkeepPenalty *= UpkeepPenaltyMultiplier;

		return Mathf.Max(0f, skillBonus*upkeepPenalty);
	}

	/// <summary>
	/// Returns this worker's standalone work speed multiplier (always >= 1.0).
	/// </summary>
	public float GetWorkMultiplier() => 1f + GetWorkBonus();

	#endregion
}
