using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;
/// <summary>
/// One-click Editor audit tool (Tools -> Validate Game Content) that scans Flags, Stats, Quests,
/// DialogueGroups, NpcOverrideStateSo profiles, NPC prefabs, and active scene references for broken links,
/// null requirements, duplicate IDs, and unregistered quests. Clicking any row pings the broken asset.
/// </summary>
public class ContentValidatorWindow : EditorWindow
{

	private readonly List<ValidationIssue> _issues = new List<ValidationIssue>();
	private bool _hasRunValidation;
	private Vector2 _scrollPosition;
	private bool _showErrors = true;
	private bool _showWarnings = true;

	[MenuItem("Tools/Validate Game Content")]
	public static void OpenWindow()
	{
		ContentValidatorWindow window = GetWindow<ContentValidatorWindow>("Content Validator");
		window.minSize = new Vector2(560f, 340f);
		window.RunValidation();
	}
	private enum IssueSeverity
	{
		Warning,
		Error
	}

	private struct ValidationIssue
	{
		public IssueSeverity Severity;
		public string Category;
		public string Message;
		public Object ContextObject;
	}

	#region GUI

	private void OnGUI()
	{
		// 1. Draw action toolbar
		EditorGUILayout.BeginHorizontal(EditorStyles.toolbar);
		if (GUILayout.Button("Run Validation", EditorStyles.toolbarButton, GUILayout.Width(115f)))
			RunValidation();

		if (GUILayout.Button("Fix: Sync All IDs & Quest DB", EditorStyles.toolbarButton, GUILayout.Width(180f)))
			SyncAllIdsAndRefreshDatabases();

		GUILayout.FlexibleSpace();
		_showErrors = GUILayout.Toggle(_showErrors, "Errors", EditorStyles.toolbarButton, GUILayout.Width(60f));
		_showWarnings = GUILayout.Toggle(_showWarnings, "Warnings", EditorStyles.toolbarButton, GUILayout.Width(72f));
		EditorGUILayout.EndHorizontal();

		if (!_hasRunValidation)
		{
			EditorGUILayout.HelpBox("Click 'Run Validation' to scan Flags, Stats, Quests, Dialogues, and NPC Overrides.", MessageType.Info);
			return;
		}

		// 2. Draw summary bar
		int errorCount = 0;
		int warningCount = 0;
		for (int i = 0; i < _issues.Count; i++)
		{
			if (_issues[i].Severity == IssueSeverity.Error) errorCount++;
			else warningCount++;
		}

		if (errorCount == 0 && warningCount == 0)
		{
			EditorGUILayout.HelpBox("All content checks passed! Zero errors and zero warnings found.", MessageType.Info);
			return;
		}

		EditorGUILayout.HelpBox(
			$"Found {errorCount} error(s) and {warningCount} warning(s). Click any item below to ping and select the asset.",
			errorCount > 0 ? MessageType.Error : MessageType.Warning);

		// 3. Draw scrollable clickable issue list
		_scrollPosition = EditorGUILayout.BeginScrollView(_scrollPosition);
		for (int i = 0; i < _issues.Count; i++)
		{
			ValidationIssue issue = _issues[i];
			if (issue.Severity == IssueSeverity.Error && !_showErrors) continue;
			if (issue.Severity == IssueSeverity.Warning && !_showWarnings) continue;

			DrawIssueRow(issue);
		}
		EditorGUILayout.EndScrollView();
	}

	private void DrawIssueRow(ValidationIssue issue)
	{
		EditorGUILayout.BeginHorizontal(EditorStyles.helpBox);

		GUIContent icon = EditorGUIUtility.IconContent(
			issue.Severity == IssueSeverity.Error ? "console.erroricon.sml" : "console.warnicon.sml");
		GUILayout.Label(icon, GUILayout.Width(20f), GUILayout.Height(18f));

		string label = $"[{issue.Category}] {issue.Message}";
		if (GUILayout.Button(label, EditorStyles.label))
		{
			if (issue.ContextObject != null)
			{
				EditorGUIUtility.PingObject(issue.ContextObject);
				Selection.activeObject = issue.ContextObject;
			}
		}

		EditorGUILayout.EndHorizontal();
	}

