using System;
using UnityEngine;
using UnityEngine.InputSystem;
#if UNITY_EDITOR
using UnityEditor;
#endif

/// <summary>
/// Manages global pause state, pause-aware gameplay time, and pause menu actions.
/// </summary>
public class PauseManager : MonoBehaviour
{

	private static float _gameplayTime;

	[Header("References")]
	[SerializeField] private GameObject pauseMenuPanel;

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
		IsGamePaused = false;
		_gameplayTime = 0f;
		OnPauseStateChanged = null;
	}

	#region LIFECYCLE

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
		if (!context.performed || pauseMenuPanel == null) return;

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
		if (SaveManager.Instance != null)
			SaveManager.Instance.SaveGame();
	}

	/// <summary>
	/// Loads the saved game state via SaveManager.
	/// </summary>
	public void OnLoadButtonClicked()
	{
		if (SaveManager.Instance != null)
			SaveManager.Instance.LoadGame();
	}

	/// <summary>
	/// Exits play mode in the Editor or quits the built application.
	/// </summary>
	public void OnExitButtonClicked()
	{
#if UNITY_EDITOR
		EditorApplication.isPlaying = false;
#endif
		Application.Quit();
	}

	#endregion
}
