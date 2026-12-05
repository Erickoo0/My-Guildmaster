using System;
using UnityEngine;
/// <summary>
/// Tracks the player's current <see cref="GameLocationSo"/> and notifies listeners when transitioning between zones.
/// </summary>
public class LocationManager : MonoBehaviour
{

	[Header("Settings")]
	[SerializeField] private GameLocationSo startingLocation;

	public static LocationManager Instance { get; private set; }
	public GameLocationSo CurrentLocation { get; private set; }
	public event Action<GameLocationSo> OnLocationChanged;

	#region PUBLIC_API

	/// <summary>
	/// Updates the active player location and notifies listeners if it changed.
	/// </summary>
	public void UpdateLocation(GameLocationSo newLocation)
	{
		if (newLocation == null || CurrentLocation == newLocation)
			return;

		CurrentLocation = newLocation;
		OnLocationChanged?.Invoke(CurrentLocation);
		Debug.Log($"[LocationManager] Location changed to {CurrentLocation.DisplayName}.");
	}

	#endregion

	#region LIFECYCLE

	private void Awake()
	{
		if (Instance != null && Instance != this)
		{
			Destroy(this);
			return;
		}

		Instance = this;
		CurrentLocation = startingLocation;
	}

	private void OnDestroy()
	{
		if (Instance == this)
			Instance = null;
	}

	#endregion
}