	#endregion

	#region VALIDATION_PIPELINE

	/// <summary>
	/// Scans all major gameplay content assets and rebuilds the issue report.
	/// </summary>
	public void RunValidation()
	{
		_issues.Clear();
		_hasRunValidation = true;

		ValidateFlags();
		ValidateStats();
		ValidateQuests();
		ValidateDialogues();
		ValidateNpcOverrides();
		ValidateNpcPrefabsAndScene();

		Repaint();
	}

	/// <summary>
	/// One-click repair that syncs every GameFlagSo, GameStatSo, QuestSo, GameLocationSo, and ItemDataSo
	/// ID to its asset filename, refreshes every QuestDatabase, saves assets, and re-runs validation.
	/// </summary>
	private void SyncAllIdsAndRefreshDatabases()
	{
		int syncedCount = 0;

		// 1. Sync IDs across all filename-keyed ScriptableObject assets
		syncedCount += SyncAllAssetsOfType<GameFlagSo>(a => a.SyncIDFromAssetName(), a => a.FlagID);
		syncedCount += SyncAllAssetsOfType<GameStatSo>(a => a.SyncIDFromAssetName(), a => a.StatID);
		syncedCount += SyncAllAssetsOfType<QuestSo>(a => a.SyncIDFromAssetName(), a => a.QuestID);
		syncedCount += SyncAllAssetsOfType<GameLocationSo>(a => a.SyncIDFromAssetName(), a => a.LocationID);
		syncedCount += SyncAllItemIds();

		// 2. Auto-populate all QuestDatabase assets so newly created quests are registered
		foreach (QuestDatabase db in FindAllAssets<QuestDatabase>())
			db.AutoPopulateDatabase();

		AssetDatabase.SaveAssets();
		Debug.Log($"[ContentValidator] Synced {syncedCount} asset ID(s) and refreshed QuestDatabase.");

		RunValidation();
	}

	private void ValidateFlags()
	{
		Dictionary<string, GameFlagSo> seenIds = new Dictionary<string, GameFlagSo>();

		foreach (GameFlagSo flag in FindAllAssets<GameFlagSo>())
		{
			string fileName = Path.GetFileNameWithoutExtension(AssetDatabase.GetAssetPath(flag));

			if (flag.FlagID != fileName)
				AddError("Flag", $"'{flag.name}' has mismatched flagID '{flag.FlagID}' (expected '{fileName}').", flag);

			if (!seenIds.TryAdd(flag.FlagID, flag))
				AddError("Flag", $"Duplicate flagID '{flag.FlagID}' shared by '{seenIds[flag.FlagID].name}' and '{flag.name}'!", flag);
		}
	}

	private void ValidateStats()
	{
		Dictionary<string, GameStatSo> seenIds = new Dictionary<string, GameStatSo>();

		foreach (GameStatSo stat in FindAllAssets<GameStatSo>())
		{
			string fileName = Path.GetFileNameWithoutExtension(AssetDatabase.GetAssetPath(stat));

			if (stat.StatID != fileName)
				AddError("Stat", $"'{stat.name}' has mismatched statID '{stat.StatID}' (expected '{fileName}').", stat);

			if (!seenIds.TryAdd(stat.StatID, stat))
				AddError("Stat", $"Duplicate statID '{stat.StatID}' shared by '{seenIds[stat.StatID].name}' and '{stat.name}'!", stat);
		}
	}

