using System;
/// <summary>
/// Dialogue action that accepts the configured quest via <see cref="QuestManager"/>.
/// </summary>
[Serializable]
public class DialogueActionAcceptQuest : DialogueAction
{
	public QuestSo questToAccept;

	public override void Execute()
	{
		if (QuestManager.Instance == null || questToAccept == null) return;
		QuestManager.Instance.AcceptQuest(questToAccept.QuestID);
	}
}
