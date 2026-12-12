using System.IO;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

/// <summary>
/// ScriptableObject key representing a boolean world or story flag tracked by <see cref="GameFlagManager"/>.
/// Keyed by stable string ID (auto-synced to asset filename) to avoid fragile enum-Index serialization.
/// </summary>
[CreateAssetMenu(fileName = "Flag_New", menuName = "Flags/Game Flag", order = 0)]
public class GameFlagSo : ScriptableObject
{
	[SerializeField] private string flagID;
	[SerializeField, TextArea] private string description;

	/// <summary>
	/// Stable unique identifier for this flag, falling back to the asset name if unset.
	/// </summary>
	public string FlagID => !string.IsNullOrEmpty(flagID) ? flagID : name;

	/// <summary>
	/// Optional designer note describing when and why this flag is set.
	/// </summary>
	public string Description => description;

#if UNITY_EDITOR
	private void OnValidate() => SyncIDFromAssetName();

	/// <summary>
	/// Synchronizes <see cref="flagID"/> with the Unity asset filename.
	/// </summary>
	public void SyncIDFromAssetName()
	{
		string path = AssetDatabase.GetAssetPath(this);
		if (string.IsNullOrEmpty(path))
			return;

		string fileName = Path.GetFileNameWithoutExtension(path);
		if (flagID != fileName)
		{
			flagID = fileName;
			EditorUtility.SetDirty(this);
		}
	}
#endif
}