	private void ValidateQuests()
	{
		// 1. Gather all quests registered across QuestDatabase assets
		HashSet<QuestSo> registeredQuests = new HashSet<QuestSo>();
		List<QuestDatabase> databases = FindAllAssets<QuestDatabase>();
		for (int i = 0; i < databases.Count; i++)
		{
			SerializedObject dbSo = new SerializedObject(databases[i]);
			SerializedProperty listProp = dbSo.FindProperty("questDatabase");
			if (listProp == null) continue;

			for (int j = 0; j < listProp.arraySize; j++)
			{
				QuestSo entry = listProp.GetArrayElementAtIndex(j).objectReferenceValue as QuestSo;
				if (entry != null) registeredQuests.Add(entry);
				else AddWarning("QuestDB", $"'{databases[i].name}' contains a null entry at index {j}.", databases[i]);
			}
		}

		// 2. Validate every QuestSo asset
		Dictionary<string, QuestSo> seenIds = new Dictionary<string, QuestSo>();
		foreach (QuestSo quest in FindAllAssets<QuestSo>())
		{
			string fileName = Path.GetFileNameWithoutExtension(AssetDatabase.GetAssetPath(quest));

			if (quest.QuestID != fileName)
				AddError("Quest", $"'{quest.name}' has mismatched questID '{quest.QuestID}' (expected '{fileName}').", quest);

			if (!seenIds.TryAdd(quest.QuestID, quest))
				AddError("Quest", $"Duplicate questID '{quest.QuestID}' on '{quest.name}'.", quest);

			if (databases.Count > 0 && !registeredQuests.Contains(quest))
				AddError("Quest", $"'{quest.name}' is NOT registered in QuestDatabase (AcceptQuest will fail at runtime).", quest);

			if (quest.QuestObjectives == null || quest.QuestObjectives.Count == 0)
			{
				AddWarning("Quest", $"'{quest.name}' has no objectives configured (cannot complete).", quest);
			} else
			{
				for (int i = 0; i < quest.QuestObjectives.Count; i++)
				{
					QuestObjectiveBase objective = quest.QuestObjectives[i];
					if (objective == null)
					{
						AddError("Quest", $"'{quest.name}' has a null objective at index {i}.", quest);
						continue;
					}

					if (objective is QuestObjectiveCount countObj && string.IsNullOrWhiteSpace(countObj.TargetID))
						AddError("Quest", $"'{quest.name}' count objective [{i}] has an empty targetID.", quest);

					if (objective is QuestObjectiveState stateObj)
					{
						if (stateObj.requirement == null)
							AddError("Quest", $"'{quest.name}' state objective [{i}] has a null requirement.", quest);
						else
							ValidateRequirement(stateObj.requirement, "Quest", $"'{quest.name}' objective [{i}]", quest);
					}
				}
			}

			ValidateRewardBundle(quest.QuestRewards, "Quest", $"'{quest.name}' rewards", quest);
		}
	}

	private void ValidateDialogues()
	{
		foreach (DialogueGroup group in FindAllAssets<DialogueGroup>())
		{
			if (group.DialogueNodesList == null || group.DialogueNodesList.Count == 0)
			{
				AddError("Dialogue", $"'{group.name}' has no DialogueNodes.", group);
				continue;
			}

			HashSet<string> nodeIds = new HashSet<string>();
			for (int i = 0; i < group.DialogueNodesList.Count; i++)
			{
				DialogueNode node = group.DialogueNodesList[i];
				if (node == null)
				{
					AddError("Dialogue", $"'{group.name}' has a null node at index {i}.", group);
					continue;
				}

				if (string.IsNullOrWhiteSpace(node.NodeID))
					AddError("Dialogue", $"'{group.name}' node [{i}] has an empty NodeID.", group);
				else if (!nodeIds.Add(node.NodeID))
					AddError("Dialogue", $"'{group.name}' has duplicate NodeID '{node.NodeID}'.", group);

				if (node.DialogueLines == null || node.DialogueLines.Length == 0)
					AddWarning("Dialogue", $"'{group.name}' node '{node.NodeID}' has no dialogue lines.", group);

				if (node.IsEntryNode && (node.RequirementsList == null || node.RequirementsList.Count == 0))
					AddWarning("Dialogue", $"'{group.name}' node '{node.NodeID}' is marked IsEntryNode with 0 requirements (will always match first).", group);

				ValidateRequirementList(node.RequirementsList, "Dialogue", $"'{group.name}' node '{node.NodeID}'", group);
				ValidateDialogueActions(node.NodeEvents, $"'{group.name}' node '{node.NodeID}'", group);
			}

			if (!string.IsNullOrWhiteSpace(group.StartingNodeID) && !nodeIds.Contains(group.StartingNodeID))
				AddError("Dialogue", $"'{group.name}' StartingNodeID '{group.StartingNodeID}' does not match any node.", group);

			// Second pass validates option links and option actions/requirements once full nodeIds set is known
			for (int i = 0; i < group.DialogueNodesList.Count; i++)
			{
				DialogueNode node = group.DialogueNodesList[i];
				if (node?.DialogueOptions == null) continue;

				for (int j = 0; j < node.DialogueOptions.Length; j++)
				{
					DialogueOption option = node.DialogueOptions[j];
					if (option == null) continue;

					if (!string.IsNullOrEmpty(option.TargetNodeID) && !nodeIds.Contains(option.TargetNodeID))
						AddError("Dialogue", $"'{group.name}' node '{node.NodeID}' option '{option.OptionName}' links to missing node '{option.TargetNodeID}'.", group);

					ValidateRequirementList(option.RequirementsList, "Dialogue", $"'{group.name}' node '{node.NodeID}' option '{option.OptionName}'", group);
					ValidateDialogueActions(option.OptionEvents, $"'{group.name}' node '{node.NodeID}' option '{option.OptionName}'", group);
				}
			}
		}
	}

