using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
/// <summary>
/// Handles the UI for a hired worker slot.
/// </summary>
public class WorkerDataSlotUI : MonoBehaviour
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

	private WorkerData _workerData;

	private void OnDestroy() => _slotButton.onClick.RemoveAllListeners();

	public void Setup(WorkerData workerData, Action<WorkerData> onSlotSelected)
	{
		_workerData = workerData;
		_workerPortrait.sprite = workerData.WorkerPortrait;
		_workerName.text = workerData.WorkerName;
		_workerSkillLevel.text = $"Skill Level: {workerData.SkillLevel}";
		_workerMaintenanceLevel.text = $"Maintenance Level: {workerData.MaintenanceLevel}";
		_salary.text = workerData.Salary.ToString();
		_sustenanceRequired.text = workerData.SustenanceRequiredPerDay.ToString();

		string stationName = workerData.CurrentStation != null ? workerData.CurrentStation.StationDisplayName : "None";
		_assignment.text = $"Assignment: {stationName}";
		_status.text = $"Status: {workerData.Status}";

		_slotButton.onClick.RemoveAllListeners();
		_slotButton.onClick.AddListener(() => onSlotSelected?.Invoke(workerData));
	}
}
