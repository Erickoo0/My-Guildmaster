using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Random = UnityEngine.Random;

/// <summary>
/// Represents an NPC in the world. Handles routing the correct
/// dialogue and speech bubble based on the current state and daily schedule
/// </summary>
public class Npc : MonoBehaviour, IInteractable, ISpeaker, IShopKeeper
{

	[Header("Dialogue Data")]
	[SerializeField] private string dialogueName;
	[SerializeField] private Sprite dialoguePortrait;
	[SerializeField] private NPCDialogueData npcDialogueData;
	[SerializeField] private NPCSpeechBubbleData speechBubbleData;

	[Header("Shop Data")]
	[SerializeField] private ItemDataSo[] shopList;

	[Header("Cached Daily Dialogue")]
	private DialogueGroup _dailyDefaultGroup;
	private DialogueGroup _dailyHobbyGroup;
	private DialogueGroup _dailyHomeGroup;
	private DialogueGroup _dailySleepGroup;
	private DialogueGroup _dailyWorkGroup;
	[Header("References")]
	private NPCController _npcController;
	private NPCScheduleController _scheduleController;
	public string[] CurrentSpeechBubble => GetSpeechBubbleForCurrentState();

	private void Awake()
	{
		_npcController = GetComponent<NPCController>();
		_scheduleController = GetComponent<NPCScheduleController>();
	}

	private void Start()
	{
		// Evaluate daily dialogue immediately on spawn
		EvaluateDailyDialogue(this, TimeSpan.Zero);
	}

	private void OnEnable()
	{
		EventBus.OnDayChanged += EvaluateDailyDialogue;
	}

	private void OnDisable()
	{
		EventBus.OnDayChanged -= EvaluateDailyDialogue;
	}

	public ItemDataSo[] ShopList => shopList;
	public string DialogueName => dialogueName;
	public Sprite DialoguePortrait => dialoguePortrait;
	public DialogueGroup CurrentDialogueGroup => GetDialogueForCurrentState();

	#region SPEECH_BUBBLES

	/// <summary>
	/// Retrieves passive speech bubble strings appropriate for the NPC's active override state or current schedule state.
	/// </summary>
	private string[] GetSpeechBubbleForCurrentState()
	{
		// 1. Prioritize override state speech bubbles when an override is active and has lines configured
		if (_npcController != null && _npcController.IsOverrideState && _npcController.OverrideState is IStateOverrider stateOverrider)
		{
			string[] overrideBubbles = stateOverrider.GetSpeechBubbles();
			if (overrideBubbles != null && overrideBubbles.Length > 0)
				return overrideBubbles;
		}

		if (speechBubbleData == null) return null;
		if (_scheduleController == null || _npcController == null) return speechBubbleData.DefaultSpeechBubbles;

		// 2. Route to speech bubbles matching the NPC's current scheduled state
		State scheduledState = _scheduleController.CurrentScheduledState;
		if (scheduledState == _npcController.WorkState) return speechBubbleData.WorkSpeechBubbles ?? speechBubbleData.DefaultSpeechBubbles;
		if (scheduledState == _npcController.HomeState) return speechBubbleData.HomeSpeechBubbles ?? speechBubbleData.DefaultSpeechBubbles;
		if (scheduledState == _npcController.HobbyState) return speechBubbleData.HobbySpeechBubbles ?? speechBubbleData.DefaultSpeechBubbles;
		if (scheduledState == _npcController.SleepState) return speechBubbleData.SleepSpeechBubbles ?? speechBubbleData.DefaultSpeechBubbles;

		return speechBubbleData.DefaultSpeechBubbles;
	}

	#endregion

	#region INTERACTION_AND_IDENTITY

	/// <summary>
	/// Overrides this NPC's display name and portrait at runtime (used for spawned guild workers).
	/// </summary>
	public void InitializeIdentity(string workerName, Sprite portrait)
	{
		if (!string.IsNullOrEmpty(workerName))
			dialogueName = workerName;

		if (portrait != null)
			dialoguePortrait = portrait;
	}

	public bool CanInteract()
	{
		if (_npcController != null)
			return _npcController.IsInteractable;

		return true;
	}

	public void Interact(ControllerPlayer controllerPlayer)
	{
		if (!CanInteract())
			return;

		DialogueManager.Instance.StartDialogue(this, controllerPlayer);
	}

	#endregion

