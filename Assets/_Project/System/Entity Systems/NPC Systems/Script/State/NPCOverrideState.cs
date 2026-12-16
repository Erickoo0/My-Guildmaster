using System;
/// <summary>
/// Standard runtime override state driven by an <see cref="NpcOverrideStateSo"/> profile.
/// Stays active until its requirements are no longer met, while deferring exits if the player is currently talking to this NPC.
/// </summary>
[Serializable]
public class NPCOverrideState : BaseNPCOverrideWanderState
{
	/// <summary>
	/// Updates movement and exits the override state once its requirements are no longer satisfied,
	/// unless the player is actively in dialogue with this NPC.
	/// </summary>
	public override void Update()
	{
		base.Update();

		// Never exit or walk away while the player is reading NPC dialogue
		if (controller.IsInDialogueWithPlayer)
			return;

		// Exit override once its requirements stop being satisfied
		if (!AreRequirementsMet())
			FinishOverride();
	}
}
