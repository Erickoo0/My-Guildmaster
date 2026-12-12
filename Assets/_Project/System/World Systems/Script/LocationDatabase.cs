using System.Collections.Generic;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

/// <summary>
/// Lookup database mapping persistent LocationID strings to their corresponding <see cref="GameLocationSo"/> assets.
/// </summary>
[CreateAssetMenu(fileName = "LocationDatabase", menuName = "World/Location Database")]
public class LocationDatabase : ScriptableObject
{
	public List<GameLocationSo> GameLocations = new List<GameLocationSo>();

	private Dictionary<string, GameLocationSo> _gameLocationsDictionary;

	private void OnEnable() => _gameLocationsDictionary = null;

	/// <summary>
	/// Rebuilds the location lookup dictionary from <see cref="GameLocations"/>.
	/// </summary>
	public void Initialize()
	{
		// 1. Create a fresh lookup dictionary
		_gameLocationsDictionary = new Dictionary<string, GameLocationSo>();

		// 2. Register every valid location by its unique LocationID
		foreach (GameLocationSo location in GameLocations)
		{
			if (location == null || string.IsNullOrEmpty(location.LocationID))
				continue;

			if (!_gameLocationsDictionary.TryAdd(location.LocationID, location))
				Debug.LogWarning($"[LocationDatabase] Duplicate LocationID found: '{location.LocationID}'. IDs must be unique!");
		}
	}

	/// <summary>
	/// Returns the <see cref="GameLocationSo"/> matching <paramref name="locationID"/>, or null if not found.
	/// </summary>
	public GameLocationSo GetLocationByID(string locationID)
	{
		if (string.IsNullOrEmpty(locationID))
			return null;

		if (_gameLocationsDictionary == null)
			Initialize();

		return _gameLocationsDictionary.GetValueOrDefault(locationID);
	}

#if UNITY_EDITOR
	/// <summary>
	/// Scans the Unity project for all <see cref="GameLocationSo"/> assets and repopulates <see cref="GameLocations"/>.
	/// </summary>
	[ContextMenu("Refresh Database")]
	public void AutoPopulateDatabase()
	{
		// 1. Reset the location list and invalidate the cached lookup dictionary
		GameLocations ??= new List<GameLocationSo>();
		GameLocations.Clear();
		_gameLocationsDictionary = null;

		// 2. Find and load every GameLocationSo asset in the project
		string[] guids = AssetDatabase.FindAssets($"t:{nameof(GameLocationSo)}");
		foreach (string guid in guids)
		{
			string path = AssetDatabase.GUIDToAssetPath(guid);
			GameLocationSo location = AssetDatabase.LoadAssetAtPath<GameLocationSo>(path);

			if (location != null && !GameLocations.Contains(location))
				GameLocations.Add(location);
		}

		// 3. Mark the asset dirty so Unity saves the updated list
		EditorUtility.SetDirty(this);
		Debug.Log($"[LocationDatabase] Successfully auto-populated {GameLocations.Count} locations.");
	}
#endif
}
