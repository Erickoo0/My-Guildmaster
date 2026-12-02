/// <summary>
/// Contract for conditional NPC override states that temporarily supersede the daily schedule
/// and supply override dialogue and speech bubbles.
/// </summary>
public interface IStateOverrider
{
	int Priority { get; }
	bool EvaluateRequirements();
	DialogueGroup GetDialogueGroup();
	string[] GetSpeechBubbles();
}
