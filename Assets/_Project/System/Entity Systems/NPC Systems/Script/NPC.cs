using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

/// <summary>
/// Represents an NPC in the world. Handles interaction, identity, shop inventory,
/// and routing the active dialogue and speech bubbles across override, global, and daily schedule states.
/// </summary>
public class Npc : MonoBehaviour, IInteractable, ISpeaker, IShopKeeper
{
	[Header("Identity")]
	[SerializeField] private string _dialogueName;
	[SerializeField] private Sprite _dialoguePortrait;

	[Header("Dialogue & Speech")]
	[SerializeField] private NPCDialogueData _dialogueData;
	[SerializeField] private NPCSpeechBubbleData _speechBubbleData;

	[Header("Shop Data")]
	[SerializeField] private ItemDataSo[] _shopList;

	private DialogueGroup _dailyDefaultGroup;
	private DialogueGroup _dailyHobbyGroup;
	private DialogueGroup _dailyHomeGroup;
	private DialogueGroup _dailySleepGroup;
	private DialogueGroup _dailyWorkGroup;

	private NPCController _npcController;
	private NPCScheduleController _scheduleController;
	public string[] CurrentSpeechBubble => GetSpeechBubbleForCurrentState();
	public NPCDialogueData DialogueData => _dialogueData;
	public ItemDataSo[] ShopList => _shopList;

	public string DialogueName => _dialogueName;
	public Sprite DialoguePortrait => _dialoguePortrait;
	public DialogueGroup CurrentDialogueGroup => GetDialogueForCurrentState();

	#region SPEECH_BUBBLES

	private string[] GetSpeechBubbleForCurrentState()
	{
		// 1. Prioritize active override state speech bubbles when lines are configured
		string[] overrideBubbles = _npcController?.ActiveOverrideState?.GetSpeechBubbles();
		if (overrideBubbles != null && overrideBubbles.Length > 0)
			return overrideBubbles;

		if (_speechBubbleData == null)
			return null;

		if (_scheduleController == null || _npcController == null)
			return _speechBubbleData.DefaultSpeechBubbles;

		// 2. Route to speech bubbles matching the NPC's current scheduled state
		State scheduledState = _scheduleController.CurrentScheduledState;
		if (scheduledState == _npcController.WorkState) return _speechBubbleData.WorkSpeechBubbles ?? _speechBubbleData.DefaultSpeechBubbles;
		if (scheduledState == _npcController.HomeState) return _speechBubbleData.HomeSpeechBubbles ?? _speechBubbleData.DefaultSpeechBubbles;
		if (scheduledState == _npcController.HobbyState) return _speechBubbleData.HobbySpeechBubbles ?? _speechBubbleData.DefaultSpeechBubbles;
		if (scheduledState == _npcController.SleepState) return _speechBubbleData.SleepSpeechBubbles ?? _speechBubbleData.DefaultSpeechBubbles;

		return _speechBubbleData.DefaultSpeechBubbles;
	}

	#endregion

	#region UNITY_LIFECYCLE

	private void Awake()
	{
		_npcController = GetComponent<NPCController>();
		_scheduleController = GetComponent<NPCScheduleController>();
	}

	private void OnEnable() => EventBus.OnDayChanged += HandleDayChanged;

	private void Start() => EvaluateDailyDialogue();

	private void OnDisable() => EventBus.OnDayChanged -= HandleDayChanged;

	#endregion

	#region INTERACTION_AND_IDENTITY

	/// <summary>
	/// Overrides this NPC's display name and portrait at runtime (used for spawned guild workers).
	/// </summary>
	public void InitializeIdentity(string workerName, Sprite portrait)
	{
		if (!string.IsNullOrEmpty(workerName))
			_dialogueName = workerName;

		if (portrait != null)
			_dialoguePortrait = portrait;
	}

	/// <summary>
	/// Returns true when the player is currently allowed to interact with this NPC.
	/// </summary>
	public bool CanInteract() => _npcController == null || _npcController.IsInteractable;

	/// <summary>
	/// Starts a dialogue session with this NPC if interaction is currently allowed.
	/// </summary>
	public void Interact(ControllerPlayer controllerPlayer)
	{
		if (!CanInteract())
			return;

		DialogueManager.Instance?.StartDialogue(this);
	}

	#endregion

	#region DIALOGUE

