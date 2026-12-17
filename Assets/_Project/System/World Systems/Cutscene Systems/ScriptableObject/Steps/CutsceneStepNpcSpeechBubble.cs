using System;
using System.Collections;
using UnityEngine;
/// <summary>
/// Cutscene step that triggers a scripted floating speech bubble above an NPC
/// via <see cref="SpeechBubbleController.PlayScriptedBubble"/> (ideal during camera pans across town).
/// </summary>
[Serializable]
public class CutsceneStepNpcSpeechBubble : CutsceneStep
{
	[HierarchySelector(typeof(NPCController))]
	[SerializeField] private string _npcEntityID;

	[TextArea(2, 4)]
	[SerializeField] private string _line;

	[SerializeField, Min(0.2f)] private float _duration = 2.5f;

	[Tooltip("If checked, waits for the bubble duration before continuing. Uncheck to let the camera keep panning while it displays.")]
	[SerializeField] private bool _waitForCompletion = false;

	public override IEnumerator Execute(CutsceneContext context)
	{
		if (string.IsNullOrWhiteSpace(_line))
			yield break;

		// 1. Look up the target NPC and its SpeechBubbleController
		NPCController npc = NPCRegistry.GetNpcByID(_npcEntityID);
		if (npc == null)
			yield break;

		SpeechBubbleController speechBubbleController = npc.GetComponent<SpeechBubbleController>();
		if (speechBubbleController == null)
		{
			Debug.LogWarning($"[CutsceneStepNpcSpeechBubble] NPC '{_npcEntityID}' has no SpeechBubbleController component.");
			yield break;
		}

		// 2. Spawn the scripted speech bubble line
		speechBubbleController.PlayScriptedBubble(_line, _duration);

		// 3. Optionally wait until the bubble finishes displaying
		if (_waitForCompletion)
			yield return new WaitForSeconds(_duration);
	}
}
