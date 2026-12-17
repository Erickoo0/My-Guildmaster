using System;
using UnityEngine;
/// <summary>
/// Runtime instance tracking active objective progress and turn-in readiness for a <see cref="QuestSo"/>.
/// </summary>
[Serializable]
public class QuestActive
{
	public QuestSo QuestData { get; private set; }
	public int[] ObjectiveProgress { get; private set; }
	public bool IsCompleted { get; private set; }

	#region CONSTRUCTORS

	/// <summary>
	/// Creates a new active quest instance with all objective counters initialized to zero.
	/// </summary>
	public QuestActive(QuestSo questData)
	{
		QuestData = questData;
		int objectiveCount = questData != null && questData.QuestObjectives != null
			? questData.QuestObjectives.Count
			: 0;

		ObjectiveProgress = new int[objectiveCount];
		IsCompleted = false;
	}

	/// <summary>
	/// Restores an active quest instance from saved objective progress and completion state.
	/// </summary>
	public QuestActive(QuestSo questData, int[] objectiveProgress, bool isCompleted) : this(questData)
	{
		if (objectiveProgress != null && ObjectiveProgress.Length > 0)
		{
			int count = Mathf.Min(objectiveProgress.Length, ObjectiveProgress.Length);
			for (int i = 0; i < count; i++)
			{
				QuestObjectiveBase objective = QuestData.QuestObjectives[i];
				ObjectiveProgress[i] = objective != null && objective.IsCountBased
					? Mathf.Clamp(objectiveProgress[i], 0, objective.RequiredAmount)
					: objectiveProgress[i];
			}
		}

		IsCompleted = isCompleted;
	}

	#endregion

	#region PUBLIC_API

	/// <summary>
	/// Returns a defensive copy of the objective progress array for save serialization.
	/// </summary>
	public int[] CloneObjectiveProgress() =>
		ObjectiveProgress != null ? (int[])ObjectiveProgress.Clone() : Array.Empty<int>();

	/// <summary>
	/// Re-evaluates all objectives and updates <see cref="IsCompleted"/>.
	/// Returns true if any objective status or quest completion state changed.
	/// </summary>
	public bool CheckQuestCompletion()
	{
		if (QuestData == null || QuestData.QuestObjectives == null)
			return false;

		int objectiveCount = QuestData.QuestObjectives.Count;
		int validObjectiveCount = 0;
		int completedCount = 0;
		bool hasAnyChanged = false;

		// 1. Evaluate every configured objective and sync state-based progress markers
		for (int i = 0; i < objectiveCount; i++)
		{
			QuestObjectiveBase objective = QuestData.QuestObjectives[i];
			if (objective == null)
				continue;

			validObjectiveCount++;

			if (!objective.IsCountBased)
			{
				int newProgress = objective.IsConditionMet() ? 1 : 0;
				if (ObjectiveProgress[i] != newProgress)
				{
					ObjectiveProgress[i] = newProgress;
					hasAnyChanged = true;
				}
			}

			if (objective.IsComplete(ObjectiveProgress[i]))
				completedCount++;
		}

		// 2. Require at least one valid objective to prevent empty quests from auto-completing
		bool isPreviouslyCompleted = IsCompleted;
		bool isNowCompleted = validObjectiveCount > 0 && completedCount >= validObjectiveCount;

		if (isNowCompleted != isPreviouslyCompleted)
		{
			IsCompleted = isNowCompleted;
			hasAnyChanged = true;

			if (IsCompleted)
				EventBus.RequestQuestProgressCompleted(QuestData.QuestID);
		}

		return hasAnyChanged;
	}

	/// <summary>
	/// Adds progress to a count-based objective, clamping it to [0, RequiredAmount], and re-checks completion.
	/// Returns true if progress or completion changed.
	/// </summary>
	public bool AddObjectiveProgress(int objectiveIndex, int progress)
	{
		if (QuestData == null || QuestData.QuestObjectives == null)
			return false;

		if (objectiveIndex < 0 || objectiveIndex >= QuestData.QuestObjectives.Count || objectiveIndex >= ObjectiveProgress.Length)
			return false;

		QuestObjectiveBase objective = QuestData.QuestObjectives[objectiveIndex];
		if (objective == null || !objective.IsCountBased)
			return false;

		// 1. Apply and clamp count progress so displays never exceed RequiredAmount or go negative
		int previousProgress = ObjectiveProgress[objectiveIndex];
		int newProgress = Mathf.Clamp(previousProgress + progress, 0, objective.RequiredAmount);
		bool hasProgressChanged = newProgress != previousProgress;

		ObjectiveProgress[objectiveIndex] = newProgress;

		// 2. Re-evaluate overall quest completion
		bool hasCompletionChanged = CheckQuestCompletion();
		return hasProgressChanged || hasCompletionChanged;
	}

	#endregion
}
