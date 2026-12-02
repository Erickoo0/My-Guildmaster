using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
/// <summary>
/// Displays a single hired worker entry in the WorkerUI roster list.
/// </summary>
public class WorkerHiredSlotUI : MonoBehaviour
{
	[Header("References")]
	[SerializeField] private Image _workerPortrait;
	[SerializeField] private TextMeshProUGUI _workerName;
	[SerializeField] private TextMeshProUGUI _workerMorale;
	[SerializeField] private TextMeshProUGUI _salary;
	[SerializeField] private TextMeshProUGUI _sustenanceRequired;
	[SerializeField] private TextMeshProUGUI _assignment;
	[SerializeField] private TextMeshProUGUI _status;
	[SerializeField] private Button _slotButton;

	private void OnDestroy()
	{
		if (_slotButton != null)
			_slotButton.onClick.RemoveAllListeners();
	}

	/// <summary>
	/// Populates the slot UI with the hired worker's stats, assignment, and status.
	/// </summary>
	public void Setup(WorkerHired workerHired, Action<WorkerHired> onSlotSelected)
	{
		if (workerHired == null)
			return;

		// 1. Populate identity and stats
		_workerPortrait.sprite = workerHired.WorkerPortrait;
		_workerName.text = workerHired.WorkerName;
		_workerMorale.text = $"{workerHired.Morale}";
		_salary.text = workerHired.Salary.ToString();
		_sustenanceRequired.text = workerHired.SustenanceRequiredPerDay.ToString();

		// 2. Populate current station assignment and upkeep-aware status
		string stationName = workerHired.CurrentStation != null ? workerHired.CurrentStation.StationDisplayName : "None";
		_assignment.text = $"<color=#B98D66><b>Assignment:</b></color> {stationName}";
		_status.text = $"{workerHired.GetStatusDisplayText()}";

		// 3. Wire slot selection callback
		_slotButton.onClick.RemoveAllListeners();
		_slotButton.onClick.AddListener(() => onSlotSelected?.Invoke(workerHired));
	}
}