	private void ValidateNpcOverrides()
	{
		// Collect active scene POIs so we can flag typos in TargetPOIList
		HashSet<string> scenePoiIds = new HashSet<string>();
		PointOfInterest[] scenePois = FindObjectsByType<PointOfInterest>(FindObjectsInactive.Include, FindObjectsSortMode.None);
		for (int i = 0; i < scenePois.Length; i++)
		{
			if (scenePois[i] != null && !string.IsNullOrEmpty(scenePois[i].ID))
				scenePoiIds.Add(scenePois[i].ID);
		}

		foreach (NpcOverrideStateSo overrideSo in FindAllAssets<NpcOverrideStateSo>())
		{
			if (overrideSo.RequirementsList == null || overrideSo.RequirementsList.Count == 0)
				AddWarning("Override", $"'{overrideSo.name}' has 0 requirements (it will stay permanently dormant).", overrideSo);
			else
				ValidateRequirementList(overrideSo.RequirementsList, "Override", $"'{overrideSo.name}'", overrideSo);

			if (overrideSo.SetFlagOnArrival && overrideSo.ArrivalFlag == null)
				AddWarning("Override", $"'{overrideSo.name}' has SetFlagOnArrival enabled, but ArrivalFlag is null.", overrideSo);

			if (overrideSo.TargetPOIList == null || overrideSo.TargetPOIList.Count == 0)
			{
				AddWarning("Override", $"'{overrideSo.name}' has no TargetPOIList entries configured.", overrideSo);
			} else if (scenePoiIds.Count > 0)
			{
				for (int i = 0; i < overrideSo.TargetPOIList.Count; i++)
				{
					string poiId = overrideSo.TargetPOIList[i];
					if (string.IsNullOrWhiteSpace(poiId) || !scenePoiIds.Contains(poiId))
						AddWarning("Override", $"'{overrideSo.name}' references POI '{poiId}', which was not found in the active scene.", overrideSo);
				}
			}
		}
	}

