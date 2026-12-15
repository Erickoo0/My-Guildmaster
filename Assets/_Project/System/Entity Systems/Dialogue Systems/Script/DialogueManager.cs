using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
/// <summary>
/// Singleton manager that drives branching NPC/prop dialogue sessions,
/// coordinates typewriter line progression, executes dialogue node/option actions,
/// and delegates rendering and option button creation to <see cref="DialogueUI"/>
/// and <see cref="DialogueOptionController"/>.
/// </summary>
public class DialogueManager : MonoBehaviour
{
	private const float OptionSelectionBuffer = 0.5f;

	private readonly Queue<Action> _postDialogueActions = new Queue<Action>();

	private DialogueGroup _currentDialogueGroup;
	private DialogueNode _currentDialogueNode;
	private int _currentLineIndex;
	private ISpeaker _currentSpeaker;
	private DialogueOptionController _dialogueOptionController;

	private DialogueUI _dialogueUI;
	private Coroutine _flushPostDialogueRoutine;
	private bool _isWaitingChoice;
	private int _lastNavigateDirection;
	private float _optionSelectionBufferTimer;

	public static DialogueManager Instance { get; private set; }
	public ISpeaker CurrentSpeaker => _currentSpeaker;
	public bool IsDialogueActive => _currentDialogueNode != null;

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void ResetStatics() => Instance = null;

	#region UNITY_LIFECYCLE

	private void Awake()
	{
		// 1. Enforce singleton instance
		if (Instance != null && Instance != this)
		{
			Debug.LogWarning("Multiple DialogueManagers detected. Destroying duplicate.");
			Destroy(gameObject);
			return;
		}
		Instance = this;

		// 2. Cache sibling UI and option controller components
		_dialogueUI = GetComponent<DialogueUI>();
		_dialogueOptionController = GetComponent<DialogueOptionController>();
	}

	private void OnEnable() => EventBus.OnMenuClosed += HandleForcedClose;

	private void OnDisable()
	{
		EventBus.OnMenuClosed -= HandleForcedClose;
		_flushPostDialogueRoutine = null;
	}

	private void OnDestroy()
	{
		_postDialogueActions.Clear();
		if (Instance == this)
			Instance = null;
	}

	#endregion

	#region PUBLIC_API

	/// <summary>
	/// Begins a new dialogue session for the given speaker if no dialogue is currently active.
	/// </summary>
	public void StartDialogue(ISpeaker speaker)
	{
		// 1. Guard against overlapping sessions or missing UI/speaker data
		if (_currentDialogueNode != null || speaker == null || _dialogueUI == null) return;

		DialogueGroup dialogueGroup = speaker.CurrentDialogueGroup;
		if (dialogueGroup == null) return;

		DialogueNode startingNode = dialogueGroup.GetStartingNode();
		if (startingNode == null) return;

		// 2. Commit active dialogue state only after all prerequisites are validated
		_currentSpeaker = speaker;
		_currentDialogueGroup = dialogueGroup;
		_currentDialogueNode = startingNode;
		_currentLineIndex = 0;
		_isWaitingChoice = false;

		// 3. Clear stale option buttons, open the dialogue menu, and display the first line
		_dialogueOptionController?.ClearOptions();
		EventBus.RequestOpenMenu(_dialogueUI.DialoguePanel);
		UpdateDisplay();
	}

	/// <summary>
	/// Handles player input to fast-forward typing or advance to the next dialogue line.
	/// </summary>
	public void OnAdvanceDialogueInput(InputAction.CallbackContext context)
	{
		if (_currentDialogueNode == null || !context.performed || _dialogueUI == null || !_dialogueUI.IsVisible)
			return;

		// 1. Finish the typewriter animation instantly if the line is still typing
		if (_dialogueUI.IsTyping)
		{
			_dialogueUI.FinishLineEarly();
		}
		// 2. Ignore advance input while waiting for the player to pick an option button
		else if (_isWaitingChoice)
		{
			return;
		}
		// 3. Otherwise advance to the next line or close dialogue
		else
		{
			ContinueDialogue();
		}
	}

	/// <summary>
	/// Cycles dialogue option buttons up/down (W/S or Up/Down) while waiting for a player choice.
	/// </summary>
	public void OnNavigateDialogueInput(InputAction.CallbackContext context)
	{
		Vector2 input = context.ReadValue<Vector2>();

		// 1. Reset direction latch when vertical input returns to neutral (handles both Value and PassThrough actions)
		if (context.canceled || Mathf.Abs(input.y) < 0.5f)
		{
			_lastNavigateDirection = 0;
			return;
		}

		if (!context.performed || !_isWaitingChoice || _dialogueUI == null || !_dialogueUI.IsVisible)
			return;

		// 2. Step down (+1) on S/Down or up (-1) on W/Up once per press
		int direction = input.y < 0f ? 1 : -1;
		if (direction == _lastNavigateDirection)
			return;

		_lastNavigateDirection = direction;
		CycleDialogueOption(direction);
	}

	/// <summary>
	/// Schedules <paramref name="action"/> to run one frame after the active dialogue closes.
	/// </summary>
	public void QueuePostDialogueAction(Action action)
	{
		if (action == null)
			return;

		if (!IsDialogueActive)
		{
			action.Invoke();
			return;
		}

		_postDialogueActions.Enqueue(action);
	}

	#endregion

	#region DIALOGUE_FLOW

