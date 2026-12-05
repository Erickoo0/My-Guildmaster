using System;
using UnityEngine;
/// <summary>
/// Base abstract definition of a single quest objective authored on a <see cref="QuestSo"/>.
/// </summary>
[Serializable]
public abstract class QuestObjectiveBase
{
	[SerializeField] private string objectiveTitle = "Objective Text";

	public string ObjectiveTitle => objectiveTitle;

	/// <summary>
	/// True for event-counter objectives (kills/items); false for live state/requirement objectives.
	/// </summary>
	public abstract bool IsCountBased { get; }

	/// <summary>
	/// Target count for count-based objectives (or -1 for state-based objectives).
	/// </summary>
	public abstract int RequiredAmount { get; }

	/// <summary>
	/// Event target identifier matched by count-based objectives.
	/// </summary>
	public virtual string TargetID => string.Empty;

	/// <summary>
	/// Evaluates a live condition for state-based objectives.
	/// </summary>
	public virtual bool IsConditionMet() => false;

	/// <summary>
	/// Returns true when this objective is currently satisfied given its stored progress value.
	/// </summary>
	public abstract bool IsComplete(int currentProgress);

	/// <summary>
	/// Returns a formatted progress string (e.g. "3 / 5" or "Completed") for UI display.
	/// </summary>
	public abstract string GetProgressText(int currentProgress);

	/// <summary>
	/// Formats a single quest log bullet line combining the objective title and its current progress.
	/// </summary>
	public virtual string FormatObjectiveLine(int currentProgress) =>
		$"- {objectiveTitle}: {GetProgressText(currentProgress)}";
}
