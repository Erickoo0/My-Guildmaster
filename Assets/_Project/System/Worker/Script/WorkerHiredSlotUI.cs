using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
/// <summary>
/// Handles the UI for a hired worker slot.
/// </summary>
public class WorkerHiredSlotUI : MonoBehaviour
{
	[Header("References")]
	[SerializeField] private Image _workerPortrait;
	[SerializeField] private TextMeshProUGUI _workerName;
	[SerializeField] private TextMeshProUGUI _workerSkillLevel;
	[SerializeField] private TextMeshProUGUI _workerMaintenanceLevel;
	[SerializeField] private TextMeshProUGUI _salary;
	[SerializeField] private TextMeshProUGUI _sustenanceRequired;
	[SerializeField] private TextMeshProUGUI _assignment;
	[SerializeField] private TextMeshProUGUI _status;
	[SerializeField] private Button _slotButton;

	private WorkerHired _workerHired;

	private void OnDestroy() => _slotButton.onClick.RemoveAllListeners();

	public void Setup(WorkerHired workerHired, Action<WorkerHired> onSlotSelected)
	{
		_workerHired = workerHired;
		_workerPortrait.sprite = workerHired.WorkerPortrait;
		_workerName.text = workerHired.WorkerName;
		_workerSkillLevel.text = $"Skill Level: {workerHired.SkillLevel}";
		_workerMaintenanceLevel.text = $"Maintenance Level: {workerHired.MaintenanceLevel}";
		_salary.text = workerHired.Salary.ToString();
		_sustenanceRequired.text = workerHired.SustenanceRequiredPerDay.ToString();

		string stationName = workerHired.CurrentStation != null ? workerHired.CurrentStation.StationDisplayName : "None";
		_assignment.text = $"Assignment: {stationName}";
		_status.text = $"Status: {workerHired.Status}";

		_slotButton.onClick.RemoveAllListeners();
		_slotButton.onClick.AddListener(() => onSlotSelected?.Invoke(workerHired));
	}
}
