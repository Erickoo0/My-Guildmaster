using System.IO;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

/// <summary>
/// ScriptableObject key representing an integer world or progression stat tracked by <see cref="GameFlagManager"/>.
/// Keyed by stable string ID (auto-synced to asset filename) to avoid fragile enum-index serialization.
/// </summary>
[CreateAssetMenu(fileName = "Stat_New", menuName = "Flags/Game Stat", order = 1)]
public class GameStatSo : ScriptableObject
{
	[SerializeField] private string statID;
	[SerializeField] private int defaultValue = 0;
	[SerializeField, TextArea] private string description;

	/// <summary>
	/// Stable unique identifier for this stat, falling back to the asset name if unset.
	/// </summary>
	public string StatID => !string.IsNullOrEmpty(statID) ? statID : name;

	/// <summary>
	/// Default value returned before this stat is explicitly set at runtime.
	/// </summary>
	public int DefaultValue => defaultValue;

	/// <summary>
	/// Optional designer note describing how this stat is used.
	/// </summary>
	public string Description => description;

#if UNITY_EDITOR
	private void OnValidate() => SyncIDFromAssetName();

	/// <summary>
	/// Synchronizes <see cref="statID"/> with the Unity asset filename.
	/// </summary>
	public void SyncIDFromAssetName()
	{
		string path = AssetDatabase.GetAssetPath(this);
		if (string.IsNullOrEmpty(path))
			return;

		string fileName = Path.GetFileNameWithoutExtension(path);
		if (statID != fileName)
		{
			statID = fileName;
			EditorUtility.SetDirty(this);
		}
	}
#endif
}
