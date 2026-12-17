using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
/// <summary>
/// Manages active and completed quests, evaluates count-based and state-based objectives, and persists quest state.
/// </summary>
public class QuestManager : MonoBehaviour, ISaveable
{
	[Header("Databases")]
	[SerializeField] private QuestDatabase questDatabase;

	private readonly Dictionary<string, QuestActive> _activeQuestDictionary = new Dictionary<string, QuestActive>();
	private readonly HashSet<string> _completedQuestHashSet = new HashSet<string>();
	private bool _isLoadingSaveData; // Prevents firing toasts during save loading

	private ItemStoragePlayer _subscribedInventory;

	public static QuestManager Instance { get; private set; }
	public IReadOnlyDictionary<string, QuestActive> ActiveQuestDictionary => _activeQuestDictionary;
	public IReadOnlyCollection<string> CompletedQuestHashSet => _completedQuestHashSet;
	public int LoadPriority => 30;

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void ResetStatics()
	{
		Instance = null;
	}

	#region UNITY_LIFECYCLE

	private void Awake()
	{
		if (Instance != null && Instance != this)
		{
			Debug.LogWarning("[QuestManager] Multiple QuestManagers detected. Destroying duplicate.");
			Destroy(gameObject);
			return;
		}

		Instance = this;

		if (questDatabase != null)
			questDatabase.SetupDictionary();
	}

	private void OnEnable()
	{
		EventBus.OnUpdateQuestObjectiveRequested += HandleObjectiveUpdate;
		EventBus.OnEntityDeathRequested += HandleEntityDeath;
		EventBus.OnGameFlagChanged += HandleGameFlagChanged;
		EventBus.OnGameStatChanged += HandleGameStatChanged;
		EventBus.OnQuestProgressCompleted += HandleQuestProgressCompleted;
	}

	private void Start()
	{
		// Subscribe to player inventory updates so RequirementItem objectives react live to pickups, drops, crafting, and loading
		if (ItemStoragePlayer.Instance != null)
		{
			_subscribedInventory = ItemStoragePlayer.Instance;
			_subscribedInventory.OnSlotUpdated += HandleInventorySlotUpdated;
		}
	}

	private void OnDisable()
	{
		EventBus.OnUpdateQuestObjectiveRequested -= HandleObjectiveUpdate;
		EventBus.OnEntityDeathRequested -= HandleEntityDeath;
		EventBus.OnGameFlagChanged -= HandleGameFlagChanged;
		EventBus.OnGameStatChanged -= HandleGameStatChanged;
		EventBus.OnQuestProgressCompleted -= HandleQuestProgressCompleted;

	}

	private void OnDestroy()
	{
		if (_subscribedInventory != null)
		{
			_subscribedInventory.OnSlotUpdated -= HandleInventorySlotUpdated;
			_subscribedInventory = null;
		}

		if (Instance == this)
			Instance = null;
	}

	#endregion

	#region SAVE_LOAD

	/// <summary>
	/// Serializes active quest progress and completed quest IDs into <paramref name="saveData"/>.
	/// </summary>
	public void PopulateSaveData(SaveData saveData)
	{
		if (saveData == null)
			return;

		// 1. Serialize all active quests with cloned progress arrays
		saveData.SavedQuestsList.Clear();

		foreach (QuestActive questActive in _activeQuestDictionary.Values)
		{
			if (questActive == null || questActive.QuestData == null)
				continue;

			SavedQuest savedQuest = new SavedQuest
			{
				QuestID = questActive.QuestData.QuestID,
				ObjectiveProgress = questActive.CloneObjectiveProgress(),
				IsCompleted = questActive.IsCompleted
			};

			saveData.SavedQuestsList.Add(savedQuest);
		}

		// 2. Serialize all completed quest IDs
		saveData.CompletedQuestsList = _completedQuestHashSet.ToList();
	}

