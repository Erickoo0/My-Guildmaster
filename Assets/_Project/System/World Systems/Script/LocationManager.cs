using System;
using UnityEngine;
/// <summary>
/// Tracks the player's current <see cref="GameLocationSo"/> and notifies listeners when transitioning between zones.
/// </summary>
public class LocationManager : MonoBehaviour, ISaveable
{

	[Header("Settings")]
	[SerializeField] private GameLocationSo startingLocation;

	[Header("Database")]
	[SerializeField] private LocationDatabase LocationDatabase;

	public static LocationManager Instance { get; private set; }
	public GameLocationSo CurrentLocation { get; private set; }
	public int LoadPriority => 0;
	public event Action<GameLocationSo> OnLocationChanged;

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void ResetStatics()
	{
		Instance = null;
	}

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

	/// <summary>
	/// Looks up a <see cref="GameLocationSo"/> by its persistent location ID from <see cref="LocationDatabase"/>.
	/// </summary>
	public GameLocationSo GetLocationByID(string locationID)
	{
		return LocationDatabase != null ? LocationDatabase.GetLocationByID(locationID) : null;
	}

	#endregion

	#region UNITY_LIFECYCLE

	private void Awake()
	{
		if (Instance != null && Instance != this)
		{
			Destroy(this);
			return;
		}

		Instance = this;

		if (LocationDatabase != null)
			LocationDatabase.Initialize();

		CurrentLocation = startingLocation;
	}

	private void OnDestroy()
	{
		if (Instance == this)
			Instance = null;
	}

	#endregion

	#region SAVE_LOAD

	/// <summary>
	/// Stores the active location's persistent ID into <paramref name="saveData"/>.
	/// </summary>
	public void PopulateSaveData(SaveData saveData)
	{
		if (saveData == null)
			return;

		saveData.LocationCurrent = CurrentLocation != null ? CurrentLocation.LocationID : string.Empty;
	}

	/// <summary>
	/// Restores the saved location from <see cref="LocationDatabase"/> and notifies location listeners.
	/// </summary>
	public void LoadFromSaveData(SaveData saveData)
	{
		// 1. Keep startingLocation if this save has no stored location ID
		if (saveData == null || string.IsNullOrEmpty(saveData.LocationCurrent) || LocationDatabase == null)
			return;

		// 2. Resolve the saved location from the database
		GameLocationSo loadedLocation = LocationDatabase.GetLocationByID(saveData.LocationCurrent);
		if (loadedLocation == null)
			return;

		// 3. Apply the saved location (notifies CameraManager to update confiner bounds and zoom)
		UpdateLocation(loadedLocation);
	}

	#endregion
}
