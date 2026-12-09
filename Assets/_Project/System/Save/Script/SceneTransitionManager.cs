using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
/// <summary>
/// Coordinates asynchronous scene transition with screen fades and load game hooks.
/// </summary>
public class SceneTransitionManager : MonoBehaviour
{
	public static SceneTransitionManager Instance { get; private set; }

	public bool IsTransitioning { get; private set; }

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void ResetStatics()
	{
		Instance = null;
	}

	#region HELPERS

	private IEnumerator TransitionRoutine(string sceneName, bool applySaveAction, bool isNewGame)
	{
		IsTransitioning = true;

		// 1. Clear pause state just incase
		PauseManager.SetPause(false);

		// 2. Fade the screen to black before unloading the current scene
		if (FadeController.Instance != null)
			yield return FadeController.Instance.FadeOut();

		// 3. Load the destination scene asynchrously
		AsyncOperation asyncLoad = SceneManager.LoadSceneAsync(sceneName);
		if (asyncLoad == null)
		{
			Debug.LogError($"SceneTransitionManager: Failed to load scene {sceneName}");

			if (FadeController.Instance != null)
				yield return FadeController.Instance.FadeIn();

			IsTransitioning = false;
			yield break;
		}

		while (!asyncLoad.isDone)
			yield return null;

		// 4. Wait one frame so all Awake() and Start() methods in the new scene finish
		yield return null;

		// 5. Run new-game or load-game logic
		if (applySaveAction && SaveManager.Instance != null)
		{
			if (isNewGame)
				SaveManager.Instance.NewGame();
			else
				SaveManager.Instance.LoadGame();
		}

		// 6. Fade into the newly loaded scene
		if (FadeController.Instance != null)
			yield return FadeController.Instance.FadeIn();

		IsTransitioning = false;
	}

	#endregion

	#region UNITY_LIFECYCLE

	private void Awake()
	{
		if (Instance != null && Instance != this)
		{
			Destroy(gameObject);
			return;
		}

		Instance = this;
	}

	private void OnDestroy()
	{
		if (Instance == this)
			Instance = null;
	}

	#endregion

	#region PUBLIC_APi

	/// <summary>
	/// Fades out, loads the target scene, initializes a new or loaded save file, and fades back in.
	/// </summary>
	public void TransitionToGame(string sceneName, bool isNewGame)
	{
		// If already transitioning or scene is not valid
		if (IsTransitioning || string.IsNullOrWhiteSpace(sceneName))
			return;

		StartCoroutine(TransitionRoutine(sceneName, applySaveAction: true, isNewGame));
	}

	/// <summary>
	/// Fades out, loads the target scene, and fades back in.
	/// </summary>
	public void TransitionToScene(string sceneName)
	{
		// If already transitioning or scene is not valid
		if (IsTransitioning || string.IsNullOrWhiteSpace(sceneName))
			return;

		StartCoroutine(TransitionRoutine(sceneName, applySaveAction: false, isNewGame: false));
	}

	#endregion
}