	private void ValidateNpcPrefabsAndScene()
	{
		// 1. Check NPC prefabs under Assets/_Project for null override profiles or null dialogue entries
		string[] prefabGuids = AssetDatabase.FindAssets("t:Prefab", new[]
		{
			"Assets/_Project"
		});
		for (int i = 0; i < prefabGuids.Length; i++)
		{
			string path = AssetDatabase.GUIDToAssetPath(prefabGuids[i]);
			GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
			if (prefab == null) continue;

			if (prefab.TryGetComponent(out NPCController controller) && controller.OverrideProfiles != null)
			{
				for (int j = 0; j < controller.OverrideProfiles.Count; j++)
				{
					if (controller.OverrideProfiles[j] == null)
						AddWarning("NPC", $"Prefab '{prefab.name}' has a null NpcOverrideStateSo entry at index {j}.", prefab);
				}
			}

			if (prefab.TryGetComponent(out Npc npc) && npc.DialogueData != null)
			{
				CheckDialogueArray(npc.DialogueData.GlobalDialogueGroups, prefab, "GlobalDialogueGroups");
				CheckDialogueArray(npc.DialogueData.DefaultDialogueGroups, prefab, "DefaultDialogueGroups");
				CheckDialogueArray(npc.DialogueData.HomeDialogueGroups, prefab, "HomeDialogueGroups");
				CheckDialogueArray(npc.DialogueData.WorkDialogueGroups, prefab, "WorkDialogueGroups");
				CheckDialogueArray(npc.DialogueData.HobbyDialogueGroups, prefab, "HobbyDialogueGroups");
				CheckDialogueArray(npc.DialogueData.SleepDialogueGroups, prefab, "SleepDialogueGroups");
			}
		}

		// 2. Check GameFlagManager in active scene for unassigned system stats
		GameFlagManager flagManager = FindFirstObjectByType<GameFlagManager>(FindObjectsInactive.Include);
		if (flagManager != null && flagManager.PlayerCurrentLevelStat == null)
			AddWarning("Scene", "GameFlagManager.playerCurrentLevelStat is unassigned in the active scene.", flagManager);
	}

	#endregion

	#region VALIDATION_HELPERS

	private void ValidateRequirementList(IReadOnlyList<Requirement> requirements, string category, string label, Object context)
	{
		if (requirements == null) return;

		for (int i = 0; i < requirements.Count; i++)
		{
			Requirement req = requirements[i];
			if (req == null)
				AddWarning(category, $"{label} has a null Requirement entry at index {i}.", context);
			else
				ValidateRequirement(req, category, label, context);
		}
	}

	private void ValidateRequirement(Requirement req, string category, string label, Object context)
	{
		switch (req)
		{
		case RequirementGameFlag flagReq when flagReq.requiredGameFlag == null:
			AddError(category, $"{label} has a RequirementGameFlag with requiredGameFlag = null.", context);
			break;

		case RequirementGameStat statReq when statReq.requiredGameStat == null:
			AddError(category, $"{label} has a RequirementGameStat with requiredGameStat = null.", context);
			break;

		case RequirementItem itemReq when itemReq.requiredItem == null:
			AddError(category, $"{label} has a RequirementItem with requiredItem = null.", context);
			break;

		case RequirementQuest questReq when questReq.requiredQuest == null:
			AddError(category, $"{label} has a RequirementQuest with requiredQuest = null.", context);
			break;
		}
	}

	private void ValidateDialogueActions(DialogueAction[] actions, string label, Object context)
	{
		if (actions == null) return;

		for (int i = 0; i < actions.Length; i++)
		{
			DialogueAction action = actions[i];
			if (action == null)
			{
				AddWarning("Dialogue", $"{label} has a null DialogueAction at index {i}.", context);
				continue;
			}

			switch (action)
			{
			case DialogueActionAcceptQuest accept when accept.questToAccept == null:
				AddError("Dialogue", $"{label} has DialogueActionAcceptQuest with questToAccept = null.", context);
				break;

			case DialogueActionCompleteQuest complete when complete.questToComplete == null:
				AddError("Dialogue", $"{label} has DialogueActionCompleteQuest with questToComplete = null.", context);
				break;

			case DialogueActionSetGameFlag setFlag when setFlag.flagToSet == null:
				AddError("Dialogue", $"{label} has DialogueActionSetGameFlag with flagToSet = null.", context);
				break;

			case DialogueActionIncrementStat incStat when incStat.statToIncrement == null:
				AddError("Dialogue", $"{label} has DialogueActionIncrementStat with statToIncrement = null.", context);
				break;

			case DialogueActionGrantRewards grantRewards:
				RewardBundle bundle = GetPrivateField<RewardBundle>(grantRewards, "_rewardBundle");
				ValidateRewardBundle(bundle, "Dialogue", $"{label} GrantRewards", context);
				break;
			}
		}
	}

