using System.Collections.Generic;
using UnityEngine;
/// <summary>
/// Configuration for a conditional NPC override state.
/// Stores static override data (requirements, destination POIs, dialogue, priority, arrival flag).
/// </summary>
[CreateAssetMenu(fileName = "Override_New", menuName = "NPC/Npc Override State", order = 0)]
public class NpcOverrideStateSo : ScriptableObject
{
	[Header("Identity & Priority")]
	[SerializeField] private string _overrideStateName;
	[Tooltip("Lower priority numbers preempt higher numbers (e.g., 0 preempts 20), matching ISaveable.LoadPriority.")]
	[SerializeField] private int _priority = 20;

	[Header("Requirements")]
	[SerializeReference, SubclassSelector]
	private List<Requirement> _requirementsList = new List<Requirement>();

	[Header("Target POI")]
	[HierarchySelector(typeof(PointOfInterest))]
	[SerializeField] private List<string> _targetPOIList = new List<string>();
	[SerializeField] private bool _walkInSequence = false;
	[SerializeField] private bool _disableInteractionWhileMoving = false;

	[Header("Override Dialogue & Speech")]
	[SerializeField] private DialogueGroup _dialogueGroup;
	[SerializeField] private string[] _speechBubbleDialogue;

	[Header("Arrival Event Logic")]
	[SerializeField] private bool _setFlagOnArrival = false;
	[SerializeField] private GameFlagSo _arrivalFlag;

	public string OverrideStateName => !string.IsNullOrWhiteSpace(_overrideStateName) ? _overrideStateName : name;
	public int Priority => _priority;
	public IReadOnlyList<Requirement> RequirementsList => _requirementsList;
	public List<string> TargetPOIList => _targetPOIList;
	public bool WalkInSequence => _walkInSequence;
	public bool DisableInteractionWhileMoving => _disableInteractionWhileMoving;
	public DialogueGroup DialogueGroup => _dialogueGroup;
	public string[] SpeechBubbleDialogue => _speechBubbleDialogue;
	public bool SetFlagOnArrival => _setFlagOnArrival;
	public GameFlagSo ArrivalFlag => _arrivalFlag;

	/// <summary>
	/// Returns true when at least one requirement is configured and every non-null requirement is met.
	/// </summary>
	public bool AreRequirementsMet()
	{
		// 1. Keep unconfigured override states dormant so they never hijack an NPC unconditionally
		if (_requirementsList == null || _requirementsList.Count <= 0)
			return false;

		// 2. Verify every non-null requirement passes
		bool hasValidRequirement = false;
		for (int i = 0; i < _requirementsList.Count; i++)
		{
			Requirement requirement = _requirementsList[i];
			if (requirement == null)
				continue;

			hasValidRequirement = true;
			if (!requirement.IsMet())
				return false;
		}

		return hasValidRequirement;
	}
}