	/// <summary>
	/// Re-rolls the cached daily schedule dialogue groups against current flags and quests.
	/// Called on startup, midnight rollover, and after loading a save.
	/// </summary>
	public void EvaluateDailyDialogue()
	{
		if (_dialogueData == null)
			return;

		_dailyDefaultGroup = SelectGroup(_dialogueData.DefaultDialogueGroups);
		_dailyHomeGroup = SelectGroup(_dialogueData.HomeDialogueGroups);
		_dailyWorkGroup = SelectGroup(_dialogueData.WorkDialogueGroups);
		_dailyHobbyGroup = SelectGroup(_dialogueData.HobbyDialogueGroups);
		_dailySleepGroup = SelectGroup(_dialogueData.SleepDialogueGroups);
	}

	private void HandleDayChanged(object sender, TimeSpan time) => EvaluateDailyDialogue();

	private DialogueGroup SelectGroup(DialogueGroup[] dialogueGroups)
	{
		if (dialogueGroups == null || dialogueGroups.Length == 0)
			return null;

		// 1. Collect all eligible dialogue groups and cache each starting node once
		List<(DialogueGroup Group, DialogueNode StartNode)> validGroups = new List<(DialogueGroup, DialogueNode)>();
		float totalWeight = 0f;

		for (int i = 0; i < dialogueGroups.Length; i++)
		{
			DialogueGroup dialogueGroup = dialogueGroups[i];
			if (dialogueGroup == null)
				continue;

			DialogueNode startNode = dialogueGroup.GetStartingNode();
			if (startNode == null || !startNode.AreRequirementsMet())
				continue;

			// 2. Return immediately for the first eligible group marked as important
			if (startNode.IsImportant)
				return dialogueGroup;

			validGroups.Add((dialogueGroup, startNode));
			totalWeight += Mathf.Max(0f, startNode.SelectionWeight);
		}

		if (validGroups.Count == 0)
			return null;

		// 3. Otherwise roll a weighted random group from the valid candidates
		float randomValue = Random.Range(0f, totalWeight);
		float currentWeight = 0f;
		for (int i = 0; i < validGroups.Count; i++)
		{
			currentWeight += Mathf.Max(0f, validGroups[i].StartNode.SelectionWeight);
			if (randomValue <= currentWeight)
				return validGroups[i].Group;
		}

		// 4. Fallback to the first valid group for floating-point edge cases
		return validGroups[0].Group;
	}

	/// <summary>
	/// Resolves dialogue with fixed priority:
	/// 1. Active override state DialogueGroup (if assigned; falls through if null)
	/// 2. Global priority DialogueGroup
	/// 3. Cached daily scheduled DialogueGroup
	/// </summary>
	private DialogueGroup GetDialogueForCurrentState()
	{
		// 1. Check active override state dialogue first
		DialogueGroup overrideDialogueGroup = _npcController?.ActiveOverrideState?.GetDialogueGroup();
		if (overrideDialogueGroup != null)
			return overrideDialogueGroup;

		if (_dialogueData == null)
			return null;

		// 2. Check global priority dialogue groups
		DialogueGroup globalDialogueGroup = SelectGroup(_dialogueData.GlobalDialogueGroups);
		if (globalDialogueGroup != null)
			return globalDialogueGroup;

		if (_npcController == null || _scheduleController == null)
			return _dailyDefaultGroup;

		// 3. Route to the cached daily dialogue matching the NPC's current scheduled state
		State scheduledState = _scheduleController.CurrentScheduledState;
		if (scheduledState == _npcController.WorkState) return _dailyWorkGroup ?? _dailyDefaultGroup;
		if (scheduledState == _npcController.HomeState) return _dailyHomeGroup ?? _dailyDefaultGroup;
		if (scheduledState == _npcController.HobbyState) return _dailyHobbyGroup ?? _dailyDefaultGroup;
		if (scheduledState == _npcController.SleepState) return _dailySleepGroup ?? _dailyDefaultGroup;

		return _dailyDefaultGroup;
	}

	#endregion
}

/// <summary>
/// Serialized container for an NPC's dialogue groups, categorized by global priority and daily schedule states.
/// </summary>
[Serializable]
public class NPCDialogueData
{
	[Header("Global Priority Dialogue")]
	public DialogueGroup[] GlobalDialogueGroups;

	[Header("Daily Schedule Dialogue")]
	public DialogueGroup[] DefaultDialogueGroups;
	public DialogueGroup[] HomeDialogueGroups;
	public DialogueGroup[] WorkDialogueGroups;
	public DialogueGroup[] HobbyDialogueGroups;
	public DialogueGroup[] SleepDialogueGroups;
}

/// <summary>
/// Serialized container for passive speech bubble text arrays, categorized by daily schedule states.
/// </summary>
[Serializable]
public class NPCSpeechBubbleData
{
	public string[] DefaultSpeechBubbles;
	public string[] HomeSpeechBubbles;
	public string[] WorkSpeechBubbles;
	public string[] HobbySpeechBubbles;
	public string[] SleepSpeechBubbles;
}
