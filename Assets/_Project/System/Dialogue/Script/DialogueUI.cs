using TMPro;
using UnityEngine;
using UnityEngine.UI;
/// <summary>
/// Presentation component for the dialogue box UI.
/// Displays speaker name, portrait, and typewriter-animated dialogue body text.
/// </summary>
public class DialogueUI : MonoBehaviour
{
	[Header("Reference Data")]
	[SerializeField] private GameObject dialoguePanel;
	[SerializeField] private TextMeshProUGUI dialogueName;
	[SerializeField] private TypeWriter dialogueBody;
	[SerializeField] private Image dialoguePortrait;

	public GameObject DialoguePanel => dialoguePanel;
	public bool IsTyping => dialogueBody != null && dialogueBody.IsTyping;
	public bool IsVisible => dialoguePanel != null && dialoguePanel.activeInHierarchy;

	/// <summary>
	/// Updates the speaker name, portrait sprite, and begins typing the dialogue line.
	/// </summary>
	public void UpdateUI(string speakerName, string line, Sprite portrait)
	{
		if (dialogueName != null) dialogueName.text = speakerName;
		if (dialoguePortrait != null) dialoguePortrait.sprite = portrait;
		if (dialogueBody != null) dialogueBody.StartTyping(line);
	}

	/// <summary>
	/// Immediately reveals the remainder of the current dialogue line.
	/// </summary>
	public void FinishLineEarly()
	{
		dialogueBody?.FinishInstantly();
	}
}
