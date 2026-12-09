using System.Collections.Generic;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

/// <summary>
/// Central ScriptableObject registry providing ID-based lookup of SkillData assets.
/// </summary>
[CreateAssetMenu(fileName = "SkillDataDatabase", menuName = "Skills/SkillData Database", order = 1)]
public class SkillDataDatabase : ScriptableObject
{
	[Header("Skill Data")]
	[SerializeField] private List<SkillData> _skillList = new List<SkillData>();

	private Dictionary<string, SkillData> _skillDictionary;

	#region HELPERS

	private void BuildDictionary()
	{
		if (_skillDictionary != null) return;

		_skillDictionary = new Dictionary<string, SkillData>();
		if (_skillList == null) return;

		foreach (SkillData skill in _skillList)
		{
			if (skill == null)
			{
				Debug.LogWarning($"[SkillDataDatabase] Null SkillData entry found in '{name}'.");
				continue;
			}

			if (string.IsNullOrWhiteSpace(skill.ID))
			{
				Debug.LogWarning($"[SkillDataDatabase] SkillData '{skill.name}' has an empty ID.");
				continue;
			}

			if (!_skillDictionary.TryAdd(skill.ID, skill))
				Debug.LogWarning($"[SkillDataDatabase] Duplicate skill ID found: '{skill.ID}'. IDs must be unique.");
		}
	}

	#endregion

	#region LIFECYCLE

	private void OnEnable() => _skillDictionary = null;

#if UNITY_EDITOR
	private void OnValidate() => _skillDictionary = null;
#endif

	#endregion

	#region PUBLIC_API

	/// <summary>
	/// Looks up a SkillData asset by ID and casts it to the requested subtype.
	/// </summary>
	public T GetSkillDataByID<T>(string skillID) where T : SkillData
	{
		if (string.IsNullOrWhiteSpace(skillID)) return null;

		BuildDictionary();

		if (_skillDictionary.TryGetValue(skillID, out SkillData skillData) && skillData is T typedData)
			return typedData;

		Debug.LogError($"[SkillDataDatabase] Could not find skill with ID '{skillID}'.");
		return null;
	}

#if UNITY_EDITOR
	/// <summary>
	/// Scans the project via AssetDatabase and populates the database with all SkillData assets.
	/// </summary>
	[ContextMenu("Refresh Database")]
	public void AutoPopulateDatabase()
	{
		_skillList ??= new List<SkillData>();
		_skillList.Clear();

		// 1. Find every SkillData asset in the project
		string[] guids = AssetDatabase.FindAssets($"t:{nameof(SkillData)}");

		// 2. Load each asset and add unique entries to the list
		foreach (string guid in guids)
		{
			string path = AssetDatabase.GUIDToAssetPath(guid);
			SkillData skill = AssetDatabase.LoadAssetAtPath<SkillData>(path);

			if (skill != null && !_skillList.Contains(skill))
				_skillList.Add(skill);
		}

		// 3. Invalidate the lookup cache and mark the asset dirty
		_skillDictionary = null;
		EditorUtility.SetDirty(this);
		Debug.Log($"[SkillDataDatabase] Auto-populated {_skillList.Count} skills.");
	}
#endif

	#endregion
}
