using TMPro;
using UnityEngine;
/// <summary>
/// Reusable UI panel that displays assigned workers and open slots for a worker station.
/// Supports global auto-binding by station type (e.g., Research) or direct per-instance binding (e.g., Alchemy).
/// </summary>
public class WorkerAssignedPanelUI : MonoBehaviour
{
	[Header("References")]
	[SerializeField] private TextMeshProUGUI _title;
	[SerializeField] private TextMeshProUGUI _stationCapacity;
	[SerializeField] private Transform _workerAssignedSlotContainer;
	[SerializeField] private WorkerAssignedSlotUI _workerAssignedSlotUIPrefab;
	[SerializeField] private GameObject _emptySlotPrefab;

	[Header("Binding")]
	[SerializeField] private WorkerAssignmentType _autobindStationType = WorkerAssignmentType.None;

	private IWorkerStation _boundStation;

	private void OnEnable()
	{
		// 1. Subscribe to worker and station registry updates via EventBus
		EventBus.OnWorkerDataChanged += RefreshUI;
		EventBus.OnWorkerStationRegistryChanged += HandleRegistryChanged;

		// 2. Auto-bind for global stations or refresh the already-bound local station
		if (_boundStation == null && _autobindStationType != WorkerAssignmentType.None)
			BindStationByType(_autobindStationType);
		else
			RefreshUI();
	}

	private void OnDisable()
	{
		EventBus.OnWorkerDataChanged -= RefreshUI;
		EventBus.OnWorkerStationRegistryChanged -= HandleRegistryChanged;
	}

	#region BINDING

	/// <summary>
	/// Binds this panel to a specific world station instance (used by local stations such as Alchemy).
	/// </summary>
	public void BindStation(IWorkerStation station)
	{
		_boundStation = station;
		RefreshUI();
	}

	/// <summary>
	/// Finds and binds to the first registered station matching the given type (used by global stations such as Research).
	/// </summary>
	public void BindStationByType(WorkerAssignmentType stationType)
	{
		IWorkerStation station = WorkerStationRegistry.Instance != null
			? WorkerStationRegistry.Instance.GetStationByType(stationType)
			: null;

		BindStation(station);
	}

	/// <summary>
	/// Clears the current station reference and resets the UI slots.
	/// </summary>
	public void UnbindStation()
	{
		_boundStation = null;
		RefreshUI();
	}

	private void HandleRegistryChanged()
	{
		bool isCurrentStationValid = WorkerStationRegistry.Instance != null
			&& WorkerStationRegistry.Instance.IsStationRegistered(_boundStation);

		// 1. For auto-bound global stations, only re-bind if we do not currently have a valid station
		if (_autobindStationType != WorkerAssignmentType.None)
		{
			if (!isCurrentStationValid)
				BindStationByType(_autobindStationType);

			return;
		}

		// 2. For directly bound local stations, unbind if the station was destroyed or unregistered
		if (_boundStation != null && !isCurrentStationValid)
			UnbindStation();
	}

	#endregion

	#region UI

	/// <summary>
	/// Rebuilds assigned worker slots, empty capacity slots, title, and capacity display.
	/// </summary>
	public void RefreshUI()
	{
		// 1. Clear existing slot prefabs
		ClearSlots();

		// 2. Handle unbound station state
		if (_boundStation == null)
		{
			if (_title != null)
				_title.text = "No Station";

			if (_stationCapacity != null)
				_stationCapacity.text = "Assigned Workers (0/0)";

			return;
		}

		// 3. Update station title and capacity header
		if (_title != null)
			_title.text = _boundStation.StationDisplayName;

		if (_stationCapacity != null)
			_stationCapacity.text = $"Assigned Workers ({_boundStation.WorkerCurrentCount}/{_boundStation.WorkerMaxCount})";

		if (_workerAssignedSlotContainer == null)
			return;

		// 4. Spawn a filled slot for each assigned worker
		if (_workerAssignedSlotUIPrefab != null)
		{
			foreach (WorkerHired worker in _boundStation.AssignedWorkersList)
			{
				WorkerAssignedSlotUI slotUI = Instantiate(_workerAssignedSlotUIPrefab, _workerAssignedSlotContainer);
				slotUI.Setup(worker);
			}
		}

		// 5. Spawn empty slots for remaining station capacity up to WorkerMaxCount
		if (_emptySlotPrefab != null)
		{
			int emptySlotCount = Mathf.Max(0, _boundStation.WorkerMaxCount - _boundStation.WorkerCurrentCount);
			for (int i = 0; i < emptySlotCount; i++)
				Instantiate(_emptySlotPrefab, _workerAssignedSlotContainer);
		}
	}

	private void ClearSlots()
	{
		if (_workerAssignedSlotContainer == null)
			return;

		for (int i = _workerAssignedSlotContainer.childCount - 1; i >= 0; i--)
			Destroy(_workerAssignedSlotContainer.GetChild(i).gameObject);
	}

	#endregion
}
