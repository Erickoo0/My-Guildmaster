using System.Collections.Generic;
using UnityEngine;
/// <summary>
/// ScriptableObject container representing a single branching conversation graph composed of
/// linked <see cref="DialogueNode"/> entries.
/// </summary>
[CreateAssetMenu(fileName = "NewDialogueGroup", menuName = "Dialogue System/Dialogue Group")]
public class DialogueGroup : ScriptableObject
{
	[Header("Dialogue Nodes")]
	[SerializeField] private string startingNodeID = "Intro";
	[SerializeField] private List<DialogueNode> dialogueNodes = new List<DialogueNode>();

	public List<DialogueNode> DialogueNodes => dialogueNodes;

#if UNITY_EDITOR
	#region EDITOR_VALIDATION

	private void OnValidate()
	{
		if (dialogueNodes == null || dialogueNodes.Count == 0) return;

		HashSet<string> existingIDs = new HashSet<string>();

		foreach (DialogueNode node in dialogueNodes)
		{
			if (node == null) continue;

			// 1. Warn on missing node IDs
			if (string.IsNullOrWhiteSpace(node.nodeID))
			{
				Debug.LogWarning($"[DialogueGroup: {name}] A node is missing an ID!");
			}
			// 2. Flag duplicate node IDs that would break option routing
			else if (!existingIDs.Add(node.nodeID))
			{
				Debug.LogError($"[DialogueGroup: {name}] DUPLICATE ID FOUND: '{node.nodeID}'. This will break routing.");
			}

			// 3. Validate that all option target links resolve to an existing node
			if (node.dialogueOptions != null)
			{
				foreach (DialogueOption option in node.dialogueOptions)
				{
					if (option != null && !string.IsNullOrEmpty(option.targetNodeID) && !NodeExists(option.targetNodeID))
					{
						Debug.LogError($"[DialogueGroup: {name}] Broken link! Node '{node.nodeID}' points to missing target '{option.targetNodeID}'.");
					}
				}
			}
		}
	}

	#endregion
#endif

#if UNITY_EDITOR
	private bool NodeExists(string id) => dialogueNodes.Exists(n => n != null && n.nodeID == id);
#endif

	#region NODE_LOOKUP

	/// <summary>
	/// Returns the configured starting node, falling back to the first node if the starting ID is missing.
	/// </summary>
	public DialogueNode GetStartingNode()
	{
		if (dialogueNodes == null || dialogueNodes.Count == 0)
		{
			Debug.LogError($"[DialogueGroup]: '{name}' has no dialogue nodes configured.");
			return null;
		}

		DialogueNode startNode = dialogueNodes.Find(n => n != null && n.nodeID == startingNodeID);
		if (startNode == null)
		{
			Debug.LogWarning($"[DialogueGroup]: Starting Node ID '{startingNodeID}' not found in '{name}'. Falling back to Index 0.");
			return dialogueNodes[0];
		}

		return startNode;
	}

	/// <summary>
	/// Looks up a dialogue node within this group by its string ID, or returns null if not found.
	/// </summary>
	public DialogueNode GetNodeByID(string id)
	{
		if (string.IsNullOrEmpty(id) || dialogueNodes == null)
			return null;

		return dialogueNodes.Find(n => n != null && n.nodeID == id);
	}

	#endregion
}
