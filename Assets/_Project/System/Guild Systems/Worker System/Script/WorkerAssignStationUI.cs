using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
/// <summary>
/// Displays a single selectable station option inside the WorkerUI assignment dropdown.
/// </summary>
public class WorkerAssignStationUI : MonoBehaviour
{
	[Header("References")]
	[SerializeField] private TextMeshProUGUI _stationName;
	[SerializeField] private Button _stationButton;
	[SerializeField] private UIFeedbackButton _uiFeedbackButton;

	private void Awake()
	{
		if (_uiFeedbackButton == null)
			_uiFeedbackButton = _stationButton != null ? _stationButton.GetComponent<UIFeedbackButton>() : GetComponent<UIFeedbackButton>();
	}

	private void OnDestroy()
	{
		if (_stationButton != null)
			_stationButton.onClick.RemoveAllListeners();
	}

	/// <summary>
	/// Configures the station option text, interactability, and selection callback.
	/// </summary>
	public void Setup(IWorkerStation station, bool isAlreadyAssignedHere, Action<IWorkerStation> onSelected)
	{
		if (station == null)
			return;

		// 1. Display station name and current assignment status
		bool isFull = station.WorkerCurrentCount >= station.WorkerMaxCount;
		string suffix = isAlreadyAssignedHere ? " (Assigned)" : "";
		_stationName.text = $"{station.StationDisplayName}{suffix}";

		// 2. Disable selection if station is full or worker is already assigned here
		if (_stationButton == null)
			return;

		_stationButton.interactable = !isFull && !isAlreadyAssignedHere;
		_stationButton.onClick.RemoveAllListeners();
		_stationButton.onClick.AddListener(() =>
		{
			_uiFeedbackButton?.PlaySuccessPunch(emitParticles: false);
			onSelected?.Invoke(station);
		});
	}
}
