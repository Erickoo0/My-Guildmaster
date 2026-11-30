using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
/// <summary>
/// Handles the UI for a recruit worker slot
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

	private WorkerHired _workerHired;

	private void OnDestroy() => _slotButton.onClick.RemoveAllListeners();

	public void Setup(WorkerHired workerHired, Action<WorkerHired> OnSlotSelected)
	{
		_workerHired = workerHired;
		_workerPortrait.sprite = workerHired.WorkerPortrait;
		_workerName.text = workerHired.WorkerName;
		_workerSkillLevel.text = $"Skill Level: {workerHired.SkillLevel}";
		_workerMaintenanceLevel.text = $"Maintenance Level: {workerHired.MaintenanceLevel}";
		_salary.text = $"Salary: {workerHired.Salary}";
		_sustenanceRequired.text = $"Sustenance Rate: {workerHired.SustenanceRequiredPerDay}";
		_slotButton.onClick.RemoveAllListeners();
		_slotButton.onClick.AddListener(() => OnSlotSelected?.Invoke(workerHired));
	}
}
