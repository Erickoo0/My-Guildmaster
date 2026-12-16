using UnityEngine;
/// <summary>
/// Interactable component that allows world props (signs, books, statues) to trigger
/// dialogue using either a full <see cref="DialogueGroup"/> asset or inline dialogue strings.
/// </summary>
public class InteractableDialogue : MonoBehaviour, IInteractable, ISpeaker
{
	[Header("Settings")]
	[SerializeField] private bool _isInteractable = true;

	[Header("Dialogue Data")]
	[SerializeField] private string _dialogueName;
	[Tooltip("Optional inline dialogue lines used when no DialogueGroup asset is assigned.")]
	[SerializeField] private string[] _dialogueLines;
	[SerializeField] private DialogueGroup _dialogueGroup;

	private Sprite _dialoguePortrait;
	private DialogueGroup _runTimeDialogueGroup;

	#region PRIVATE_HELPERS

	private void GenerateRuntimeDialogueGroup()
	{
		// 1. Allocate an in-memory DialogueGroup for simple inline string dialogues
		_runTimeDialogueGroup = ScriptableObject.CreateInstance<DialogueGroup>();

		// 2. Wrap the configured lines in a default "Intro" node
		DialogueNode tempNode = new DialogueNode
		{
			NodeID = "Intro",
			DialogueLines = _dialogueLines,
			DialogueOptions = new DialogueOption[0],
			IsImportant = false,
			SelectionWeight = 10f
		};

		// 3. Register the node on the runtime group
		_runTimeDialogueGroup.DialogueNodesList.Add(tempNode);
	}

	#endregion

	#region PROPERTIES

	public string DialogueName => _dialogueName;
	public Sprite DialoguePortrait => _dialoguePortrait;

	public DialogueGroup CurrentDialogueGroup
	{
		get
		{
			if (_dialogueGroup != null)
				return _dialogueGroup;

			if (_runTimeDialogueGroup == null)
				GenerateRuntimeDialogueGroup();

			return _runTimeDialogueGroup;
		}
	}

	#endregion

	#region LIFECYCLE

	private void Awake()
	{
		// Cache the prop's sprite as its dialogue portrait (checking children as fallback)
		if (TryGetComponent(out SpriteRenderer spriteRenderer) || (spriteRenderer = GetComponentInChildren<SpriteRenderer>()) != null)
			_dialoguePortrait = spriteRenderer.sprite;
	}

	private void OnDestroy()
	{
		// Runtime ScriptableObject instances are not auto-destroyed with their owning MonoBehaviour
		if (_runTimeDialogueGroup != null)
			Destroy(_runTimeDialogueGroup);
	}

	#endregion

	#region PUBLIC_API

	public bool CanInteract() =>
		_isInteractable && (_dialogueGroup != null || (_dialogueLines != null && _dialogueLines.Length > 0));

	/// <summary>
	/// Starts dialogue for this prop when interaction is allowed.
	/// </summary>
	public void Interact(ControllerPlayer controllerPlayer)
	{
		if (!CanInteract()) return;
		DialogueManager.Instance?.StartDialogue(this);
	}

	/// <summary>
	/// Enables or disables player interaction with this dialogue prop.
	/// </summary>
	public void SetInteractable(bool value) => _isInteractable = value;

	#endregion
}
