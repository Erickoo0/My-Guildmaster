using TMPro;
using UnityEngine;
using UnityEngine.UI;
/// <summary>
/// Displays a single worker currently assigned to a station within that station's UI panel.
/// </summary>
public class WorkerAssignedSlotUI : MonoBehaviour
{
	[Header("References")]
	[SerializeField] private Image _portrait;
	[SerializeField] private TextMeshProUGUI _name;
	[SerializeField] private TextMeshProUGUI _skillLevel;
	[SerializeField] private TextMeshProUGUI _specialization;
	[SerializeField] private TextMeshProUGUI _morale;
	[SerializeField] private Button _unassignButton;
	[SerializeField] private UIFeedbackButton _uiFeedbackButton;

	private void Awake()
	{
		if (_uiFeedbackButton == null)
			_uiFeedbackButton = _unassignButton != null ? _unassignButton.GetComponent<UIFeedbackButton>() : GetComponent<UIFeedbackButton>();
	}

	private void OnDestroy()
	{
		if (_unassignButton != null)
			_unassignButton.onClick.RemoveAllListeners();
	}

	/// <summary>
	/// Populates the slot visuals and wires the unassign button for the given worker.
	/// </summary>
	public void Setup(WorkerHired worker)
	{
		if (worker == null)
			return;

		// 1. Populate worker visuals and stat labels
		if (_portrait != null)
			_portrait.sprite = worker.WorkerPortrait;
		if (_name != null)
			_name.text = worker.WorkerName;
		if (_skillLevel != null)
			_skillLevel.text = $"<color=#A17461><b>Skill Level:</b></color> {worker.SkillLevel}";
		if (_specialization != null)
			_specialization.text = worker.Specialty != null ? worker.Specialty.DisplayName : "None";
		if (_morale != null)
			_morale.text = $"<color=#A17461><b>Morale:</b></color> {worker.GetMoraleString()}";

		// 2. Wire unassign action through EventBus, emitting particles before the slot is rebuilt and destroyed
		if (_unassignButton == null)
			return;

		_unassignButton.onClick.RemoveAllListeners();
		_unassignButton.onClick.AddListener(() =>
		{
			_uiFeedbackButton?.PlaySuccessPunch(emitParticles: true);
			EventBus.RequestWorkerAssign(worker, null);
		});
	}
}
