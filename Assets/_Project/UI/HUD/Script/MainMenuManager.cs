using UnityEditor;
using UnityEngine;
/// <summary>
/// Handles main menu button actions for starting a new game, loading a save, or exiting the application.
/// </summary>
public class MainMenuManager : MonoBehaviour
{
	[SerializeField] private GameObject mainMenuPanel;
	[SerializeField] private string gameSceneName = "Main Scene";

	private bool _isTransitioning;

	private void OnEnable()
	{
		_isTransitioning = false;
	}

	public void OnNewGameButtonClicked() => TryTransitionScene(true);

	public void OnLoadButtonClicked() => TryTransitionScene(false);

	public void OnExitButtonClicked()
	{
#if UNITY_EDITOR
		EditorApplication.isPlaying = false;
#endif
		Application.Quit();
	}

	private void TryTransitionScene(bool isNewGame)
	{
		if (_isTransitioning) return;

		if (SaveManager.Instance == null)
		{
			Debug.LogWarning("MainMenuManager: SaveManager.Instance is null; cannot transition scene.");
			return;
		}

		_isTransitioning = true;
		SaveManager.Instance.TransitionScene(gameSceneName, isNewGame);
	}
}
