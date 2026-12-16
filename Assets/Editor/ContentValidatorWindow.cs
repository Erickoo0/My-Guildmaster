using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;
/// <summary>
/// One-click Editor audit tool (Tools -> Validate Game Content) that scans all 5 project Databases,
/// Flags, Stats, Items, Locations, Skills, Quests (including QuestObjectiveCount TargetIDs),
/// DialogueGroups, NpcOverrideStateSo profiles, ResearchTrees, DungeonData, NPC prefabs, and active scene references.
/// Clicking any issue row pings and selects the broken asset.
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
		window.minSize = new Vector2(600f, 360f);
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

		if (GUILayout.Button("Fix: Sync All IDs & Refresh All DBs", EditorStyles.toolbarButton, GUILayout.Width(215f)))
			SyncAllIdsAndRefreshDatabases();

		GUILayout.FlexibleSpace();
		_showErrors = GUILayout.Toggle(_showErrors, "Errors", EditorStyles.toolbarButton, GUILayout.Width(60f));
		_showWarnings = GUILayout.Toggle(_showWarnings, "Warnings", EditorStyles.toolbarButton, GUILayout.Width(72f));
		EditorGUILayout.EndHorizontal();

		if (!_hasRunValidation)
		{
			EditorGUILayout.HelpBox("Click 'Run Validation' to scan all Databases, Flags, Stats, Quests, Dialogues, NPC Overrides, Research, and Dungeons.", MessageType.Info);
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
	/// Scans all gameplay content assets, databases, prefabs, and active scene references and rebuilds the issue report.
	/// </summary>
	public void RunValidation()
	{
		_issues.Clear();
		_hasRunValidation = true;

		// Build valid target ID set (all ItemIDs + all entity prefab ControllerBase IDs) for QuestObjectiveCount validation
		HashSet<string> validTargetIds = CollectValidQuestTargetIds();

		ValidateFlags();
		ValidateStats();
		ValidateItemsAndDatabase();
		ValidateLocationsAndDatabase();
		ValidateSkillsAndDatabases();
		ValidateQuests(validTargetIds);
		ValidateDialogues();
		ValidateNpcOverrides();
		ValidateResearchTrees();
		ValidateDungeons();
		ValidateNpcPrefabsAndScene();

		Repaint();
	}

	/// <summary>
	/// One-click repair that syncs every filename-keyed ScriptableObject ID across the project,
	/// refreshes all 5 project databases (Quest, Item, Location, SkillData, SkillTree), saves assets, and re-runs validation.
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
		syncedCount += SyncAllSkillIds();

		// 2. Auto-populate all 5 project databases so newly created assets are always registered
		foreach (QuestDatabase db in FindAllAssets<QuestDatabase>()) db.AutoPopulateDatabase();
		foreach (ItemDatabase db in FindAllAssets<ItemDatabase>()) db.AutoPopulateDatabase();
		foreach (LocationDatabase db in FindAllAssets<LocationDatabase>()) db.AutoPopulateDatabase();
		foreach (SkillDataDatabase db in FindAllAssets<SkillDataDatabase>()) db.AutoPopulateDatabase();
		foreach (SkillTreeDatabase db in FindAllAssets<SkillTreeDatabase>()) db.AutoPopulateDatabase();

		AssetDatabase.SaveAssets();
		Debug.Log($"[ContentValidator] Synced {syncedCount} asset ID(s) and refreshed all 5 databases.");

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

	private void ValidateItemsAndDatabase()
	{
		// 1. Gather all items registered in ItemDatabase assets
		HashSet<ItemDataSo> registeredItems = new HashSet<ItemDataSo>();
		List<ItemDatabase> databases = FindAllAssets<ItemDatabase>();
		for (int i = 0; i < databases.Count; i++)
		{
			List<ItemDataSo> list = databases[i].allItems;
			if (list == null) continue;

			for (int j = 0; j < list.Count; j++)
			{
				if (list[j] != null) registeredItems.Add(list[j]);
				else AddWarning("ItemDB", $"'{databases[i].name}' contains a null entry at index {j}.", databases[i]);
			}
		}

		// 2. Validate every ItemDataSo asset
		Dictionary<string, ItemDataSo> seenIds = new Dictionary<string, ItemDataSo>();
		foreach (ItemDataSo item in FindAllAssets<ItemDataSo>())
		{
			string fileName = Path.GetFileNameWithoutExtension(AssetDatabase.GetAssetPath(item));

			if (item.ItemID != fileName)
				AddError("Item", $"'{item.name}' has mismatched ItemID '{item.ItemID}' (expected '{fileName}').", item);

			if (!seenIds.TryAdd(item.ItemID, item))
				AddError("Item", $"Duplicate ItemID '{item.ItemID}' shared by '{seenIds[item.ItemID].name}' and '{item.name}'!", item);

			if (databases.Count > 0 && !registeredItems.Contains(item))
				AddError("Item", $"'{item.name}' is NOT registered in ItemDatabase (Save/Load and recipes will fail to find it).", item);
		}
	}

	private void ValidateLocationsAndDatabase()
	{
		// 1. Gather all locations registered in LocationDatabase assets
		HashSet<GameLocationSo> registeredLocations = new HashSet<GameLocationSo>();
		List<LocationDatabase> databases = FindAllAssets<LocationDatabase>();
		for (int i = 0; i < databases.Count; i++)
		{
			List<GameLocationSo> list = databases[i].GameLocations;
			if (list == null) continue;

			for (int j = 0; j < list.Count; j++)
			{
				if (list[j] != null) registeredLocations.Add(list[j]);
				else AddWarning("LocationDB", $"'{databases[i].name}' contains a null entry at index {j}.", databases[i]);
			}
		}

		// 2. Validate every GameLocationSo asset
		Dictionary<string, GameLocationSo> seenIds = new Dictionary<string, GameLocationSo>();
		foreach (GameLocationSo location in FindAllAssets<GameLocationSo>())
		{
			string fileName = Path.GetFileNameWithoutExtension(AssetDatabase.GetAssetPath(location));

			if (location.LocationID != fileName)
				AddError("Location", $"'{location.name}' has mismatched LocationID '{location.LocationID}' (expected '{fileName}').", location);

			if (!seenIds.TryAdd(location.LocationID, location))
				AddError("Location", $"Duplicate LocationID '{location.LocationID}' shared by '{seenIds[location.LocationID].name}' and '{location.name}'!", location);

			if (databases.Count > 0 && !registeredLocations.Contains(location))
				AddError("Location", $"'{location.name}' is NOT registered in LocationDatabase (Save/Load zone restore will fail).", location);
		}
	}

	private void ValidateSkillsAndDatabases()
	{
		// 1. Gather registered SkillData entries
		HashSet<SkillData> registeredSkills = new HashSet<SkillData>();
		List<SkillDataDatabase> skillDbs = FindAllAssets<SkillDataDatabase>();
		for (int i = 0; i < skillDbs.Count; i++)
			CollectSerializedListEntries(skillDbs[i], "_skillList", "SkillDB", registeredSkills);

		Dictionary<string, SkillData> seenSkillIds = new Dictionary<string, SkillData>();
		foreach (SkillData skill in FindAllAssets<SkillData>())
		{
			string fileName = Path.GetFileNameWithoutExtension(AssetDatabase.GetAssetPath(skill));

			if (skill.ID != fileName)
				AddError("Skill", $"'{skill.name}' has mismatched ID '{skill.ID}' (expected '{fileName}').", skill);

			if (!seenSkillIds.TryAdd(skill.ID, skill))
				AddError("Skill", $"Duplicate SkillData ID '{skill.ID}' shared by '{seenSkillIds[skill.ID].name}' and '{skill.name}'!", skill);

			if (skillDbs.Count > 0 && !registeredSkills.Contains(skill))
				AddError("Skill", $"'{skill.name}' is NOT registered in SkillDataDatabase.", skill);

			ValidateRequirementList(skill.RequirementsList, "Skill", $"'{skill.name}'", skill);
		}

		// 2. Gather registered SkillTree entries
		HashSet<SkillTree> registeredTrees = new HashSet<SkillTree>();
		List<SkillTreeDatabase> treeDbs = FindAllAssets<SkillTreeDatabase>();
		for (int i = 0; i < treeDbs.Count; i++)
			CollectSerializedListEntries(treeDbs[i], "_skillTreesList", "SkillTreeDB", registeredTrees);

		Dictionary<string, SkillTree> seenTreeSkillIds = new Dictionary<string, SkillTree>();
		foreach (SkillTree tree in FindAllAssets<SkillTree>())
		{
			if (tree.SkillData == null)
				AddError("SkillTree", $"'{tree.name}' has no SkillData assigned.", tree);
			else if (!string.IsNullOrWhiteSpace(tree.SkillData.ID) && !seenTreeSkillIds.TryAdd(tree.SkillData.ID, tree))
				AddError("SkillTree", $"Duplicate SkillTree for SkillData '{tree.SkillData.ID}' ('{seenTreeSkillIds[tree.SkillData.ID].name}' and '{tree.name}').", tree);

			if (treeDbs.Count > 0 && !registeredTrees.Contains(tree))
				AddError("SkillTree", $"'{tree.name}' is NOT registered in SkillTreeDatabase.", tree);
		}
	}

	private void ValidateQuests(HashSet<string> validTargetIds)
	{
		// 1. Gather all quests registered across QuestDatabase assets
		HashSet<QuestSo> registeredQuests = new HashSet<QuestSo>();
		List<QuestDatabase> databases = FindAllAssets<QuestDatabase>();
		for (int i = 0; i < databases.Count; i++)
			CollectSerializedListEntries(databases[i], "questDatabase", "QuestDB", registeredQuests);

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

					if (objective is QuestObjectiveCount countObj)
					{
						if (string.IsNullOrWhiteSpace(countObj.TargetID))
							AddError("Quest", $"'{quest.name}' count objective [{i}] has an empty targetID.", quest);
						else if (!validTargetIds.Contains(countObj.TargetID))
							AddWarning("Quest", $"'{quest.name}' count objective [{i}] TargetID '{countObj.TargetID}' does not match any ItemID or entity prefab entityID.", quest);
					}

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

	private void ValidateResearchTrees()
	{
		foreach (ResearchTree tree in FindAllAssets<ResearchTree>())
		{
			if (tree.ResearchNodesList == null) continue;

			HashSet<string> seenNodeIds = new HashSet<string>();
			for (int i = 0; i < tree.ResearchNodesList.Count; i++)
			{
				ResearchNode node = tree.ResearchNodesList[i];
				if (node == null) continue;

				if (string.IsNullOrWhiteSpace(node.ID))
					AddError("Research", $"'{tree.name}' node [{i}] has an empty ID.", tree);
				else if (!seenNodeIds.Add(node.ID))
					AddError("Research", $"'{tree.name}' has duplicate node ID '{node.ID}'.", tree);

				ValidateRewardBundle(node.RewardBundle, "Research", $"'{tree.name}' node '{node.ID}' rewards", tree);
			}
		}
	}

	private void ValidateDungeons()
	{
		foreach (DungeonData dungeon in FindAllAssets<DungeonData>())
		{
			if (dungeon.DungeonLocation == null)
				AddError("Dungeon", $"'{dungeon.name}' has no DungeonLocation assigned.", dungeon);

			if (dungeon.EnemySpawnPool == null || dungeon.EnemySpawnPool.Count == 0)
			{
				AddWarning("Dungeon", $"'{dungeon.name}' has an empty EnemySpawnPool.", dungeon);
			} else
			{
				for (int i = 0; i < dungeon.EnemySpawnPool.Count; i++)
				{
					if (dungeon.EnemySpawnPool[i].EnemyPrefab == null)
						AddError("Dungeon", $"'{dungeon.name}' EnemySpawnPool[{i}] has a null EnemyPrefab.", dungeon);
				}
			}

			if (dungeon.RewardSettings?.LootPool != null && dungeon.RewardSettings.LootPool.Count > 0)
			{
				if (dungeon.RewardSettings.MaxItemRolls <= 0)
					AddError("Dungeon", $"'{dungeon.name}' has loot entries configured, but MaxItemRolls is 0 (no items will ever drop!).", dungeon);

				for (int i = 0; i < dungeon.RewardSettings.LootPool.Count; i++)
				{
					if (dungeon.RewardSettings.LootPool[i].Item == null)
						AddError("Dungeon", $"'{dungeon.name}' LootPool[{i}] has a null Item.", dungeon);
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

	private HashSet<string> CollectValidQuestTargetIds()
	{
		HashSet<string> validIds = new HashSet<string>();

		// 1. Collect all ItemDataSo IDs (pickup count objectives)
		foreach (ItemDataSo item in FindAllAssets<ItemDataSo>())
		{
			if (!string.IsNullOrWhiteSpace(item.ItemID))
				validIds.Add(item.ItemID);
		}

		// 2. Collect all ControllerBase entityIDs on prefabs under Assets/_Project (mob kill objectives)
		string[] prefabGuids = AssetDatabase.FindAssets("t:Prefab", new[]
		{
			"Assets/_Project"
		});
		for (int i = 0; i < prefabGuids.Length; i++)
		{
			GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(prefabGuids[i]));
			if (prefab != null && prefab.TryGetComponent(out ControllerBase controller))
			{
				string targetId = controller.GetTargetID();
				if (!string.IsNullOrWhiteSpace(targetId))
					validIds.Add(targetId);
			}
		}

		return validIds;
	}

	private void CollectSerializedListEntries<TEntry>(Object databaseAsset, string propertyName, string category, HashSet<TEntry> destination)
		where TEntry : Object
	{
		SerializedObject dbSo = new SerializedObject(databaseAsset);
		SerializedProperty listProp = dbSo.FindProperty(propertyName);
		if (listProp == null) return;

		for (int i = 0; i < listProp.arraySize; i++)
		{
			TEntry entry = listProp.GetArrayElementAtIndex(i).objectReferenceValue as TEntry;
			if (entry != null) destination.Add(entry);
			else AddWarning(category, $"'{databaseAsset.name}' contains a null entry at index {i}.", databaseAsset);
		}
	}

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

	private static int SyncAllSkillIds()
	{
		int count = 0;
		foreach (SkillData skill in FindAllAssets<SkillData>())
		{
			string fileName = Path.GetFileNameWithoutExtension(AssetDatabase.GetAssetPath(skill));
			if (skill.ID == fileName) continue;

			skill.ID = fileName;
			EditorUtility.SetDirty(skill);
			count++;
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
