using System.IO;
using UnityEditor;
using UnityEngine;
/// <summary>
/// Automatically syncs filename-keyed ScriptableObject IDs whenever assets are created,
/// duplicated (Ctrl+D), moved, or renamed in the Project window.
/// Prevents silent duplicate-ID collisions without relying on manually running the Content Validator.
/// </summary>
public class DataAssetIdSyncPostprocessor : AssetPostprocessor
{
	private static bool _saveScheduled;

	private static void OnPostprocessAllAssets(
		string[] importedAssets,
		string[] deletedAssets,
		string[] movedAssets,
		string[] movedFromAssetPaths
	)
	{
		bool anyModified = false;

		// 1. Sync newly created, imported, or Ctrl+D duplicated assets
		anyModified |= ProcessAssetPaths(importedAssets);

		// 2. Sync renamed or moved assets
		anyModified |= ProcessAssetPaths(movedAssets);

		// 3. Defer AssetDatabase.SaveAssets so Unity never complains about saving mid-import
		if (anyModified && !_saveScheduled)
		{
			_saveScheduled = true;
			EditorApplication.delayCall += () =>
			{
				_saveScheduled = false;
				AssetDatabase.SaveAssets();
			};
		}
	}

	private static bool ProcessAssetPaths(string[] assetPaths)
	{
		if (assetPaths == null || assetPaths.Length == 0)
			return false;

		bool anyModified = false;

		for (int i = 0; i < assetPaths.Length; i++)
		{
			string path = assetPaths[i];
			if (string.IsNullOrEmpty(path) || !path.EndsWith(".asset"))
				continue;

			if (TrySyncAssetID(path))
				anyModified = true;
		}

		return anyModified;
	}

	/// <summary>
	/// Synchronizes the ID field of supported ScriptableObject data types to match the asset's filename.
	/// </summary>
	public static bool TrySyncAssetID(string assetPath)
	{
		ScriptableObject asset = AssetDatabase.LoadAssetAtPath<ScriptableObject>(assetPath);
		if (asset == null)
			return false;

		string expectedId = Path.GetFileNameWithoutExtension(assetPath);

		switch (asset)
		{
		case GameFlagSo flag when flag.FlagID != expectedId:
			flag.SyncIDFromAssetName();
			return true;

		case GameStatSo stat when stat.StatID != expectedId:
			stat.SyncIDFromAssetName();
			return true;

		case QuestSo quest when quest.QuestID != expectedId:
			quest.SyncIDFromAssetName();
			return true;

		case GameLocationSo location when location.LocationID != expectedId:
			location.SyncIDFromAssetName();
			return true;

		case ItemDataSo item when item.ItemID != expectedId:
			SerializedObject serializedItem = new SerializedObject(item);
			SerializedProperty idProp = serializedItem.FindProperty("<ItemID>k__BackingField");
			if (idProp != null && idProp.stringValue != expectedId)
			{
				idProp.stringValue = expectedId;
				serializedItem.ApplyModifiedPropertiesWithoutUndo();
				EditorUtility.SetDirty(item);
				return true;
			}
			return false;

		case SkillData skill when skill.ID != expectedId:
			skill.ID = expectedId;
			EditorUtility.SetDirty(skill);
			return true;

		default:
			return false;
		}
	}
}
