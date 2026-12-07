using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
/// <summary>
/// Displays a single recruitable worker entry in the WorkerUI recruitment list.
/// </summary>
public class WorkerRecruitSlotUI : MonoBehaviour
{
	[Header("References")]
	[SerializeField] private Image _workerPortrait;
	[SerializeField] private TextMeshProUGUI _workerName;
	[SerializeField] private TextMeshProUGUI _workerSkillLevel;
	[SerializeField] private TextMeshProUGUI _workerMaintenanceLevel;
	[SerializeField] private TextMeshProUGUI _salary;
	[SerializeField] private TextMeshProUGUI _sustenanceRequired;
	[SerializeField] private Button _slotButton;
	[SerializeField] private UIFeedbackButton _uiFeedbackButton;
	[SerializeField] private UIFeedbackHighlight _uiFeedbackHighlight;

	private Action<WorkerHired> _onSlotSelected;
	private WorkerHired _workerHired;

	private void Awake()
	{
		if (_uiFeedbackButton == null)
			_uiFeedbackButton = _slotButton != null ? _slotButton.GetComponent<UIFeedbackButton>() : GetComponent<UIFeedbackButton>();

		if (_uiFeedbackHighlight == null)
			_uiFeedbackHighlight = _slotButton != null ? _slotButton.GetComponent<UIFeedbackHighlight>() : GetComponent<UIFeedbackHighlight>();
	}

	private void OnDestroy()
	{
		if (_slotButton != null)
			_slotButton.onClick.RemoveAllListeners();
	}

	/// <summary>
	/// Populates the slot UI with the recruit's stats and wires the selection callback.
	/// </summary>
	public void Setup(WorkerHired workerHired, Action<WorkerHired> onSlotSelected)
	{
		if (workerHired == null)
			return;

		_workerHired = workerHired;
		_onSlotSelected = onSlotSelected;

		// 1. Populate recruit visuals and stat labels
		_workerPortrait.sprite = workerHired.WorkerPortrait;
		_workerName.text = workerHired.WorkerName;
		_workerSkillLevel.text = $"{workerHired.SkillLevel}";
		_workerMaintenanceLevel.text = $"{workerHired.MaintenanceLevel}";
		_salary.text = $"{workerHired.HireCost}g         {workerHired.Salary}g";
		_sustenanceRequired.text = $"{workerHired.SustenanceRequiredPerDay}";

		// 2. Wire slot selection callback
		_slotButton.onClick.RemoveAllListeners();
		_slotButton.onClick.AddListener(OnButtonClick);
	}

	/// <summary>
	/// Restores highlight state after list rebuilds.
	/// </summary>
	public void SelectVisual(bool instant = false)
	{
		if (_uiFeedbackHighlight != null)
			_uiFeedbackHighlight.SelectSlot(instant);
	}

	private void OnButtonClick()
	{
		_uiFeedbackButton?.PlaySuccessPunch(emitParticles: false);
		_onSlotSelected?.Invoke(_workerHired);
	}
}
