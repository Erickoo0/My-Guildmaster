using System;
using UnityEngine;
public enum MenuType
{
	None, Inventory, Quest, SkillTree, Crafting, Worker, Alchemy, Research
}

public static class EventBus
{
	//-----------------------Dialogue Events--------------------------
	// Signals when a dialogue option is selected that has an action
	public static event Action<string, object> OnDialogueEventRequested;
	public static void RequestDialogueEvent(string dialogueEvent, object data) => OnDialogueEventRequested?.Invoke(dialogueEvent, data);

	//-----------------------Time Events--------------------------
	public static event EventHandler<TimeSpan> OnWorldTimeChanged;
	public static void RequestUpdateWorldTime(object sender, TimeSpan time) => OnWorldTimeChanged?.Invoke(sender, time);

	public static event EventHandler<TimeSpan> OnDayChanged;
	public static void NotifyDayChanged(object sender, TimeSpan time) => OnDayChanged?.Invoke(sender, time);

	//-----------------------Stat/Flag Events--------------------------
	public static event Action<FlagKeys.GameFlag, bool> OnGameFlagChanged;
	public static void RequestGameFlagChanged(FlagKeys.GameFlag flag, bool state) => OnGameFlagChanged?.Invoke(flag, state);

	public static event Action<FlagKeys.GameStat, int> OnGameStatChanged;
	public static void RequestGameStatChanged(FlagKeys.GameStat stat, int value) => OnGameStatChanged?.Invoke(stat, value);

	//-----------------------UI Events--------------------------
	public static event Action<GameObject> OnMenuOpenRequested;
	public static void RequestOpenMenu(GameObject menu) => OnMenuOpenRequested?.Invoke(menu);

	public static event Action<GameObject> OnMenuCloseRequested;
	public static void RequestCloseMenu(GameObject menu = null) => OnMenuCloseRequested?.Invoke(menu);

	// Used for prefabs which can't hold references to GameObject UI menus
	public static event Action<MenuType> OnMenuToggleRequested;
	public static void RequestMenuToggle(MenuType menuType) => OnMenuToggleRequested?.Invoke(menuType);

	public static event Action<GameObject> OnMenuClosed;
	public static void NotifyMenuClosed(GameObject menu) => OnMenuClosed?.Invoke(menu);

	public static event Action<bool> OnPlayerMovementToggleRequested;
	public static void RequestPlayerMovementToggle(bool canMove) => OnPlayerMovementToggleRequested?.Invoke(canMove);

	public static event Action<IItemStorage> OnStorageOpenRequested;
	public static void RequestOpenStorage(IItemStorage storage) => OnStorageOpenRequested?.Invoke(storage);

	public static event Action<string> OnAnnouncementRequested;
	public static void RequestAnnouncement(string message) => OnAnnouncementRequested?.Invoke(message);

	public static event Action OnAnnouncementClearRequested;
	public static void RequestClearAnnouncement() => OnAnnouncementClearRequested?.Invoke();

	//--------------------------QuestUI Events-------------------------
	public static event Action<string, int> OnUpdateQuestObjectiveRequested;
	public static void RequestUpdateQuestObjective(string targetID, int number) => OnUpdateQuestObjectiveRequested?.Invoke(targetID, number);

	public static event Action OnUpdateQuestRequested;
	public static void RequestUpdateQuest() => OnUpdateQuestRequested?.Invoke();

	public static event Action<string> OnQuestProgressCompleted;
	public static void RequestQuestProgressCompleted(string questID) => OnQuestProgressCompleted?.Invoke(questID);

	//--------------------------Combat Events-------------------------
	public static event Action<int, Vector3> OnFloatingTextRequested;
	public static void RequestFloatingText(int amount, Vector3 position) => OnFloatingTextRequested?.Invoke(amount, position);

	public static event Action<GameObject> OnEntityDeathRequested;
	public static void RequestEntityDeathUpdate(GameObject entity) => OnEntityDeathRequested?.Invoke(entity);

	//-------------------------Skill Tree Events-------------------------
	public static event Action<string> OnSkillTreeLedgerChanged;
	public static void RequestSkillTreeLedgerChanged(string skillDataID) => OnSkillTreeLedgerChanged?.Invoke(skillDataID);

	//-------------------------Hit Impact Events-------------------------
	public static event Action<float, Vector3> OnHitImpactRequested;
	public static void RequestHitImpact(float hitImpact, Vector3 position) => OnHitImpactRequested?.Invoke(hitImpact, position);

	//-------------------------Worker/Sustenance Events-------------------------
	public static event Action<int> OnTotalSustenanceChanged;
	public static void NotifyTotalSustenanceChanged(int newTotal) => OnTotalSustenanceChanged?.Invoke(newTotal);

	public static event Action OnWorkerDataChanged;
	public static void NotifyWorkerDataChanged() => OnWorkerDataChanged?.Invoke();

	public static event Action OnWorkerStationRegistryChanged;
	public static void NotifyWorkerStationRegistryChanged() => OnWorkerStationRegistryChanged?.Invoke();

	public static event Action<WorkerHired> OnWorkerHireRequested;
	public static void RequestWorkerHire(WorkerHired workerHired) => OnWorkerHireRequested?.Invoke(workerHired);

	public static event Action<WorkerHired> OnWorkerReleaseRequested;
	public static void RequestWorkerRelease(WorkerHired workerHired) => OnWorkerReleaseRequested?.Invoke(workerHired);

	public static event Action<WorkerHired, IWorkerStation> OnWorkerAssignRequested;
	public static void RequestWorkerAssign(WorkerHired workerHired, IWorkerStation station) => OnWorkerAssignRequested?.Invoke(workerHired, station);

	//-------------------------Research Events-------------------------
	public static event Action OnResearchChanged;
	public static void NotifyResearchChanged() => OnResearchChanged?.Invoke();

	//-------------------------Crafting Events-------------------------
	public static event Action<ItemDataSo> OnCraftItemRequested;
	public static void RequestCraftItem(ItemDataSo itemToCraft) => OnCraftItemRequested?.Invoke(itemToCraft);

	public static event Action<ItemDataSo> OnCraftingRecipeUnlocked;
	public static void RequestCraftingRecipeUnlocked(ItemDataSo unlockedRecipe) => OnCraftingRecipeUnlocked?.Invoke(unlockedRecipe);

	//-------------------------Alchemy Events-------------------------------
	public static event Action<AlchemyStationManager> OnAlchemyStationOpenRequested;
	public static void RequestOpenAlchemyStation(AlchemyStationManager station) => OnAlchemyStationOpenRequested?.Invoke(station);

	public static event Action<ItemDataSo> OnAlchemyRecipeUnlocked;
	public static void RequestAlchemyRecipeUnlocked(ItemDataSo unlockedRecipe) => OnAlchemyRecipeUnlocked?.Invoke(unlockedRecipe);

	//-------------------------Currency Events------------------------------
	public static event Action<int> OnGoldChanged;
	public static void NotifyGoldChanged(int currentGold) => OnGoldChanged?.Invoke(currentGold);
}