	#region DIALOGUE

	/// <summary>
	/// Selects and caches today's dialogue group for each schedule state when the day changes.
	/// </summary>
	private void EvaluateDailyDialogue(object sender, TimeSpan time)
	{
		if (npcDialogueData == null)
			return;

		_dailyDefaultGroup = SelectGroup(npcDialogueData.DefaultDialogueNode);
		_dailyHomeGroup = SelectGroup(npcDialogueData.HomeDialogueNode);
		_dailySleepGroup = SelectGroup(npcDialogueData.SleepDialogueNode);
		_dailyHobbyGroup = SelectGroup(npcDialogueData.HobbyDialogueNode);
		_dailyWorkGroup = SelectGroup(npcDialogueData.WorkDialogueNode);
	}

	/// <summary>
	/// Checks requirements and selects a single valid DialogueGroup from an array of options.
	/// Prioritizes 'important' nodes, then selects among remaining valid options using weighted probabilities.
	/// </summary>
	private DialogueGroup SelectGroup(DialogueGroup[] nodeGroup)
	{
		if (nodeGroup == null || nodeGroup.Length == 0) return null;

		// 1. Collect all dialogue groups whose starting node requirements are met
		List<DialogueGroup> validGroups = new List<DialogueGroup>();
		foreach (DialogueGroup dialogueGroup in nodeGroup)
		{
			if (dialogueGroup == null) continue;

			DialogueNode startNode = dialogueGroup.GetStartingNode();
			if (startNode != null && startNode.requirements.All(r => r.IsMet()))
				validGroups.Add(dialogueGroup);
		}

		if (validGroups.Count == 0) return null;

		// 2. Prioritize any dialogue group marked as important
		DialogueGroup importantGroup = validGroups.FirstOrDefault(n => n.GetStartingNode().isImportant);
		if (importantGroup != null) return importantGroup;

		// 3. Otherwise roll a random valid group using weighted probabilities
		float totalWeight = validGroups.Sum(n => n.GetStartingNode().selectionWeight);
		float randomValue = Random.Range(0, totalWeight);
		float currentWeight = 0f;
		foreach (DialogueGroup dialogueGroup in validGroups)
		{
			currentWeight += dialogueGroup.GetStartingNode().selectionWeight;
			if (randomValue <= currentWeight) return dialogueGroup;
		}

		// 4. Fallback to the first valid group in case of floating-point edge cases
		return validGroups[0];
	}

	/// <summary>
	/// Determines the appropriate dialogue group to load right now based on global priority, override state, or schedule.
	/// </summary>
	private DialogueGroup GetDialogueForCurrentState()
	{
		if (npcDialogueData == null) return null;

		// 1. Check for global priority dialogue groups (e.g., quest turn-in)
		DialogueGroup globalPriorityGroup = SelectGroup(npcDialogueData.GlobalDialogueNodes);
		if (globalPriorityGroup != null) return globalPriorityGroup;

		if (_npcController == null) return _dailyDefaultGroup;

		// 2. If in an active override state, use its override dialogue group
		if (_npcController.IsOverrideState && _npcController.OverrideState is IStateOverrider stateOverrider)
			return stateOverrider.GetDialogueGroup();

		// 3. Route to the cached daily dialogue matching the NPC's current scheduled state
		if (_scheduleController == null) return _dailyDefaultGroup;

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
/// A serialized container for an NPC's dialogue trees, categorized by different daily states or global overrides.
/// </summary>
[Serializable]
public class NPCDialogueData
{
	[Header("Global Override Dialogue")]
	public DialogueGroup[] GlobalDialogueNodes;

	[Header("Daily Schedule Dialogue")]
	public DialogueGroup[] DefaultDialogueNode;
	public DialogueGroup[] HomeDialogueNode;
	public DialogueGroup[] SleepDialogueNode;
	public DialogueGroup[] HobbyDialogueNode;
	public DialogueGroup[] WorkDialogueNode;
}

/// <summary>
/// A serialized container for arrays of passive speech bubble text, categorized by the NPC's daily schedule states.
/// </summary>
[Serializable]
public class NPCSpeechBubbleData
{
	public string[] DefaultSpeechBubbles;
	public string[] HomeSpeechBubbles;
	public string[] SleepSpeechBubbles;
	public string[] HobbySpeechBubbles;
	public string[] WorkSpeechBubbles;
}
