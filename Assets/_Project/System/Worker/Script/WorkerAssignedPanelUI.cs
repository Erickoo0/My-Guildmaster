using TMPro;
using UnityEngine;
/// <summary>
/// Reusable UI Panel that displays all workers assigned to a specific station or station type.
/// </summary>
public class WorkerAssignedPanelUI : MonoBehaviour
{
	[Header("References")]
	[SerializeField] private TextMeshProUGUI _title;
	[SerializeField] private TextMeshProUGUI _stationCapacity;
	[SerializeField] private Transform _workerAssignedSlotContainer;
	[SerializeField] private WorkerAssignedSlotUI _workerAssignedSlotUIPrefab;
	[SerializeField] private GameObject _emptySlotPrefab;

	[SerializeField] private WorkerAssignmentType _autobindStationType = WorkerAssignmentType.None;

	private IWorkerStation _boundStation;

	private void OnEnable()
	{
		EventBus.OnWorkerDataChanged += RefreshUI;
		WorkerStationRegistry.OnRegistryChanged += HandleRegistryChanged;

		if (_boundStation == null && _autobindStationType != WorkerAssignmentType.None)
			BindStationByType(_autobindStationType);
		else
		{
			SubscribeToBoundStation();
			RefreshUI();
		}
	}

	private void OnDisable()
	{
		EventBus.OnWorkerDataChanged -= RefreshUI;
		WorkerStationRegistry.OnRegistryChanged -= HandleRegistryChanged;

		UnsubscribeFromBoundStation();
	}

	#region BINDING

	/// <summary>
	/// Binds this panel to a specific world station instance.
	/// </summary>
	public void BindStation(IWorkerStation station)
	{
		UnsubscribeFromBoundStation();

		_boundStation = station;

		if (isActiveAndEnabled)
			SubscribeToBoundStation();

		RefreshUI();
	}

	/// <summary>
	/// Finds and binds to the first registered station matching the given type.
	/// </summary>
	public void BindStationByType(WorkerAssignmentType stationType)
	{
		IWorkerStation station = WorkerStationRegistry.Instance != null
			? WorkerStationRegistry.Instance.GetStationByType(stationType)
			: null;

		BindStation(station);
	}

	/// <summary>
	/// Clears current station reference and empties the UI slots.
	/// </summary>
	public void UnbindStation()
	{
		UnsubscribeFromBoundStation();
		_boundStation = null;
		RefreshUI();
	}

	private void HandleRegistryChanged()
	{
		if (_autobindStationType != WorkerAssignmentType.None)
			BindStationByType(_autobindStationType);
		else
			RefreshUI();
	}

	private void SubscribeToBoundStation()
	{
		if (_boundStation == null)
			return;

		_boundStation.OnStationUpdated -= RefreshUI;
		_boundStation.OnStationUpdated += RefreshUI;
	}

	private void UnsubscribeFromBoundStation()
	{
		if (_boundStation == null)
			return;

		_boundStation.OnStationUpdated -= RefreshUI;
	}

	#endregion

	#region UI

	/// <summary>
	/// Rebuilds the assigned worker slots and updates capacity.
	/// </summary>
	public void RefreshUI()
	{
		ClearSlots();

		if (_boundStation == null)
		{
			_stationCapacity.text = "Assigned Workers (0/0)";
			return;
		}

		_stationCapacity.text = $"Assigned Workers ({_boundStation.WorkerCurrentCount}/{_boundStation.WorkerMaxCount})";

		foreach (WorkerHired worker in _boundStation.AssignedWorkersList)
		{
			WorkerAssignedSlotUI slotUI = Instantiate(_workerAssignedSlotUIPrefab, _workerAssignedSlotContainer);
			slotUI.Setup(worker);
		}
	}

	private void ClearSlots()
	{
		for (int i = _workerAssignedSlotContainer.childCount - 1; i >= 0; i--)
			Destroy(_workerAssignedSlotContainer.GetChild(i).gameObject);
	}

	#endregion
}
