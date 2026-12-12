using UnityEngine;
using UnityEngine.UI;
#if UNITY_EDITOR
using UnityEditor;
#endif
/// <summary>
/// Handles Main Menu navigation: starting a new game, loading an existing save,
/// toggling the Settings panel, and exiting the application.
/// </summary>
public class MainMenuManager : MonoBehaviour
{
	[Header("References")]
	[SerializeField] private GameObject _mainMenuPanel;
	[SerializeField] private GameObject _settingsPanel;
	[SerializeField] private Button _loadGameButton;

	[Header("Scene Settings")]
	[SerializeField] private string gameSceneName = "Main Scene";

	#region UNITY_LIFECYCLE

	private void Start()
	{
		// 1. Ensure main menu starts visible and settings menu starts hidden
		ShowMainMenuPanel();

		// 2. Disable Load Game button when no save file exists
		RefreshLoadButtonState();
	}

	#endregion

	#region PUBLIC_API

	public void OnNewGameButtonClicked() => TryTransitionToGame(isNewGame: true);

	public void OnLoadButtonClicked()
	{
		if (SaveManager.Instance == null || !SaveManager.Instance.HasSaveFile())
		{
			RefreshLoadButtonState();
			return;
		}

		TryTransitionToGame(isNewGame: false);
	}

	public void OnSettingsButtonClicked()
	{
		if (_mainMenuPanel != null)
			_mainMenuPanel.SetActive(false);

		if (_settingsPanel != null)
			_settingsPanel.SetActive(true);
	}

	public void OnCloseSettingsButtonClicked() => ShowMainMenuPanel();

	public void OnExitButtonClicked()
	{
#if UNITY_EDITOR
		EditorApplication.isPlaying = false;
#endif
		Application.Quit();
	}

	#endregion

	#region HELPERS

	private void ShowMainMenuPanel()
	{
		if (_settingsPanel != null)
			_settingsPanel.SetActive(false);

		if (_mainMenuPanel != null)
			_mainMenuPanel.SetActive(true);
	}

	private void RefreshLoadButtonState()
	{
		if (_loadGameButton == null)
			return;

		bool hasSaveFile = SaveManager.Instance != null && SaveManager.Instance.HasSaveFile();
		_loadGameButton.interactable = hasSaveFile;
	}

	private void TryTransitionToGame(bool isNewGame)
	{
		if (SceneTransitionManager.Instance == null)
			return;

		if (SceneTransitionManager.Instance.IsTransitioning)
			return;

		SceneTransitionManager.Instance.TransitionToGame(gameSceneName, isNewGame);
	}

	#endregion
}
