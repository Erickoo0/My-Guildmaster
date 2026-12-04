using UnityEngine;
using UnityEngine.InputSystem;
/// <summary>
/// Debug input helper for accepting and advancing a test quest during development.
/// </summary>
public class QuestTester : MonoBehaviour
{
	public QuestSo testQuest;

	public void GiveQuest(InputAction.CallbackContext context)
	{
		if (!context.performed || testQuest == null || QuestManager.Instance == null)
			return;

		QuestManager.Instance.AcceptQuest(testQuest);
	}

	public void ProgressQuest(InputAction.CallbackContext context)
	{
		if (!context.performed || testQuest?.QuestObjectives == null || testQuest.QuestObjectives.Count == 0)
			return;

		QuestObjectiveBase firstObjective = testQuest.QuestObjectives[0];
		if (firstObjective != null && !string.IsNullOrEmpty(firstObjective.TargetID))
			EventBus.RequestUpdateQuestObjective(firstObjective.TargetID, 1);
	}
}
