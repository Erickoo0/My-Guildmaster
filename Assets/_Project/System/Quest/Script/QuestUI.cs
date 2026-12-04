using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
/// <summary>
/// Displays the title, description, and live objective progress for a single <see cref="QuestActive"/> entry.
/// </summary>
public class QuestUI : MonoBehaviour
{
	[Header("Component References")]
	[SerializeField] private TextMeshProUGUI questName;
	[SerializeField] private TextMeshProUGUI questDescription;
	[SerializeField] private TextMeshProUGUI questProgress;

	public string QuestID { get; private set; }

	public string QuestName => questName != null ? questName.text : string.Empty;
	public string QuestDescription => questDescription != null ? questDescription.text : string.Empty;
	public string QuestProgress => questProgress != null ? questProgress.text : string.Empty;

	/// <summary>
	/// Initializes all text fields from the provided active quest instance.
	/// </summary>
	public void Setup(QuestActive quest)
	{
		if (quest?.QuestData == null)
			return;

		QuestID = quest.QuestData.QuestID;

		if (questName != null)
			questName.text = quest.QuestData.QuestName;

		if (questDescription != null)
			questDescription.text = quest.QuestData.QuestDescription;

		UpdateProgressText(quest);
	}

	/// <summary>
	/// Rebuilds the formatted objective progress text for <paramref name="quest"/>.
	/// </summary>
	public void UpdateProgressText(QuestActive quest)
	{
		if (questProgress == null || quest?.QuestData == null)
			return;

		// 1. Show turn-in prompt immediately when all objectives are satisfied
		if (quest.IsCompleted)
		{
			questProgress.text = "<color=green>Ready to Turn In!</color>";
			return;
		}

		// 2. Format each valid objective polymorphically
		List<QuestObjectiveBase> objectives = quest.QuestData.QuestObjectives;
		if (objectives == null || objectives.Count == 0)
		{
			questProgress.text = string.Empty;
			return;
		}

		StringBuilder builder = new StringBuilder();
		for (int i = 0; i < objectives.Count; i++)
		{
			QuestObjectiveBase objectiveData = objectives[i];
			if (objectiveData == null)
				continue;

			int currentProgress = quest.ObjectiveProgress != null && i < quest.ObjectiveProgress.Length
				? quest.ObjectiveProgress[i]
				: 0;

			builder.AppendLine(objectiveData.FormatObjectiveLine(currentProgress));
		}

		questProgress.text = builder.ToString().TrimEnd();
	}
}
