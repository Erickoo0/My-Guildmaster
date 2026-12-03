using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
public class UIManager : MonoBehaviour
{
	private Stack<GameObject> _panelStack = new Stack<GameObject>();

	private void OnEnable()
	{
		EventBus.OnMenuOpenRequested += HandleMenuOpenRequest;
		EventBus.OnMenuCloseRequested += HandleMenuCloseRequest;
	}

	private void OnDisable()
	{
		EventBus.OnMenuOpenRequested -= HandleMenuOpenRequest;
		EventBus.OnMenuCloseRequested -= HandleMenuCloseRequest;
	}

	private void HandleMenuOpenRequest(GameObject menu)
	{
		// Safety Check
		if (menu == null || _panelStack.Contains(menu)) return;

		GameObject pauseMenuPanel = PauseManager.Instance != null ? PauseManager.Instance.PauseMenuPanel : null;
		bool isPauseMenu = pauseMenuPanel != null && menu == pauseMenuPanel;

		// 1. Do not allow other menus to open while the Pause Menu is active
		if (pauseMenuPanel != null && pauseMenuPanel.activeSelf && !isPauseMenu) return;

		// 2. If first menu is opening, lock player movement and switch to UI Input Map
		if (_panelStack.Count == 0)
		{
			EventBus.RequestPlayerMovementToggle(false);
			PlayerInputManager.Instance.PlayerInput.SwitchCurrentActionMap("UI");
		}

		// 3. Only pause world simulation when the Pause Menu itself is opened
		if (isPauseMenu)
			PauseManager.SetPause(true);

		menu.SetActive(true);
		menu.transform.SetAsLastSibling(); // Set the menu to be the last sibling for draw order
		_panelStack.Push(menu);
	}

	// When the ESC key gets pressed, send a close request
	public void OnCloseMenuInput(InputAction.CallbackContext context)
	{
		if (!context.performed) return; // Guard Clause to stop the input from firing 3 times

		if (_panelStack.Count > 0) HandleMenuCloseRequest();
	}

	private void HandleMenuCloseRequest(GameObject menu = null)
	{
		if (_panelStack.Count <= 0) return;

		GameObject closedMenu = null;

		// 1. Remove top menu if no specific menu is requested
		if (menu == null)
		{
			closedMenu = _panelStack.Pop();
			StartCoroutine(CloseMenu(closedMenu));
		} else // 2. Remove specific menu
		{
			closedMenu = menu;
			if (_panelStack.Peek() == menu)
			{
				_panelStack.Pop();
			} else
			{
				// CRITICAL FIX: Stacks iterate backwards. You must reverse the list 
				// before rebuilding the stack, or your UI draw order will flip forever!
				List<GameObject> tempStack = new List<GameObject>(_panelStack);
				tempStack.Remove(menu);
				tempStack.Reverse();
				_panelStack = new Stack<GameObject>(tempStack);
			}
			StartCoroutine(CloseMenu(menu));
		}

		// 3. Unpause immediately if the Pause Menu was closed
		GameObject pauseMenuPanel = PauseManager.Instance != null ? PauseManager.Instance.PauseMenuPanel : null;
		if (closedMenu != null && closedMenu == pauseMenuPanel)
			PauseManager.SetPause(false);

		// 4. Broadcast that a specific menu was closed
		if (closedMenu != null)
			EventBus.NotifyMenuClosed(closedMenu);

		// 5. If no menus left, return to gameplay
		if (_panelStack.Count <= 0)
		{
			// CRITICAL FIX: Unlock the player and ensure unpaused BEFORE switching maps
			EventBus.RequestPlayerMovementToggle(true);
			PauseManager.SetPause(false);

			// THIS MUST BE THE ABSOLUTE LAST LINE TO PREVENT UNITY THREAD ABORTS
			StartCoroutine(SwitchActionMap("Player"));
		}
	}

	private IEnumerator CloseMenu(GameObject menu)
	{
		yield return new WaitForEndOfFrame();
		menu.SetActive(false);
	}

	private IEnumerator SwitchActionMap(string mapName)
	{
		yield return new WaitForEndOfFrame();
		PlayerInputManager.Instance.PlayerInput.SwitchCurrentActionMap(mapName);
	}
}
