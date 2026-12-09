using System;
/// <summary>
/// Dialogue action that completes the configured quest via <see cref="QuestManager"/>.
/// </summary>
[Serializable]
public class DialogueActionCompleteQuest : DialogueAction
{
	public QuestSo questToComplete;

	/// <summary>
	/// Completes the configured quest through the active QuestManager.
	/// </summary>
	public override void Execute()
	{
		if (QuestManager.Instance == null || questToComplete == null) return;
		QuestManager.Instance.CompleteQuest(questToComplete.QuestID);
	}
}
