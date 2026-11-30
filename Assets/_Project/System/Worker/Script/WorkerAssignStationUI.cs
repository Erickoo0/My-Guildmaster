using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
/// <summary>
/// Represents a single station option inside the WorkerUI assignment dropdown menu
/// </summary>
public class WorkerAssignStationUI : MonoBehaviour
{
	[SerializeField] private TextMeshProUGUI _stationName;
	[SerializeField] private Button _stationButton;

	private void OnDestroy() => _stationButton.onClick.RemoveAllListeners();

	public void Setup(IWorkerStation station, bool isAlreadyAssignedHere, Action<IWorkerStation> onSelected)
	{
		bool isFull = station.WorkerCurrentCount >= station.WorkerMaxCount;

		string suffix = isAlreadyAssignedHere ? " (Assigned)" : "";
		_stationName.text = station.StationDisplayName + suffix;

		_stationButton.interactable = !isFull && !isAlreadyAssignedHere;
		_stationButton.onClick.RemoveAllListeners();
		_stationButton.onClick.AddListener(() => onSelected?.Invoke(station));
	}
}
