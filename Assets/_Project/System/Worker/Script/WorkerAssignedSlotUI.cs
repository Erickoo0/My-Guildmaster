using TMPro;
using UnityEngine;
using UnityEngine.UI;
/// <summary>
/// Represents a single worker slot currently assigned to a station within that stations UI.
/// </summary>
public class WorkerAssignedSlotUI : MonoBehaviour
{
	[Header("References")]
	[SerializeField] private Image _portrait;
	[SerializeField] private TextMeshProUGUI _name;
	[SerializeField] private TextMeshProUGUI _skillLevel;
	[SerializeField] private TextMeshProUGUI _morale;
	[SerializeField] private Button _unassignButton;

	private void OnDestroy() => _unassignButton.onClick.RemoveAllListeners();

	public void Setup(WorkerHired worker)
	{
		if (worker == null)
			return;

		_portrait.sprite = worker.WorkerPortrait;
		_name.text = worker.WorkerName;
		_skillLevel.text = "Skill Level: " + worker.SkillLevel;
		_morale.text = "Morale: " + worker.MaintenanceLevel;
		_unassignButton.onClick.RemoveAllListeners();
		_unassignButton.onClick.AddListener(() => EventBus.RequestWorkerAssign(worker, null));
	}
}
