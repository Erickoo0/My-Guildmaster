using System.Collections.Generic;
using UnityEngine;
/// <summary>
/// Global runtime lookup registry mapping NPC entityIDs
/// to active scene <see cref="NPCController"/> instances,
/// so ScriptableObject cutscenes can reference NPCs by ID without scene references.
/// </summary>
public static class NPCRegistry
{
	private static readonly Dictionary<string, NPCController> _npcDictionary = new Dictionary<string, NPCController>();

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void ResetRegistry() => _npcDictionary.Clear();

	/// <summary>
	/// Registers an active <see cref="NPCController"/> under its unique entityID.
	/// </summary>
	public static void Register(NPCController npc)
	{
		if (npc == null)
			return;

		string npcID = npc.GetTargetID();
		if (string.IsNullOrEmpty(npcID))
			return;

		// 1. Check if the npcID already exists within the dictionary
		if (_npcDictionary.TryGetValue(npcID, out NPCController existingNpc))
		{
			// If the npcID is already registered to the NPCController
			if (existingNpc == npc)
				return;

			// If the npcID is not registered to the NPCController yet
			if (existingNpc == null)
			{
				_npcDictionary[npcID] = npc;
				return;
			}

			// If two NPCControllers share the same npcID
			Debug.LogWarning($"NPCRegistry: Duplicate NPC entityID '{npcID}' detected on {npc.gameObject.name}.");
			return;
		}

		// 2. Add the npcID if it doesn't exist in the dictionary
		_npcDictionary.Add(npcID, npc);
	}

	/// <summary>
	/// Unregisters an <see cref="NPCController"/> when disabled or destroyed.
	/// </summary>
	public static void Unregister(NPCController npc)
	{
		if (npc == null)
			return;

		string npcID = npc.GetTargetID();
		if (string.IsNullOrEmpty(npcID))
			return;

		// 1. Find the matching npcID in the dictionary and remove it
		if (_npcDictionary.TryGetValue(npcID, out NPCController existingNpc) && existingNpc == npc)
			_npcDictionary.Remove(npcID);
	}

	public static NPCController GetNpcByID(string npcID)
	{
		if (string.IsNullOrEmpty(npcID))
			return null;

		// Find the npcID in the dictionary and return its matching NPCController
		if (_npcDictionary.TryGetValue(npcID, out NPCController npc) && npc != null)
			return npc;

		Debug.LogWarning($"NPCRegistry: Could not find active NPC with entityID '{npcID}'");
		return null;
	}
}
