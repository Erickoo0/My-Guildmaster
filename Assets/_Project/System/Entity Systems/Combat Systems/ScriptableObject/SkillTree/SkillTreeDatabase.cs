using System.Collections.Generic;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

/// <summary>
/// Central ScriptableObject registry providing SkillData ID-based lookup of SkillTree assets.
/// </summary>
[CreateAssetMenu(fileName = "SkillTreeDatabase", menuName = "Skills/Skill Tree Database")]
public class SkillTreeDatabase : ScriptableObject
{
	[Header("Skill Trees")]
	[SerializeField] private List<SkillTree> _skillTreesList = new List<SkillTree>();

	private Dictionary<string, SkillTree> _skillTreeDictionary;

	#region HELPERS

	private void BuildDictionary()
	{
		if (_skillTreeDictionary != null) return;

		_skillTreeDictionary = new Dictionary<string, SkillTree>();
		if (_skillTreesList == null) return;

		foreach (SkillTree skillTree in _skillTreesList)
		{
			if (skillTree == null || skillTree.SkillData == null)
			{
				Debug.LogWarning($"[SkillTreeDatabase] Null SkillTree or unbound SkillData found in '{name}'.");
				continue;
			}

			if (string.IsNullOrWhiteSpace(skillTree.SkillData.ID))
			{
				Debug.LogWarning($"[SkillTreeDatabase] SkillTree '{skillTree.name}' references a SkillData with an empty ID.");
				continue;
			}

			if (!_skillTreeDictionary.TryAdd(skillTree.SkillData.ID, skillTree))
				Debug.LogWarning($"[SkillTreeDatabase] Duplicate SkillTree for skill ID '{skillTree.SkillData.ID}'.");
		}
	}

	#endregion

	#region LIFECYCLE

	private void OnEnable() => _skillTreeDictionary = null;

#if UNITY_EDITOR
	private void OnValidate() => _skillTreeDictionary = null;
#endif

	#endregion

	#region PUBLIC_API

	/// <summary>
	/// Returns the SkillTree bound to the given SkillData ID, or null if none is registered.
	/// </summary>
	public SkillTree GetSkillTreeByID(string skillDataID)
	{
		if (string.IsNullOrWhiteSpace(skillDataID)) return null;

		BuildDictionary();
		_skillTreeDictionary.TryGetValue(skillDataID, out SkillTree tree);
		return tree;
	}

#if UNITY_EDITOR
	/// <summary>
	/// Scans the project via AssetDatabase and populates the database with all SkillTree assets.
	/// </summary>
	[ContextMenu("Refresh Database")]
	public void AutoPopulateDatabase()
	{
		_skillTreesList ??= new List<SkillTree>();
		_skillTreesList.Clear();

		// 1. Find every SkillTree asset in the project
		string[] guids = AssetDatabase.FindAssets($"t:{nameof(SkillTree)}");

		// 2. Load each asset and add unique entries
		foreach (string guid in guids)
		{
			string path = AssetDatabase.GUIDToAssetPath(guid);
			SkillTree tree = AssetDatabase.LoadAssetAtPath<SkillTree>(path);

			if (tree != null && !_skillTreesList.Contains(tree))
				_skillTreesList.Add(tree);
		}

		// 3. Invalidate the lookup cache and mark the asset dirty
		_skillTreeDictionary = null;
		EditorUtility.SetDirty(this);
		Debug.Log($"[SkillTreeDatabase] Auto-populated {_skillTreesList.Count} skill trees.");
	}
#endif

	#endregion
}
