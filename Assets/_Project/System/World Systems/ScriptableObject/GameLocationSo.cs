using System.IO;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

/// <summary>
/// ScriptableObject key representing an exterior zone, building interior, or dungeon area in the game world.
/// Keyed by stable string ID (auto-synced to asset filename) to avoid fragile enum-index serialization.
/// </summary>
[CreateAssetMenu(fileName = "Location_New", menuName = "World/Game Location", order = 0)]
public class GameLocationSo : ScriptableObject
{
	[Header("Identity")]
	[SerializeField] private string _locationID;
	[SerializeField] private string _displayName;

	[Header("Rules")]
	[Tooltip("Allows the player to place furniture and station props inside this location.")]
	[SerializeField] private bool _allowPropPlacement;

	/// <summary>
	/// Stable unique identifier for this location, falling back to the asset name if unset.
	/// </summary>
	public string LocationID => !string.IsNullOrEmpty(_locationID) ? _locationID : name;

	/// <summary>
	/// Human-readable location name for UI and logs, falling back to <see cref="LocationID"/> if unset.
	/// </summary>
	public string DisplayName => !string.IsNullOrEmpty(_displayName) ? _displayName : LocationID;

	/// <summary>
	/// True when the player is permitted to place props inside this location.
	/// </summary>
	public bool AllowPropPlacement => _allowPropPlacement;

	public override string ToString() => DisplayName;

#if UNITY_EDITOR
	private void OnValidate() => SyncIDFromAssetName();

	/// <summary>
	/// Synchronizes <see cref="_locationID"/> with the Unity asset filename.
	/// </summary>
	public void SyncIDFromAssetName()
	{
		string path = AssetDatabase.GetAssetPath(this);
		if (string.IsNullOrEmpty(path))
			return;

		string fileName = Path.GetFileNameWithoutExtension(path);
		if (_locationID != fileName)
		{
			_locationID = fileName;
			EditorUtility.SetDirty(this);
		}
	}
#endif
}
