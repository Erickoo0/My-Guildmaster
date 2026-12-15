using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Random = UnityEngine.Random;

/// <summary>
/// Represents an NPC in the world. Handles routing the correct
/// dialogue and speech bubble based on the current state and daily schedule.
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
	private DialogueGroup _dailyDefaultGroup;
	private DialogueGroup _dailyHobbyGroup;
	private DialogueGroup _dailyHomeGroup;
	private DialogueGroup _dailySleepGroup;
	private DialogueGroup _dailyWorkGroup;

	private NPCController _npcController;
	private NPCScheduleController _scheduleController;
	public string[] CurrentSpeechBubble => GetSpeechBubbleForCurrentState();
	public ItemDataSo[] ShopList => shopList;

	public string DialogueName => dialogueName;
	public Sprite DialoguePortrait => dialoguePortrait;
	public DialogueGroup CurrentDialogueGroup => GetDialogueForCurrentState();

	#region SPEECH_BUBBLES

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
			dialogueName = workerName;

		if (portrait != null)
			dialoguePortrait = portrait;
	}

	/// <summary>
	/// Returns true when the player is currently allowed to interact with this NPC.
	/// </summary>
	public bool CanInteract()
	{
		if (_npcController != null)
			return _npcController.IsInteractable;

		return true;
	}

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

	private void HandleDayChanged(object sender, TimeSpan time) => EvaluateDailyDialogue();

	private void EvaluateDailyDialogue()
	{
		if (npcDialogueData == null)
			return;

		_dailyDefaultGroup = SelectGroup(npcDialogueData.DefaultDialogueNode);
		_dailyHomeGroup = SelectGroup(npcDialogueData.HomeDialogueNode);
		_dailySleepGroup = SelectGroup(npcDialogueData.SleepDialogueNode);
		_dailyHobbyGroup = SelectGroup(npcDialogueData.HobbyDialogueNode);
		_dailyWorkGroup = SelectGroup(npcDialogueData.WorkDialogueNode);
	}

	private DialogueGroup SelectGroup(DialogueGroup[] nodeGroup)
	{
		if (nodeGroup == null || nodeGroup.Length == 0) return null;

		// 1. Collect all dialogue groups whose starting node RequirementsList are met
		List<DialogueGroup> validGroups = new List<DialogueGroup>();
		foreach (DialogueGroup dialogueGroup in nodeGroup)
		{
			if (dialogueGroup == null) continue;

			DialogueNode startNode = dialogueGroup.GetStartingNode();
			if (startNode != null && startNode.RequirementsList.All(r => r.IsMet()))
				validGroups.Add(dialogueGroup);
		}

		if (validGroups.Count == 0) return null;

		// 2. Prioritize any dialogue group marked as important
		DialogueGroup importantGroup = validGroups.FirstOrDefault(n => n.GetStartingNode().IsImportant);
		if (importantGroup != null) return importantGroup;

		// 3. Otherwise roll a random valid group using weighted probabilities
		float totalWeight = validGroups.Sum(n => n.GetStartingNode().SelectionWeight);
		float randomValue = Random.Range(0, totalWeight);
		float currentWeight = 0f;
		foreach (DialogueGroup dialogueGroup in validGroups)
		{
			currentWeight += dialogueGroup.GetStartingNode().SelectionWeight;
			if (randomValue <= currentWeight) return dialogueGroup;
		}

		// 4. Fallback to the first valid group in case of floating-point edge cases
		return validGroups[0];
	}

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
