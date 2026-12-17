using System.Collections.Generic;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

/// <summary>
/// Central registry mapping unique quest IDs to their <see cref="QuestSo"/> blueprints.
/// </summary>
[CreateAssetMenu(fileName = "QuestDatabase", menuName = "Quest/Quest Database", order = 0)]
public class QuestDatabase : ScriptableObject
{
	[Header("Database")]
	[SerializeField] private List<QuestSo> questDatabase = new List<QuestSo>();

	private Dictionary<string, QuestSo> _questDictionary;

#if UNITY_EDITOR
	#region EDITOR

	/// <summary>
	/// Scans the project for all <see cref="QuestSo"/> assets and rebuilds the serialized list.
	/// </summary>
	[ContextMenu("Refresh Database")]
	public void AutoPopulateDatabase()
	{
		// 1. Clear existing list and stale runtime cache
		questDatabase.Clear();
		_questDictionary = null;

		// 2. Find every QuestSo asset in the project and sync each QuestID to its filename
		string[] guids = AssetDatabase.FindAssets($"t:{nameof(QuestSo)}");
		foreach (string guid in guids)
		{
			string path = AssetDatabase.GUIDToAssetPath(guid);
			QuestSo quest = AssetDatabase.LoadAssetAtPath<QuestSo>(path);

			if (quest != null && !questDatabase.Contains(quest))
			{
				quest.SyncIDFromAssetName();
				questDatabase.Add(quest);
			}
		}

		// 3. Mark dirty so Unity saves the refreshed database
		EditorUtility.SetDirty(this);
		Debug.Log($"[QuestDatabase] Successfully auto-populated {questDatabase.Count} quests.");
	}

	#endregion
#endif

	#region PUBLIC_API

	/// <summary>
	/// Rebuilds the runtime ID-to-quest lookup dictionary from the serialized quest list.
	/// </summary>
	public void SetupDictionary()
	{
		_questDictionary = new Dictionary<string, QuestSo>();

		foreach (QuestSo quest in questDatabase)
		{
			if (quest == null)
			{
				Debug.LogWarning("[QuestDatabase] Null QuestSo entry found in database.");
				continue;
			}

			string questID = quest.QuestID;
			if (string.IsNullOrEmpty(questID))
			{
				Debug.LogWarning($"[QuestDatabase] Quest asset '{quest.name}' has an empty QuestID.");
				continue;
			}

			if (!_questDictionary.TryAdd(questID, quest))
				Debug.LogWarning($"[QuestDatabase] Duplicate Quest ID found: '{questID}'. IDs must be unique!");
		}
	}

	/// <summary>
	/// Looks up a <see cref="QuestSo"/> by its unique ID.
	/// </summary>
	public QuestSo GetQuestByID(string questID)
	{
		if (string.IsNullOrEmpty(questID))
			return null;

		if (_questDictionary == null)
			SetupDictionary();

		if (_questDictionary.TryGetValue(questID, out QuestSo questData))
			return questData;

		Debug.LogWarning($"[QuestDatabase] Could not find quest with ID '{questID}'.");
		return null;
	}

	#endregion
}
