using System;
using UnityEngine;
/// <summary>
/// Requirement that checks whether a <see cref="QuestSo"/> is in a specific lifecycle state.
/// </summary>
[Serializable]
public class RequirementQuest : Requirement
{
	[Header("Quest Fields")]
	public QuestSo requiredQuest;
	public QuestStateCondition requiredState = QuestStateCondition.ReadyForTurnIn;

	public override bool IsMet(GameObject context = null)
	{
		// 1. Validate required quest reference and manager availability
		if (requiredQuest == null)
			return false;

		if (QuestManager.Instance == null)
			return requiredState == QuestStateCondition.NotStarted;

		// 2. Query active and completed state for the target quest
		QuestManager.Instance.TryGetActiveQuest(requiredQuest.QuestID, out QuestActive quest);
		bool isCompleted = QuestManager.Instance.CheckQuestCompletion(requiredQuest.QuestID);

		switch (requiredState)
		{
		case QuestStateCondition.NotStarted: return quest == null && !isCompleted;
		case QuestStateCondition.Active: return quest != null && !quest.IsCompleted;
		case QuestStateCondition.ReadyForTurnIn: return quest != null && quest.IsCompleted;
		case QuestStateCondition.Finished: return isCompleted;
		default: return false;
		}
	}
}

public enum QuestStateCondition { NotStarted, Active, ReadyForTurnIn, Finished }