	/// <summary>
	/// Restores active and completed quest state from <paramref name="saveData"/>.
	/// </summary>
	public void LoadFromSaveData(SaveData saveData)
	{
		if (saveData == null)
			return;

		_isLoadingSaveData = true;

		try
		{
			// 1. Clear current runtime quest state
			_activeQuestDictionary.Clear();
			_completedQuestHashSet.Clear();

			// 2. Restore completed quest IDs
			if (saveData.CompletedQuestsList != null)
			{
				foreach (string completedQuestID in saveData.CompletedQuestsList)
				{
					if (!string.IsNullOrEmpty(completedQuestID))
						_completedQuestHashSet.Add(completedQuestID);
				}
			}

			// 3. Restore active quests from the database
			if (saveData.SavedQuestsList != null && questDatabase != null)
			{
				foreach (SavedQuest savedQuest in saveData.SavedQuestsList)
				{
					QuestSo questData = questDatabase.GetQuestByID(savedQuest.QuestID);
					if (questData != null)
					{
						QuestActive questActive = new QuestActive(questData, savedQuest.ObjectiveProgress, savedQuest.IsCompleted);
						_activeQuestDictionary.TryAdd(questData.QuestID, questActive);
					} else
					{
						Debug.LogWarning($"[QuestManager] Could not find quest with ID '{savedQuest.QuestID}' in database.");
					}
				}
			}

			// 4. Re-evaluate state-based objectives against restored flags, stats, inventory, and completed quests
			ReevaluateAllStateObjectives();

			// 5. Notify UI once after all saved quests have been restored
			EventBus.RequestUpdateQuest();
		} finally
		{
			_isLoadingSaveData = false;
		}
	}

	#endregion

	#region QUEST_OPERATIONS

	/// <summary>
	/// Accepts the specified quest asset if it is not already active or completed.
	/// </summary>
	public void AcceptQuest(QuestSo quest)
	{
		if (quest == null)
			return;

		AcceptQuest(quest.QuestID);
	}

	/// <summary>
	/// Accepts the quest with the given ID if it exists in the database and is not already active or completed.
	/// </summary>
	public void AcceptQuest(string questID)
	{
		if (string.IsNullOrEmpty(questID) || questDatabase == null)
			return;

		// 1. Ignore quests that are already active or finished
		if (_activeQuestDictionary.ContainsKey(questID) || _completedQuestHashSet.Contains(questID))
			return;

		// 2. Look up the quest blueprint in the database
		QuestSo questDataSo = questDatabase.GetQuestByID(questID);
		if (questDataSo == null)
		{
			Debug.LogError($"[QuestManager] Quest ID '{questID}' not found in QuestDatabase!");
			return;
		}

		// 3. Register the new active quest and evaluate initial inventory + state objectives
		QuestActive newQuest = new QuestActive(questDataSo);
		_activeQuestDictionary.Add(questID, newQuest);

		// 4. Show announcement
		EventBus.RequestAnnouncement(AnnouncementRequest.Toast("New Quest", questDataSo.QuestName));

		// 5. Re-evaluate any other active quests that may depend on this quest's state, then refresh UI
		CreditExistingInventoryToQuest(newQuest);
		newQuest.CheckQuestCompletion();
		ReevaluateAllStateObjectives();
		EventBus.RequestUpdateQuest();
	}

	/// <summary>
	/// Turns in the specified quest asset if it is active and all of its objectives are complete.
	/// </summary>
	public void CompleteQuest(QuestSo quest)
	{
		if (quest == null)
			return;

		CompleteQuest(quest.QuestID);
	}

