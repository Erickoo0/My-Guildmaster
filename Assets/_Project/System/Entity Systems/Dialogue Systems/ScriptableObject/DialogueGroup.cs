using System.Collections.Generic;
using UnityEngine;
/// <summary>
/// ScriptableObject container representing a single branching conversation graph composed of
/// linked <see cref="DialogueNode"/> entries, supporting conditional entry nodes and a fallback starting node.
/// </summary>
[CreateAssetMenu(fileName = "NewDialogueGroup", menuName = "Dialogue System/Dialogue Group")]
public class DialogueGroup : ScriptableObject
{
	[Header("Dialogue Nodes")]
	[SerializeField, DialogueNodeLink] private string _startingNodeID = "Intro";
	[SerializeField] private List<DialogueNode> _dialogueNodesList = new List<DialogueNode>();

	public string StartingNodeID => _startingNodeID;
	public List<DialogueNode> DialogueNodesList => _dialogueNodesList;

#if UNITY_EDITOR
	#region EDITOR_VALIDATION

	private void OnValidate()
	{
		if (DialogueNodesList == null || DialogueNodesList.Count == 0) return;

		HashSet<string> existingIDs = new HashSet<string>();

		foreach (DialogueNode node in DialogueNodesList)
		{
			if (node == null) continue;

			// 1. Warn on missing node IDs
			if (string.IsNullOrWhiteSpace(node.NodeID))
			{
				Debug.LogWarning($"[DialogueGroup: {name}] A node is missing an ID!");
			}
			// 2. Flag duplicate node IDs that would break option routing
			else if (!existingIDs.Add(node.NodeID))
			{
				Debug.LogError($"[DialogueGroup: {name}] DUPLICATE ID FOUND: '{node.NodeID}'. This will break routing.");
			}

			// 3. Validate that all option target links resolve to an existing node
			if (node.DialogueOptions != null)
			{
				foreach (DialogueOption option in node.DialogueOptions)
				{
					if (option != null && !string.IsNullOrEmpty(option.TargetNodeID) && !NodeExists(option.TargetNodeID))
					{
						Debug.LogError($"[DialogueGroup: {name}] Broken link! Node '{node.NodeID}' points to missing target '{option.TargetNodeID}'.");
					}
				}
			}
		}

		// 4. Warn if the fallback startingNodeID does not match any node in this group
		if (!string.IsNullOrWhiteSpace(StartingNodeID) && !NodeExists(StartingNodeID))
		{
			Debug.LogWarning($"[DialogueGroup: {name}] Starting Node ID '{StartingNodeID}' does not match any node.");
		}
	}

	private bool NodeExists(string id) => DialogueNodesList.Exists(n => n != null && n.NodeID == id);

	#endregion
#endif

	#region NODE_LOOKUP

	/// <summary>
	/// Resolves the active entry node for this conversation:
	/// 1. Evaluates any node marked <see cref="DialogueNode.IsEntryNode"/> top-to-bottom and returns the first whose requirements pass.
	/// 2. Falls back to <see cref="StartingNodeID"/> if no conditional entry node matched.
	/// 3. Falls back to index 0 with a warning if <see cref="StartingNodeID"/> is missing.
	/// </summary>
	public DialogueNode GetStartingNode()
	{
		// 1. If no dialogue nodes exist
		if (_dialogueNodesList == null || _dialogueNodesList.Count == 0)
		{
			Debug.LogError($"DialogueGroup: '{name}' has no dialogue nodes configured.");
			return null;
		}

		// 2. Check for conditional entry nodes top to bottom (highest priority should go on top)
		for (int i = 0; i < _dialogueNodesList.Count; i++)
		{
			DialogueNode node = _dialogueNodesList[i];
			if (node != null && node.IsEntryNode && node.AreRequirementsMet())
				return node;
		}

		// 3. Fallback to the default StartingNodeID
		DialogueNode startNode = _dialogueNodesList.Find(n => n != null && n.NodeID == _startingNodeID);
		if (startNode == null)
		{
			Debug.LogWarning($"DialogueGroup: Starting Node ID '{_startingNodeID}' not found in '{name}'. Falling back to Index 0.");
			return _dialogueNodesList[0];
		}

		return startNode;
	}

	/// <summary>
	/// Looks up a dialogue node within this group by its string ID, or returns null if not found.
	/// </summary>
	public DialogueNode GetNodeByID(string id)
	{
		if (string.IsNullOrEmpty(id) || _dialogueNodesList == null)
			return null;

		return _dialogueNodesList.Find(n => n != null && n.NodeID == id);
	}

	#endregion
}
