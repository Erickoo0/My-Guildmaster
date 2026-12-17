using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
/// <summary>
/// Manages the stack of open UI menus, player movement locking, pause menu precedence, and UI/Player input action map switching.
/// </summary>
public class UIManager : MonoBehaviour
{
	private Stack<GameObject> _panelStack = new Stack<GameObject>();
	private Coroutine _switchActionMapRoutine;

	#region PUBLIC_API

	/// <summary>
	/// Handles the UI close-menu input (e.g., ESC) by closing the top-most open menu.
	/// </summary>
	public void OnCloseMenuInput(InputAction.CallbackContext context)
	{
		if (!context.performed)
			return;

		// Ignore ESC menu / close input during active cutscenes
		if (CutsceneManager.IsPlaying)
			return;

		PruneDestroyedPanels();
		if (_panelStack.Count > 0)
			HandleMenuCloseRequest();
	}

	#endregion

	#region UNITY_LIFECYCLE

	private void OnEnable()
	{
		EventBus.OnMenuOpenRequested += HandleMenuOpenRequest;
		EventBus.OnMenuCloseRequested += HandleMenuCloseRequest;
		EventBus.OnAllMenusCloseRequested += HandleCloseAllMenuRequest;
	}

	private void OnDisable()
	{
		EventBus.OnMenuOpenRequested -= HandleMenuOpenRequest;
		EventBus.OnMenuCloseRequested -= HandleMenuCloseRequest;
		EventBus.OnAllMenusCloseRequested -= HandleCloseAllMenuRequest;

		CancelPendingActionMapSwitch();
	}

	#endregion

	#region EVENT_HANDLERS

	private void HandleCloseAllMenuRequest()
	{
		PruneDestroyedPanels();
		while (_panelStack.Count > 0)
			HandleMenuCloseRequest();
	}

	private void HandleMenuOpenRequest(GameObject menu)
	{
		PruneDestroyedPanels();

		// 1. Ignore null or already-open menus
		if (menu == null || _panelStack.Contains(menu))
			return;

		// 2. During cutscenes, only permit DialoguePanel to open, block all other menus
		if (CutsceneManager.IsPlaying)
		{
			GameObject dialoguePanel = DialogueManager.Instance != null ? DialogueManager.Instance.DialoguePanel : null;
			if (dialoguePanel == null || menu != dialoguePanel)
				return;
		}

		// 3. Do not allow other menus to open while the Pause Menu is active
		GameObject pauseMenuPanel = PauseManager.Instance != null ? PauseManager.Instance.PauseMenuPanel : null;
		bool isPauseMenu = pauseMenuPanel != null && menu == pauseMenuPanel;
		if (pauseMenuPanel != null && _panelStack.Contains(pauseMenuPanel) && !isPauseMenu)
			return;

		// 4. Cancel any pending return to Player action map from a menu closed earlier this frame
		CancelPendingActionMapSwitch();

		// 5. If first menu is opening, lock player movement and switch to UI Input Map
		if (_panelStack.Count == 0)
		{
			EventBus.RequestPlayerMovementToggle(false);
			SwitchCurrentActionMapSafe("UI");
		}

		// 6. Only pause world simulation when the Pause Menu itself is opened
		if (isPauseMenu)
			PauseManager.SetPause(true);

		menu.SetActive(true);
		menu.transform.SetAsLastSibling();
		_panelStack.Push(menu);
	}

	private void HandleMenuCloseRequest(GameObject menu = null)
	{
		PruneDestroyedPanels();
		if (_panelStack.Count <= 0)
			return;

		GameObject closedMenu;

		// 1. Remove top menu if no specific menu is requested
		if (menu == null)
		{
			closedMenu = _panelStack.Pop();
		} else
		{
			// 2. Ignore close requests for menus that are not currently on the stack
			if (!_panelStack.Contains(menu))
				return;

			closedMenu = menu;
			if (_panelStack.Peek() == menu)
			{
				_panelStack.Pop();
			} else
			{
				// Stacks enumerate top-to-bottom, so reverse before rebuilding to preserve draw order
				List<GameObject> tempStack = new List<GameObject>(_panelStack);
				tempStack.Remove(menu);
				tempStack.Reverse();
				_panelStack = new Stack<GameObject>(tempStack);
			}
		}

		// 3. Deactivate closed menu immediately so activeSelf checks remain accurate on the same frame
		if (closedMenu != null)
			closedMenu.SetActive(false);

		// 4. Unpause immediately if the Pause Menu was closed
		GameObject pauseMenuPanel = PauseManager.Instance != null ? PauseManager.Instance.PauseMenuPanel : null;
		if (closedMenu != null && closedMenu == pauseMenuPanel)
			PauseManager.SetPause(false);

		// 5. Broadcast that a specific menu was closed
		if (closedMenu != null)
			EventBus.NotifyMenuClosed(closedMenu);

		// 6. If no menus remain And no cutscene owns control, restore gameplay movement and defer action-map switch to end of frame to avoid ESC bleed-through
		if (_panelStack.Count <= 0 && !CutsceneManager.IsPlaying)
		{
			EventBus.RequestPlayerMovementToggle(true);
			PauseManager.SetPause(false);

			CancelPendingActionMapSwitch();
			_switchActionMapRoutine = StartCoroutine(SwitchActionMapDeferred("Player"));
		}
	}

	#endregion

	#region HELPERS

	private void PruneDestroyedPanels()
	{
		if (_panelStack.Count == 0)
			return;

		bool hasNull = false;
		foreach (GameObject panel in _panelStack)
		{
			if (panel == null)
			{
				hasNull = true;
				break;
			}
		}

		if (!hasNull)
			return;

		List<GameObject> validPanels = new List<GameObject>(_panelStack.Count);
		foreach (GameObject panel in _panelStack)
		{
			if (panel != null)
				validPanels.Add(panel);
		}

		validPanels.Reverse();
		_panelStack = new Stack<GameObject>(validPanels);
	}

	private void CancelPendingActionMapSwitch()
	{
		if (_switchActionMapRoutine != null)
		{
			StopCoroutine(_switchActionMapRoutine);
			_switchActionMapRoutine = null;
		}
	}

	private IEnumerator SwitchActionMapDeferred(string mapName)
	{
		yield return new WaitForEndOfFrame();
		_switchActionMapRoutine = null;

		// Re-verify no menu reopened before the end of the frame
		PruneDestroyedPanels();
		if (_panelStack.Count == 0 && !CutsceneManager.IsPlaying)
			SwitchCurrentActionMapSafe(mapName);
	}

	private void SwitchCurrentActionMapSafe(string mapName)
	{
		if (PlayerInputManager.Instance == null || PlayerInputManager.Instance.PlayerInput == null)
			return;

		PlayerInputManager.Instance.PlayerInput.SwitchCurrentActionMap(mapName);
	}

	#endregion
}
