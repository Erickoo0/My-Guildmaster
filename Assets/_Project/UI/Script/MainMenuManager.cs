using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

/// <summary>
/// Handles main menu button actions for starting a new game, loading a save, or exiting the application.
/// </summary>
public class MainMenuManager : MonoBehaviour
{
	[Header("References")]
	[SerializeField] private GameObject mainMenuPanel;

	[Header("Scene Settings")]
	[SerializeField] private string gameSceneName = "Main Scene";

	private bool _isTransitioning;

	private void OnEnable()
	{
		_isTransitioning = false;
	}

	/// <summary>
	/// Transitions into the game scene as a fresh save.
	/// </summary>
	public void OnNewGameButtonClicked() => TryTransitionScene(true);

	/// <summary>
	/// Transitions into the game scene and loads the existing save.
	/// </summary>
	public void OnLoadButtonClicked() => TryTransitionScene(false);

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

	private void TryTransitionScene(bool isNewGame)
	{
		if (_isTransitioning)
			return;

		if (SaveManager.Instance == null)
		{
			Debug.LogWarning("MainMenuManager: SaveManager.Instance is null; cannot transition scene.");
			return;
		}

		_isTransitioning = true;
		//SaveManager.Instance.TransitionScene(gameSceneName, isNewGame);
	}
}
