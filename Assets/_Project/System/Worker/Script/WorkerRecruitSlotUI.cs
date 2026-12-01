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

		// 1. Populate recruit visuals and stat labels
		_workerPortrait.sprite = workerHired.WorkerPortrait;
		_workerName.text = workerHired.WorkerName;
		_workerSkillLevel.text = $"Skill Level: {workerHired.SkillLevel}";
		_workerMaintenanceLevel.text = $"Maintenance Level: {workerHired.MaintenanceLevel}";
		_salary.text = $"Salary: {workerHired.Salary}";
		_sustenanceRequired.text = $"Sustenance Rate: {workerHired.SustenanceRequiredPerDay}";

		// 2. Wire slot selection callback
		_slotButton.onClick.RemoveAllListeners();
		_slotButton.onClick.AddListener(() => onSlotSelected?.Invoke(workerHired));
	}
}
