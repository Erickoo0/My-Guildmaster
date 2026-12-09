using System.Collections.Generic;
using UnityEngine;
/// <summary>
/// Global registry tracking all active worker stations currently placed in the world.
/// Broadcasts additions and removals via EventBus.OnWorkerStationRegistryChanged.
/// </summary>
public class WorkerStationRegistry : MonoBehaviour
{
	private readonly List<IWorkerStation> _activeStationsList = new List<IWorkerStation>();

	public static WorkerStationRegistry Instance { get; private set; }
	public IReadOnlyList<IWorkerStation> ActiveStationsList => _activeStationsList;

	#region LIFECYCLE

	private void Awake()
	{
		if (Instance != null && Instance != this)
		{
			Destroy(gameObject);
			return;
		}
		Instance = this;
	}

	#endregion

	#region STATION_REGISTRY

	/// <summary>
	/// Registers a world station when it becomes active and notifies listeners.
	/// </summary>
	public void RegisterStation(IWorkerStation station)
	{
		if (station == null || _activeStationsList.Contains(station))
			return;

		_activeStationsList.Add(station);
		EventBus.NotifyWorkerStationRegistryChanged();
	}

	/// <summary>
	/// Unregisters a world station when it is removed or destroyed and notifies listeners.
	/// </summary>
	public void UnregisterStation(IWorkerStation station)
	{
		if (station == null || !_activeStationsList.Contains(station))
			return;

		_activeStationsList.Remove(station);
		EventBus.NotifyWorkerStationRegistryChanged();
	}

	/// <summary>
	/// Returns true if the given station is currently registered and active.
	/// </summary>
	public bool IsStationRegistered(IWorkerStation station) => station != null && _activeStationsList.Contains(station);

	/// <summary>
	/// Finds and returns the first active station matching the specified assignment type.
	/// Intended for global single-prop stations such as Research.
	/// </summary>
	public IWorkerStation GetStationByType(WorkerAssignmentType stationType)
	{
		foreach (IWorkerStation station in _activeStationsList)
		{
			if (station.StationType == stationType)
				return station;
		}

		return null;
	}

	#endregion
}
