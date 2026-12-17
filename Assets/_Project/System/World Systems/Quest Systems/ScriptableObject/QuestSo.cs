using System.Collections.Generic;
using System.IO;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

/// <summary>
/// Static blueprint ScriptableObject defining a quest's metadata and list of objectives.
/// </summary>
[CreateAssetMenu(fileName = "Quest_New", menuName = "Quest/Quest Data", order = 0)]
public class QuestSo : ScriptableObject
{
	[Header("Quest Info")]
	[SerializeField] private string questID;
	[SerializeField] private string questName;
	[SerializeField, TextArea] private string questDescription;

	[Header("Objectives")]
	[SerializeField, SerializeReference, SubclassSelector]
	private List<QuestObjectiveBase> questObjectives = new List<QuestObjectiveBase>();

	[Header("Rewards")]
	[SerializeField] private RewardBundle questRewards = new RewardBundle
	{
		ShowRewardMenu = true
	};

	public string QuestID => !string.IsNullOrEmpty(questID) ? questID : name;
	public string QuestName => questName;
	public string QuestDescription => questDescription;
	public List<QuestObjectiveBase> QuestObjectives => questObjectives;
	public RewardBundle QuestRewards => questRewards;

#if UNITY_EDITOR
	private void OnValidate() => SyncIDFromAssetName();

	/// <summary>
	/// Synchronizes <see cref="questID"/> with the Unity asset filename to prevent duplicate IDs after asset duplication.
	/// </summary>
	public void SyncIDFromAssetName()
	{
		string path = AssetDatabase.GetAssetPath(this);
		if (string.IsNullOrEmpty(path))
			return;

		string fileName = Path.GetFileNameWithoutExtension(path);
		if (questID != fileName)
		{
			questID = fileName;
			EditorUtility.SetDirty(this);
		}
	}
#endif
}
