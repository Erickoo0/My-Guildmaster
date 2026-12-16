using System;
using System.Collections.Generic;
using UnityEngine;
/// <summary>
/// A single step in a <see cref="DialogueGroup"/> containing spoken lines, optional branching choices,
/// node-completion actions, and selection criteria evaluated on the starting node by NPCs.
/// </summary>
[Serializable]
public class DialogueNode
{
	public string NodeID = "Intro";
	[TextArea(3, 10)] public string[] DialogueLines;
	public DialogueOption[] DialogueOptions;
	[SerializeReference, SubclassSelector]
	public DialogueAction[] NodeEvents;

	[Header("Selection Criteria")]
	[Tooltip("If true, DialogueGroup can enter directly at this node when all of its RequirementsList are met.")]
	public bool IsEntryNode = false;
	[Tooltip("If true and RequirementsList are met, this node is guaranteed to be picked.")]
	public bool IsImportant = false;
	[Range(0, 100)] public float SelectionWeight = 10f;
	[SerializeReference, SubclassSelector]
	public List<Requirement> RequirementsList = new List<Requirement>();

	/// <summary>
	/// Evaluates all configured <see cref="RequirementsList"/> on this node.
	/// Returns true when all RequirementsList are met.
	/// </summary>
	public bool AreRequirementsMet(GameObject context = null)
	{
		if (RequirementsList == null || RequirementsList.Count == 0)
			return true;

		for (int i = 0; i < RequirementsList.Count; i++)
		{
			Requirement requirement = RequirementsList[i];
			if (requirement != null && !requirement.IsMet(context))
				return false;
		}

		return true;
	}
}

/// <summary>
/// A player-selectable response button within a <see cref="DialogueNode"/> that can trigger actions,
/// optionally route to another node by ID, and conditionally hide itself via <see cref="RequirementsList"/>.
/// </summary>
[Serializable]
public class DialogueOption
{
	public string OptionName;
	[DialogueNodeLink]
	public string TargetNodeID;
	[SerializeReference, SubclassSelector]
	public DialogueAction[] OptionEvents;

	[Header("Visibility Requirements"), Tooltip("Option will remain hidden until all requirements are met")]
	[SerializeReference, SubclassSelector]
	public List<Requirement> RequirementsList = new List<Requirement>();

	/// <summary>
	/// Evaluates all configured <see cref="RequirementsList"/> on this option.
	/// Returns true when all RequirementsList are met.
	/// </summary>
	public bool AreRequirementsMet(GameObject context = null)
	{
		if (RequirementsList == null || RequirementsList.Count == 0)
			return true;

		for (int i = 0; i < RequirementsList.Count; i++)
		{
			Requirement requirement = RequirementsList[i];
			if (requirement != null && !requirement.IsMet(context))
				return false;
		}

		return true;
	}
}
