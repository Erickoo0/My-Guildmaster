using UnityEngine;
/// <summary>
/// Manages the global research system.
/// Tracks the ResearchTree, ResearchLedger, active research timer, and unlocked rewards.
/// </summary>
public class ResearchManager : MonoBehaviour, ISaveable
{
	[Header("References")]
	[SerializeField] private ResearchTree _researchTree;

	private ResearchLedger _researchLedger;

	public static ResearchManager Instance { get; private set; }
	public ResearchTree ResearchTree => _researchTree;
	public ResearchLedger ResearchLedger => _researchLedger;
	public ResearchNode ActiveResearchNode { get; private set; }
	public int LoadPriority => 25;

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
			Destroy(gameObject);
			return;
		}

		Instance = this;
		SetupLedger();
	}

	private void Start()
	{
		SyncActiveResearchNode();
		ReapplyUnlockedResearchRewards();
		EventBus.NotifyResearchChanged();
	}

	private void Update()
	{
		if (PauseManager.IsGamePaused)
			return;

		// 1. Check if we are actively researching a node
		if (_researchLedger == null || !_researchLedger.IsResearching || ActiveResearchNode == null)
			return;

		// 2. Tick research progress scaled by all workers assigned to Research
		float researchWorkMultiplier = WorkerManager.Instance != null
			? WorkerManager.Instance.CalculateGlobalWorkMultiplier(WorkerAssignmentType.Research)
			: 1f;
		_researchLedger.AddResearchProgress(Time.deltaTime*researchWorkMultiplier);

		// 3. Complete research once required time is reached
		if (_researchLedger.CurrentResearchProgress >= ActiveResearchNode.ResearchTime)
			CompleteResearch(ActiveResearchNode);
	}

	private void OnDestroy()
	{
		if (Instance == this)
			Instance = null;
	}

	#endregion

	#region PUBLIC_API

	/// <summary>
	/// Checks if a ResearchNode meets all prerequisites and can be started.
	/// </summary>
	public bool CanUnlockResearchNode(string researchNodeID)
	{
		if (_researchTree == null || _researchLedger == null || string.IsNullOrWhiteSpace(researchNodeID))
			return false;

		return _researchTree.CanUnlockResearchNode(researchNodeID, _researchLedger);
	}

	/// <summary>
	/// Attempts to begin researching the specified ResearchNode.
	/// </summary>
	public bool TryStartResearch(string researchNodeID)
	{
		// 1. Verify prerequisites and unlock eligibility
		if (!CanUnlockResearchNode(researchNodeID))
			return false;

		// 2. Prevent starting a second research while one is already active
		if (_researchLedger.IsResearching)
		{
			Debug.Log("ResearchManager: Already researching another node.");
			return false;
		}

		// 3. Set the active research node in both manager and ledger
		ActiveResearchNode = _researchTree.GetResearchNodeByID(researchNodeID);
		if (ActiveResearchNode == null)
			return false;

		_researchLedger.SetActiveResearch(researchNodeID);

		// 4. Notify observers that research state changed
		EventBus.NotifyResearchChanged();

		return true;
	}

	/// <summary>
	/// Reapplies all persistent rewards from unlocked research nodes (e.g., after loading a save).
	/// </summary>
	public void ReapplyUnlockedResearchRewards()
	{
		if (_researchTree == null || _researchLedger == null || _researchLedger.UnlockedResearchNodeIDs == null)
			return;

		foreach (string researchNodeID in _researchLedger.UnlockedResearchNodeIDs)
		{
			ResearchNode researchNode = _researchTree.GetResearchNodeByID(researchNodeID);
			if (researchNode?.RewardBundle == null || !researchNode.RewardBundle.HasRewards)
				continue;

			RewardService.ApplySilentOnLoad(researchNode.RewardBundle.RewardsList);
		}
	}

	#endregion

	#region SAVE_LOAD

	/// <summary>
	/// Stores the current <see cref="ResearchLedger"/> snapshot into <paramref name="saveData"/>.
	/// </summary>
	public void PopulateSaveData(SaveData saveData)
	{
		if (saveData == null)
			return;

		saveData.SavedResearchLedger = _researchLedger;
	}

	/// <summary>
	/// Restores the saved <see cref="ResearchLedger"/>, syncs active research, reapplies persistent rewards, and notifies listeners.
	/// </summary>
	public void LoadFromSaveData(SaveData saveData)
	{
		if (saveData == null || saveData.SavedResearchLedger == null || string.IsNullOrEmpty(saveData.SavedResearchLedger.ResearchTreeID))
			return;

		// 1. Restore saved ledger
		_researchLedger = saveData.SavedResearchLedger;

		// 2. Sync active research timer node, reapply persistent rewards, and refresh UI
		SyncActiveResearchNode();
		ReapplyUnlockedResearchRewards();
		EventBus.NotifyResearchChanged();
	}

	#endregion

	#region HELPERS

	private void SetupLedger()
	{
		if (_researchTree == null)
		{
			Debug.LogWarning("ResearchManager: No ResearchTree assigned.");
			return;
		}

		_researchLedger = new ResearchLedger(_researchTree.ID);
	}

	private void SyncActiveResearchNode()
	{
		if (_researchTree == null || _researchLedger == null || !_researchLedger.IsResearching)
		{
			ActiveResearchNode = null;
			return;
		}

		ActiveResearchNode = _researchTree.GetResearchNodeByID(_researchLedger.ActiveResearchNodeID);
		if (ActiveResearchNode == null)
			_researchLedger.ClearActiveResearch();
	}

	private void CompleteResearch(ResearchNode researchNode)
	{
		if (researchNode == null || _researchLedger == null)
			return;

		// 1. Record node as unlocked and clear active research state
		_researchLedger.UnlockResearchNode(researchNode.ID);
		_researchLedger.ClearActiveResearch();
		ActiveResearchNode = null;

		// 2. Display toast if show modal is false
		bool showModal = researchNode.RewardBundle != null && researchNode.RewardBundle.HasRewards && researchNode.RewardBundle.ShowRewardMenu;
		if (!showModal)
			EventBus.RequestAnnouncement(AnnouncementRequest.Toast(title: "Research Complete", message: researchNode.DisplayName, icon: researchNode.Icon));

		// 3. Grant rewards via RewardService and notify UI
		if (researchNode.RewardBundle != null && researchNode.RewardBundle.HasRewards)
			RewardService.Grant(researchNode.RewardBundle, fallbackTitle: $"Research Complete: {researchNode.DisplayName}");

		EventBus.NotifyResearchChanged();
	}

	#endregion
}
