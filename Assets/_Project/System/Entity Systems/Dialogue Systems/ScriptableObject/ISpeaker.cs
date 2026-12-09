using UnityEngine;
/// <summary>
/// Defines any entity or prop that can supply speaker identity and dialogue data to <see cref="DialogueManager"/>.
/// </summary>
public interface ISpeaker
{
	string DialogueName { get; }
	Sprite DialoguePortrait { get; }
	DialogueGroup CurrentDialogueGroup { get; }
}