	/// <summary>
	/// Turns in the quest with the given ID if it is active and all of its objectives are complete.
	/// </summary>
	public void CompleteQuest(string questID)
	{
		if (string.IsNullOrEmpty(questID))
			return;

		if (!_activeQuestDictionary.TryGetValue(questID, out QuestActive quest))
			return;

		// 1. Re-verify state objectives before finalizing turn-in
		quest.CheckQuestCompletion();
		if (!quest.IsCompleted)
		{
			Debug.LogWarning($"[QuestManager] Attempted to complete quest '{questID}', but its objectives are not completed.");
			return;
		}

		// 2. Move quest from active to completed, re-evaluate dependent quests, and refresh UI
		_activeQuestDictionary.Remove(questID);
		_completedQuestHashSet.Add(questID);
		ReevaluateAllStateObjectives();
		EventBus.RequestUpdateQuest();

		// 3. Display completion toast when no Reward UI modal will open
		QuestSo questData = quest.QuestData;
		bool hasRewards = questData?.QuestRewards != null && questData.QuestRewards.HasRewards;
		bool showModal = hasRewards && questData.QuestRewards.ShowRewardMenu;

		if (!showModal && questData != null)
			EventBus.RequestAnnouncement(AnnouncementRequest.Toast("Quest Completed", questData.QuestName));

		// 4. Grant configured quest rewards via RewardService
		if (hasRewards)
		{
			string fallbackTitle = $"Quest Completed: {questData.QuestName}";

			if (showModal && DialogueManager.Instance != null && DialogueManager.Instance.IsDialogueActive)
				DialogueManager.Instance.QueuePostDialogueAction(() => RewardService.Grant(questData.QuestRewards, fallbackTitle));
			else
				RewardService.Grant(questData.QuestRewards, fallbackTitle);
		}
	}

	/// <summary>
	/// Attempts to retrieve an active quest instance by its unique ID.
	/// </summary>
	public bool TryGetActiveQuest(string questID, out QuestActive questActive)
	{
		if (string.IsNullOrEmpty(questID))
		{
			questActive = null;
			return false;
		}

		return _activeQuestDictionary.TryGetValue(questID, out questActive);
	}

	/// <summary>
	/// Returns true if the quest with the given ID has been turned in.
	/// </summary>
	public bool CheckQuestCompletion(string questID)
	{
		return !string.IsNullOrEmpty(questID) && _completedQuestHashSet.Contains(questID);
	}

	#endregion

	#region OBJECTIVE_TRACKING

	private void HandleQuestProgressCompleted(string questID)
	{
		if (_isLoadingSaveData || string.IsNullOrEmpty(questID))
			return;

		if (_activeQuestDictionary.TryGetValue(questID, out QuestActive activeQuest) && activeQuest.QuestData != null)
			EventBus.RequestAnnouncement(AnnouncementRequest.Toast("Quest Ready to Turn In", activeQuest.QuestData.QuestName));
	}

	private void HandleEntityDeath(GameObject entityRoot)
	{
		if (entityRoot == null)
			return;

		if (entityRoot.TryGetComponent(out ControllerBase entityController))
		{
			string targetID = entityController.GetTargetID();
			if (!string.IsNullOrEmpty(targetID))
				HandleObjectiveUpdate(targetID, 1);
		}
	}

	private void HandleObjectiveUpdate(string targetID, int amount)
	{
		if (string.IsNullOrEmpty(targetID) || amount == 0 || _activeQuestDictionary.Count == 0)
			return;

		bool hasQuestUpdated = false;

		foreach (QuestActive questActive in _activeQuestDictionary.Values)
		{
			if (questActive == null || questActive.IsCompleted)
				continue;

			if (ApplyCountProgressToQuest(questActive, targetID, amount))
				hasQuestUpdated = true;
		}

		if (hasQuestUpdated)
			EventBus.RequestUpdateQuest();
	}

	private void HandleGameFlagChanged(GameFlagSo changedFlag, bool _)
	{
		if (changedFlag == null || _activeQuestDictionary.Count == 0)
			return;

		// 1. Re-evaluate state objectives and check whether any active quest tracks this flag
		bool hasQuestChanged = ReevaluateAllStateObjectives();
		bool hasMatchingFlagQuest = HasActiveQuestMatchingRequirement<RequirementGameFlag>(
			req => req.requiredGameFlag == changedFlag);

		// 2. Refresh UI only when relevant quest state or progress changed
		if (hasQuestChanged || hasMatchingFlagQuest)
			EventBus.RequestUpdateQuest();
	}

