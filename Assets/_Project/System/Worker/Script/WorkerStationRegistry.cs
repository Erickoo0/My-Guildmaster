using System;
using System.Collections.Generic;
using UnityEngine;
/// <summary>
/// A global registry of all active worker stations currently placed in the game.
/// </summary>
public class WorkerStationRegistry : MonoBehaviour
{

	private readonly List<IWorkerStation> _activeStationsList = new List<IWorkerStation>();
	public static WorkerStationRegistry Instance { get; private set; }
	public IReadOnlyList<IWorkerStation> ActiveStationsList => _activeStationsList;

	private void Awake()
	{
		if (Instance != null && Instance != this)
		{
			Destroy(gameObject);
			return;
		}
		Instance = this;
	}

	public static event Action OnRegistryChanged;

	/// <summary>
	/// Called by a station when it is placed in the game.
	/// Registers itself to the registry list
	/// </summary>
	public void RegisterStation(IWorkerStation station)
	{
		if (station != null && !_activeStationsList.Contains(station))
		{
			_activeStationsList.Add(station);
			OnRegistryChanged?.Invoke();
		}
	}

	/// <summary>
	/// Called by a station when it is destroyed or removed in the game.
	/// </summary>
	public void UnregisterStation(IWorkerStation station)
	{
		if (station != null && _activeStationsList.Contains(station))
		{
			_activeStationsList.Remove(station);
			OnRegistryChanged?.Invoke();
		}
	}

	public IWorkerStation GetStationByType(WorkerAssignmentType stationType)
	{
		foreach (IWorkerStation station in _activeStationsList)
			if (station.StationType == stationType)
				return station;

		return null;
	}
}
