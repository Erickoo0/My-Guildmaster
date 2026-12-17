using System;
using UnityEngine;
using UnityEngine.InputSystem;
/// <summary>
/// Manages global pause state, pause-aware gameplay time, and pause menu actions.
/// </summary>
public class PauseManager : MonoBehaviour
{
	private static float _gameplayTime;

	[Header("References")]
	[SerializeField] private GameObject pauseMenuPanel;
	[SerializeField] private UIFeedbackButton _loadGameButton;
	[SerializeField] private UIFeedbackButton _saveGameButton;
	[SerializeField] private UIFeedbackButton _exitGameButton;

	[Header("Scene Settings")]
	[SerializeField] private string mainMenuSceneName = "Main Menu";
	[SerializeField] private string gameSceneName = "Main Scene";

	public static PauseManager Instance { get; private set; }
	public static bool IsGamePaused { get; private set; }

	/// <summary>
	/// Elapsed gameplay time in seconds that stops advancing while IsGamePaused is true.
	/// Falls back to Time.time if no PauseManager exists in the scene.
	/// </summary>
	public static float GameplayTime => Instance != null ? _gameplayTime : Time.time;

	public GameObject PauseMenuPanel => pauseMenuPanel;
	/// <summary>
	/// Fired whenever IsGamePaused changes so AI pathfinding and animations can freeze/resume immediately.
	/// </summary>
	public static event Action<bool> OnPauseStateChanged;

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void ResetStatics()
	{
		Instance = null;
		IsGamePaused = false;
		_gameplayTime = 0f;
		OnPauseStateChanged = null;
	}

	#region UNITY_LIFECYCLE

	private void Awake()
	{
		if (Instance != null && Instance != this)
		{
			Debug.LogWarning("[PauseManager] Multiple PauseManagers detected. Destroying duplicate.");
			Destroy(gameObject);
			return;
		}

		Instance = this;
		IsGamePaused = false;
		_gameplayTime = Time.time;
	}

	private void Update()
	{
		if (!IsGamePaused)
			_gameplayTime += Time.deltaTime;
	}

	private void OnDestroy()
	{
		if (Instance == this)
		{
			Instance = null;
			SetPause(false);
		}
	}

	#endregion

	#region PAUSE_CONTROL

	/// <summary>
	/// Sets the global pause state used by world simulation, entities, and combat timers.
	/// </summary>
	public static void SetPause(bool pause)
	{
		if (IsGamePaused == pause) return;

		IsGamePaused = pause;
		OnPauseStateChanged?.Invoke(IsGamePaused);
	}

	/// <summary>
	/// Opens or closes the pause menu panel in response to player input.
	/// </summary>
	public void TogglePauseMenu(InputAction.CallbackContext context)
	{
		if (!context.performed || pauseMenuPanel == null)
			return;

		if (CutsceneManager.IsPlaying)
			return;

		if (!pauseMenuPanel.activeSelf)
			EventBus.RequestOpenMenu(pauseMenuPanel);
		else
			EventBus.RequestCloseMenu(pauseMenuPanel);
	}

	#endregion

	#region MENU_ACTIONS

	/// <summary>
	/// Saves the current game state via SaveManager.
	/// </summary>
	public void OnSaveButtonClicked()
	{
		if (SaveManager.Instance == null)
			return;

		// 1. Ignore clicks during scene transitions
		if (SceneTransitionManager.Instance != null && SceneTransitionManager.Instance.IsTransitioning)
			return;

		// 2. Block saving while inside an active dungeon
		if (DungeonController.Instance != null && DungeonController.Instance.IsDungeonActive)
		{
			Debug.LogWarning("PauseManager: Cannot save game while in an active dungeon.");
			if (_saveGameButton != null)
				_saveGameButton.PlayErrorShake();
			return;
		}

		// 3. Write save data to disk
		SaveManager.Instance.SaveGame();

		if (_saveGameButton != null)
			_saveGameButton.PlaySuccessPunch();

	}

	/// <summary>
	/// Loads the saved game state via SaveManager.
	/// </summary>
	public void OnLoadButtonClicked()
	{
		// 1. Verify save files exist
		if (SaveManager.Instance == null || !SaveManager.Instance.HasSaveFile())
		{
			if (_loadGameButton != null)
				_loadGameButton.PlayErrorBurst();
			return;
		}

		// 2. block if transitioning
		if (SceneTransitionManager.Instance == null || SceneTransitionManager.Instance.IsTransitioning)
			return;

		// 3. Transition to last saved file.
		SceneTransitionManager.Instance.TransitionToGame(gameSceneName, isNewGame: false);

		if (_loadGameButton != null)
			_loadGameButton.PlaySuccessPunch();

		// 4. Close the pause menu
		if (pauseMenuPanel != null && pauseMenuPanel.activeSelf)
			EventBus.RequestCloseMenu(pauseMenuPanel);
	}

	/// <summary>
	/// Returns to the main menu
	/// </summary>
	public void OnExitButtonClicked()
	{
		if (SceneTransitionManager.Instance == null || SceneTransitionManager.Instance.IsTransitioning)
			return;

		// 1. Close the pause menu and clear pause state
		EventBus.RequestCloseMenu(pauseMenuPanel);
		SetPause(false);

		if (_exitGameButton != null)
			_exitGameButton.PlaySuccessPunch();

		// 2. Transition back to main menu
		SceneTransitionManager.Instance.TransitionToScene(mainMenuSceneName);
	}

	#endregion
}
