using System.Collections.Generic;
using UnityEngine;
/// <summary>
/// Static ScriptableObject blueprint defining a skill's upgrade tree, node rules, and refund validation.
/// </summary>
[CreateAssetMenu(fileName = "Skill_Tree_", menuName = "Skills/Skill Tree")]
public class SkillTree : ScriptableObject
{
	[Header("Spell Binding")]
	[Tooltip("The base skill this skill tree modifies.")]
	[SerializeField] private SkillData _skillData;

	[Header("Skill Nodes")]
	[SerializeField] private List<SkillNode> _skillNodes = new List<SkillNode>();

	public SkillData SkillData => _skillData;
	public IReadOnlyList<SkillNode> SkillNodes => _skillNodes;

	#region LIFECYCLE

#if UNITY_EDITOR
	private void OnValidate() => ValidateNodeIDs();
#endif

	#endregion

	#region VALIDATION

#if UNITY_EDITOR
	/// <summary>
	/// Editor safety check for missing or duplicate SkillNode IDs.
	/// </summary>
	private void ValidateNodeIDs()
	{
		if (_skillNodes == null) return;

		HashSet<string> seenIDs = new HashSet<string>();

		foreach (SkillNode node in _skillNodes)
		{
			if (node == null) continue;

			if (string.IsNullOrWhiteSpace(node.ID))
			{
				Debug.LogWarning($"[SkillTree] '{name}' contains a skill node with an empty ID.", this);
				continue;
			}

			if (!seenIDs.Add(node.ID))
				Debug.LogWarning($"[SkillTree] '{name}' contains a duplicate skill node ID: '{node.ID}'.", this);
		}
	}
#endif

	#endregion

	#region NODE_QUERIES

	/// <summary>
	/// Searches the SkillTree for a SkillNode matching the given ID.
	/// </summary>
	public SkillNode GetSkillNodeByID(string skillNodeID)
	{
		if (string.IsNullOrWhiteSpace(skillNodeID) || _skillNodes == null)
			return null;

		foreach (SkillNode skillNode in _skillNodes)
		{
			if (skillNode != null && skillNode.ID == skillNodeID)
				return skillNode;
		}

		return null;
	}

	public bool ContainsNode(string skillNodeID) => GetSkillNodeByID(skillNodeID) != null;

	/// <summary>
	/// Returns true if all prerequisites for the given SkillNode are satisfied in the ledger.
	/// </summary>
	public bool ArePrerequisitesMet(string skillNodeID, SkillTreeLedger skillTreeLedger)
	{
		SkillNode skillNode = GetSkillNodeByID(skillNodeID);
		return skillNode != null && skillNode.CheckPrerequisitesMet(skillTreeLedger);
	}

	#endregion

	#region ALLOCATION_AND_REFUND

	/// <summary>
	/// Validates whether an additional skill point can be allocated to the given SkillNode
	/// within <paramref name="maxSkillPoints"/>.
	/// </summary>
	public bool CanAllocateSkillPoint(string skillNodeID, SkillTreeLedger skillTreeLedger, int maxSkillPoints = int.MaxValue)
	{
		// 1. Validate ledger and node existence
		if (skillTreeLedger == null) return false;

		SkillNode skillNode = GetSkillNodeByID(skillNodeID);
		if (skillNode == null) return false;

		// 2. Enforce the player's available point budget for this skill tree
		if (skillTreeLedger.GetTotalAllocatedSkillPoints() >= maxSkillPoints)
			return false;

		// 3. Ensure the node is not already at max rank
		int skillPointsCurrent = skillTreeLedger.GetAllocatedSkillPoints(skillNodeID);
		if (skillPointsCurrent >= skillNode.SkillPointsMax)
			return false;

		// 4. Verify all prerequisite nodes are satisfied
		return skillNode.CheckPrerequisitesMet(skillTreeLedger);
	}

	/// <summary>
	/// Allocates a point to the given SkillNode if valid within <paramref name="maxSkillPoints"/>
	/// and broadcasts a ledger-changed event.
	/// </summary>
	public bool TryAllocateSkillPoint(string skillNodeID, SkillTreeLedger skillTreeLedger, int maxSkillPoints = int.MaxValue)
	{
		if (!CanAllocateSkillPoint(skillNodeID, skillTreeLedger, maxSkillPoints))
			return false;

		skillTreeLedger.AddSkillPoint(skillNodeID);
		EventBus.RequestSkillTreeLedgerChanged(skillTreeLedger.SkillDataID);
		return true;
	}

	/// <summary>
	/// Validates whether a skill point can be refunded from the given SkillNode without breaking
	/// any allocated dependent node's required point threshold.
	/// </summary>
	public bool CanRefundSkillPoint(string skillNodeID, SkillTreeLedger skillTreeLedger)
	{
		// 1. Validate ledger, node existence, and allocated points
		if (skillTreeLedger == null) return false;

		SkillNode skillNode = GetSkillNodeByID(skillNodeID);
		if (skillNode == null) return false;

		int currentPoints = skillTreeLedger.GetAllocatedSkillPoints(skillNodeID);
		if (currentPoints <= 0) return false;

		int remainingPointsAfterRefund = currentPoints - 1;

		// 2. Block refund only if another allocated node would lose a required point threshold
		foreach (SkillNode otherSkillNode in _skillNodes)
		{
			if (otherSkillNode == null || otherSkillNode.ID == skillNodeID)
				continue;

			if (skillTreeLedger.GetAllocatedSkillPoints(otherSkillNode.ID) <= 0)
				continue;

			int requiredPoints = otherSkillNode.GetRequiredPointsForPrerequisite(skillNodeID);
			if (requiredPoints > remainingPointsAfterRefund)
				return false;
		}

		return true;
	}

	/// <summary>
	/// Refunds a point from the given SkillNode if valid and broadcasts a ledger-changed event.
	/// </summary>
	public bool TryRefundSkillPoint(string skillNodeID, SkillTreeLedger skillTreeLedger)
	{
		if (!CanRefundSkillPoint(skillNodeID, skillTreeLedger))
			return false;

		skillTreeLedger.RemoveSkillPoint(skillNodeID);
		EventBus.RequestSkillTreeLedgerChanged(skillTreeLedger.SkillDataID);
		return true;
	}

	#endregion
}