	private void ContinueDialogue()
	{
		_currentLineIndex++;

		if (_currentDialogueNode.dialogueLines != null && _currentLineIndex < _currentDialogueNode.dialogueLines.Length)
			UpdateDisplay();
		else
			CloseDialogue();
	}

	private void UpdateDisplay()
	{
		// 1. Abort safely if the active node has no dialogue lines configured
		if (_currentDialogueNode.dialogueLines == null || _currentDialogueNode.dialogueLines.Length == 0)
		{
			Debug.LogWarning($"DialogueManager: Node '{_currentDialogueNode.nodeID}' has no dialogue lines.");
			CloseDialogue();
			return;
		}

		// 2. Render speaker metadata and start typing the current line
		string currentLine = _currentDialogueNode.dialogueLines[_currentLineIndex];
		_dialogueUI.UpdateUI(_currentSpeaker.DialogueName, currentLine, _currentSpeaker.DialoguePortrait);

		// 3. On the final line of the node, run node actions and present any branching options
		bool isLastLine = _currentLineIndex == _currentDialogueNode.dialogueLines.Length - 1;
		if (!isLastLine) return;

		if (_currentDialogueNode.nodeEvents != null)
		{
			foreach (DialogueAction nodeEvent in _currentDialogueNode.nodeEvents)
				nodeEvent?.Execute();
		}

		PresentOptionsIfAvailable();
	}

	#endregion

	#region OPTION_HANDLING

	private void PresentOptionsIfAvailable()
	{
		bool hasOptions = _currentDialogueNode.dialogueOptions != null && _currentDialogueNode.dialogueOptions.Length > 0;
		if (!hasOptions || _dialogueOptionController == null) return;

		// 1. Enter choice-wait mode with a short input buffer to prevent accidental instant clicks
		_isWaitingChoice = true;
		_lastNavigateDirection = 0;
		_optionSelectionBufferTimer = Time.unscaledTime + OptionSelectionBuffer;

		// 2. Spawn option buttons with none highlighted initially (mouse hover or W/S will highlight)
		_dialogueOptionController.CreateButtons(_currentDialogueNode.dialogueOptions, HandleOptionSelected);

		if (EventSystem.current != null)
			EventSystem.current.SetSelectedGameObject(null);
	}

	private void CycleDialogueOption(int direction)
	{
		if (_dialogueOptionController == null || EventSystem.current == null)
			return;

		int buttonCount = _dialogueOptionController.ButtonCount;
		if (buttonCount == 0)
			return;

		// 1. Look up the currently highlighted option index (-1 if nothing is selected yet)
		int currentIndex = _dialogueOptionController.GetButtonIndex(EventSystem.current.currentSelectedGameObject);

		// 2. Pick the first option on S/Down or last on W/Up when nothing is selected; otherwise wrap around
		int nextIndex = currentIndex < 0
			? (direction > 0 ? 0 : buttonCount - 1)
			: (currentIndex + direction + buttonCount)%buttonCount;

		GameObject nextButton = _dialogueOptionController.GetButton(nextIndex);
		if (nextButton != null)
			EventSystem.current.SetSelectedGameObject(nextButton);
	}

	private void HandleOptionSelected(DialogueOption selectedOption)
	{
		if (selectedOption == null || Time.unscaledTime < _optionSelectionBufferTimer) return;

		// 1. Leave choice-wait mode and clear option buttons
		_isWaitingChoice = false;
		_lastNavigateDirection = 0;
		_dialogueOptionController?.ClearOptions();

		// 2. Execute option actions while CurrentSpeaker is still valid (e.g., opening a shop)
		if (selectedOption.optionEvents != null)
		{
			foreach (DialogueAction optionEvent in selectedOption.optionEvents)
				optionEvent?.Execute();
		}

		// 3. Branch to the target dialogue node if one is linked
		if (!string.IsNullOrEmpty(selectedOption.targetNodeID) && _currentDialogueGroup != null)
		{
			DialogueNode nextNode = _currentDialogueGroup.GetNodeByID(selectedOption.targetNodeID);
			if (nextNode != null)
			{
				_currentDialogueNode = nextNode;
				_currentLineIndex = 0;
				UpdateDisplay();
				return;
			}

			Debug.LogError($"DialogueManager: Could not find node with ID '{selectedOption.targetNodeID}'.");
		}

		// 4. Close the dialogue session if there is no valid next node
		CloseDialogue();
	}

	#endregion

	#region CLEANUP

	private void HandleForcedClose(GameObject closedMenu)
	{
		if (_dialogueUI != null && closedMenu == _dialogueUI.DialoguePanel)
			ResetDialogueState();
	}

	private void CloseDialogue()
	{
		if (_dialogueUI != null)
			EventBus.RequestCloseMenu(_dialogueUI.DialoguePanel);

		ResetDialogueState();
	}

	private void ResetDialogueState()
	{
		_currentLineIndex = 0;
		_currentDialogueGroup = null;
		_currentDialogueNode = null;
		_isWaitingChoice = false;
		_lastNavigateDirection = 0;
		_dialogueOptionController?.ClearOptions();
		_currentSpeaker = null;

		if (_flushPostDialogueRoutine == null && _postDialogueActions.Count > 0 && isActiveAndEnabled)
			_flushPostDialogueRoutine = StartCoroutine(FlushPostDialogueActionsNextFrame());
	}

	private IEnumerator FlushPostDialogueActionsNextFrame()
	{
		yield return null;
		_flushPostDialogueRoutine = null;

		while (_postDialogueActions.Count > 0)
			_postDialogueActions.Dequeue()?.Invoke();
	}

	#endregion
}
