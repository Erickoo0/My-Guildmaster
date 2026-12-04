using System;
using System.Collections.Generic;
using UnityEngine;
/// <summary>
/// Static blueprint for a single node in a SkillTree, containing metadata, prerequisites, and modifiers.
/// </summary>
[Serializable]
public class SkillNode
{
	[Header("Identity")]
	[SerializeField] private string _id;
	[SerializeField] private string _displayName;
	[SerializeField] private Sprite _icon;
	[TextArea]
	[SerializeField] private string _description;

	[Header("UI Layout")]
	[SerializeField] private Vector2 _uiPosition;

	[Header("Point Rules")]
	[Min(1)]
	[SerializeField] private int _skillPointsMax = 1;

	[Header("Prerequisites")]
	[SerializeField] private List<SkillNodePrerequisite> _prerequisites = new List<SkillNodePrerequisite>();

	[Header("Modifiers")]
	[Tooltip("Modifiers applied once for each allocated point in this node.")]
	[SerializeReference, SubclassSelector] private List<ModifierSkillBase> _modifiers = new List<ModifierSkillBase>();

	public string ID => _id;
	public string DisplayName => _displayName;
	public string Description => _description;
	public Sprite Icon => _icon;
	public Vector2 UIPosition => _uiPosition;
	public int SkillPointsMax => _skillPointsMax;
	public IReadOnlyList<SkillNodePrerequisite> Prerequisites => _prerequisites;
	public IReadOnlyList<ModifierSkillBase> Modifiers => _modifiers;

	#region PREREQUISITES

	/// <summary>
	/// Returns true if every configured prerequisite for this node is satisfied in the given ledger.
	/// </summary>
	public bool CheckPrerequisitesMet(SkillTreeLedger ledger)
	{
		if (ledger == null) return false;
		if (_prerequisites == null || _prerequisites.Count == 0) return true;

		foreach (SkillNodePrerequisite prerequisite in _prerequisites)
		{
			if (prerequisite == null) continue;
			if (!prerequisite.CheckRequiredSkillNodeIsMet(ledger))
				return false;
		}

		return true;
	}

	/// <summary>
	/// Returns true if this node lists the given node ID as a prerequisite.
	/// </summary>
	public bool HasPrerequisite(string prerequisiteNodeID) => GetRequiredPointsForPrerequisite(prerequisiteNodeID) > 0;

	/// <summary>
	/// Returns the highest point threshold this node requires from the given prerequisite node ID, or 0 if none.
	/// </summary>
	public int GetRequiredPointsForPrerequisite(string prerequisiteNodeID)
	{
		if (string.IsNullOrWhiteSpace(prerequisiteNodeID) || _prerequisites == null)
			return 0;

		int highestRequirement = 0;
		foreach (SkillNodePrerequisite prerequisite in _prerequisites)
		{
			if (prerequisite != null && prerequisite.RequiredSkillNodeID == prerequisiteNodeID)
				highestRequirement = Mathf.Max(highestRequirement, prerequisite.RequiredSkillPoints);
		}

		return highestRequirement;
	}

	#endregion
}
