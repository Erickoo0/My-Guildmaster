using System;
using UnityEngine;
/// <summary>
/// Dialogue action that starts a <see cref="CutsceneSequenceSo"/> when a dialogue node completes
/// or a dialogue option is chosen, deferring playback cleanly until one frame after dialogue closes.
/// </summary>
[Serializable]
public class DialogueActionPlayCutscene : DialogueAction
{
	[SerializeField] private CutsceneSequenceSo _cutscene;

	public override void Execute()
	{
		if (_cutscene == null)
			return;

		// 1. Defer cutscene start until dialogue finishes closing so UIManager and DialoguePanel close cleanly
		if (DialogueManager.Instance != null && DialogueManager.Instance.IsDialogueActive)
		{
			DialogueManager.Instance.QueuePostDialogueAction(() => CutsceneManager.Instance?.PlayCutscene(_cutscene));
			return;
		}

		CutsceneManager.Instance?.PlayCutscene(_cutscene);
	}
}