	private void ValidateRewardBundle(RewardBundle bundle, string category, string label, Object context)
	{
		if (bundle?.RewardsList == null) return;

		for (int i = 0; i < bundle.RewardsList.Count; i++)
		{
			Reward reward = bundle.RewardsList[i];
			if (reward == null)
			{
				AddWarning(category, $"{label} has a null Reward entry at index {i}.", context);
				continue;
			}

			switch (reward)
			{
			case RewardItem itemReward when GetPrivateField<ItemDataSo>(itemReward, "_item") == null:
				AddError(category, $"{label} has a RewardItem with _item = null.", context);
				break;

			case RewardAlchemyRecipe alchemyReward when GetPrivateField<ItemDataSo>(alchemyReward, "_recipe") == null:
				AddError(category, $"{label} has a RewardAlchemyRecipe with _recipe = null.", context);
				break;

			case RewardCraftingRecipe craftingReward when GetPrivateField<ItemDataSo>(craftingReward, "_recipe") == null:
				AddError(category, $"{label} has a RewardCraftingRecipe with _recipe = null.", context);
				break;

			case RewardSetGameFlag flagReward when GetPrivateField<GameFlagSo>(flagReward, "_flag") == null:
				AddError(category, $"{label} has a RewardSetGameFlag with _flag = null.", context);
				break;

			case RewardModifyGameStat statReward when GetPrivateField<GameStatSo>(statReward, "_stat") == null:
				AddError(category, $"{label} has a RewardModifyGameStat with _stat = null.", context);
				break;
			}
		}
	}

	private void CheckDialogueArray(DialogueGroup[] groups, GameObject prefab, string fieldName)
	{
		if (groups == null) return;

		for (int i = 0; i < groups.Length; i++)
		{
			if (groups[i] == null)
				AddWarning("NPC", $"Prefab '{prefab.name}' has a null DialogueGroup in {fieldName}[{i}].", prefab);
		}
	}

	private static TField GetPrivateField<TField>(object target, string fieldName) where TField : class
	{
		if (target == null) return null;
		FieldInfo field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
		return field != null ? field.GetValue(target) as TField : null;
	}

	private static int SyncAllAssetsOfType<T>(Action<T> syncAction, Func<T, string> getId) where T : ScriptableObject
	{
		int count = 0;
		foreach (T asset in FindAllAssets<T>())
		{
			string fileName = Path.GetFileNameWithoutExtension(AssetDatabase.GetAssetPath(asset));
			if (getId(asset) != fileName)
			{
				syncAction(asset);
				count++;
			}
		}
		return count;
	}

	private static int SyncAllItemIds()
	{
		int count = 0;
		foreach (ItemDataSo item in FindAllAssets<ItemDataSo>())
		{
			string fileName = Path.GetFileNameWithoutExtension(AssetDatabase.GetAssetPath(item));
			if (item.ItemID == fileName) continue;

			SerializedObject serializedItem = new SerializedObject(item);
			SerializedProperty idProp = serializedItem.FindProperty("<ItemID>k__BackingField");
			if (idProp != null)
			{
				idProp.stringValue = fileName;
				serializedItem.ApplyModifiedPropertiesWithoutUndo();
				EditorUtility.SetDirty(item);
				count++;
			}
		}
		return count;
	}

	private static List<T> FindAllAssets<T>() where T : Object
	{
		List<T> results = new List<T>();
		string[] guids = AssetDatabase.FindAssets($"t:{typeof(T).Name}");
		for (int i = 0; i < guids.Length; i++)
		{
			T asset = AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(guids[i]));
			if (asset != null)
				results.Add(asset);
		}
		return results;
	}

	private void AddError(string category, string message, Object context) =>
		_issues.Add(new ValidationIssue
		{
			Severity = IssueSeverity.Error,
			Category = category,
			Message = message,
			ContextObject = context
		});

	private void AddWarning(string category, string message, Object context) =>
		_issues.Add(new ValidationIssue
		{
			Severity = IssueSeverity.Warning,
			Category = category,
			Message = message,
			ContextObject = context
		});

	#endregion
}
