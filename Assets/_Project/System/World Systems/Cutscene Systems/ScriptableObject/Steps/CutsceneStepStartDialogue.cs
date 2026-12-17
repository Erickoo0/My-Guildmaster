using System;
using System.Collections;
using UnityEngine;
/// <summary>
/// Cutscene step that opens a full dialogue session with a target NPC via <see cref="DialogueManager"/>
/// and waits until the player completes the conversation before advancing to the next step.
/// </summary>
[Serializable]
public class CutsceneStepStartDialogue : CutsceneStep
{
	[HierarchySelector(typeof(NPCController))]
	[SerializeField] private string _npcEntityID;

	public override IEnumerator Execute(CutsceneContext context)
	{
		if (DialogueManager.Instance == null)
		{
			Debug.LogWarning("[CutsceneStepStartDialogue] DialogueManager.Instance is null.");
			yield break;
		}

		// 1. Resolve the NPC and its ISpeaker component
		NPCController npcController = NPCRegistry.GetNpcByID(_npcEntityID);
		if (npcController == null)
			yield break;

		Npc npc = npcController.GetComponent<Npc>();
		if (npc == null)
		{
			Debug.LogWarning($"[CutsceneStepStartDialogue] NPC '{_npcEntityID}' has no Npc component.");
			yield break;
		}

		// 2. Start dialogue and wait until the session closes completely
		DialogueManager.Instance.StartDialogue(npc);

		while (DialogueManager.Instance != null && DialogueManager.Instance.IsDialogueActive)
			yield return null;

		// 3. Yield one extra frame so post-dialogue cleanup finishes before the next step runs
		yield return null;
	}
}