	private void HandleGameStatChanged(GameStatSo changedStat, int _)
	{
		if (changedStat == null || _activeQuestDictionary.Count == 0)
			return;

		// 1. Re-evaluate state objectives and check whether any active quest displays this stat
		bool hasQuestChanged = ReevaluateAllStateObjectives();
		bool hasMatchingStatQuest = HasActiveQuestMatchingRequirement<RequirementGameStat>(
			req => req.requiredGameStat == changedStat);

		// 2. Refresh UI only when relevant quest state or progress changed
		if (hasQuestChanged || hasMatchingStatQuest)
			EventBus.RequestUpdateQuest();
	}

	private void HandleInventorySlotUpdated(int _)
	{
		if (_activeQuestDictionary.Count == 0)
			return;

		// 1. Re-evaluate state objectives and check whether any active quest tracks live item counts
		bool hasQuestChanged = ReevaluateAllStateObjectives();
		bool hasMatchingItemQuest = HasActiveQuestMatchingRequirement<RequirementItem>(_ => true);

		// 2. Refresh UI only when relevant quest state or item counts changed
		if (hasQuestChanged || hasMatchingItemQuest)
			EventBus.RequestUpdateQuest();
	}

	private bool ReevaluateAllStateObjectives()
	{
		bool hasAnyChanged = false;

		foreach (QuestActive questActive in _activeQuestDictionary.Values)
		{
			if (questActive != null && questActive.CheckQuestCompletion())
				hasAnyChanged = true;
		}

		return hasAnyChanged;
	}

	private bool ApplyCountProgressToQuest(QuestActive questActive, string targetID, int amount)
	{
		if (questActive?.QuestData?.QuestObjectives == null || string.IsNullOrEmpty(targetID))
			return false;

		bool hasUpdated = false;
		List<QuestObjectiveBase> objectives = questActive.QuestData.QuestObjectives;

		for (int i = 0; i < objectives.Count; i++)
		{
			QuestObjectiveBase objective = objectives[i];
			if (objective != null && objective.IsCountBased && objective.TargetID == targetID)
			{
				if (questActive.AddObjectiveProgress(i, amount))
					hasUpdated = true;
			}
		}

		return hasUpdated;
	}

	private void CreditExistingInventoryToQuest(QuestActive newQuest)
	{
		if (newQuest == null || ItemStoragePlayer.Instance == null)
			return;

		// Scan inventory for count-based item objectives ONLY on the newly accepted quest
		int capacity = ItemStoragePlayer.Instance.StorageCapacity;
		for (int i = 0; i < capacity; i++)
		{
			ItemInstance slotItem = ItemStoragePlayer.Instance.GetItem(i);
			if (slotItem?.DataSo == null || slotItem.stackSize <= 0)
				continue;

			ApplyCountProgressToQuest(newQuest, slotItem.DataSo.ItemID, slotItem.stackSize);
		}
	}

	private bool HasActiveQuestMatchingRequirement<TRequirement>(Func<TRequirement, bool> predicate)
		where TRequirement : Requirement
	{
		foreach (QuestActive questActive in _activeQuestDictionary.Values)
		{
			List<QuestObjectiveBase> objectives = questActive?.QuestData?.QuestObjectives;
			if (objectives == null)
				continue;

			for (int i = 0; i < objectives.Count; i++)
			{
				if (objectives[i] is QuestObjectiveState stateObj &&
					stateObj.requirement is TRequirement typedRequirement &&
					predicate(typedRequirement))
				{
					return true;
				}
			}
		}

		return false;
	}

	#endregion
}
