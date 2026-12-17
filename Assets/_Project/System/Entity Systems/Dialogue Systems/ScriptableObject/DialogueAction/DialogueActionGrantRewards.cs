using System;
using UnityEngine;
/// <summary>
/// Dialogue action that grants a <see cref="RewardBundle"/> when an NPC finishes speaking or an option is picked.
/// Pair with <see cref="RequirementGameFlag"/> and <see cref="RewardSetGameFlag"/> for one-time NPC gifts.
/// </summary>
[Serializable]
public class DialogueActionGrantRewards : DialogueAction
{
	[SerializeField] private RewardBundle _rewardBundle = new RewardBundle();

	public override void Execute()
	{
		if (_rewardBundle == null || !_rewardBundle.HasRewards)
			return;

		string speakerName = DialogueManager.Instance?.CurrentSpeaker?.DialogueName;
		string fallbackTitle = !string.IsNullOrWhiteSpace(speakerName) ? $"Gift from {speakerName}" : "Rewards";

		// Defer modal opening until dialogue closes 
		if (_rewardBundle.ShowRewardMenu && DialogueManager.Instance != null && DialogueManager.Instance.IsDialogueActive)
		{
			DialogueManager.Instance.QueuePostDialogueAction(() => RewardService.Grant(_rewardBundle, fallbackTitle));
			return;
		}

		RewardService.Grant(_rewardBundle, fallbackTitle);
	}
}
