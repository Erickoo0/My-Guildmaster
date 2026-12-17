using DG.Tweening;
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
/// <summary>
/// Manager that executes <see cref="CutsceneSequenceSo"/> assets step-by-step.
/// Coordinates player control locking, HUD fading, world-clock pausing, Cinemachine camera target panning,
/// staged NPC cleanup.
/// </summary>
public class CutsceneManager : MonoBehaviour
{
	[Header("New Game Intro")]
	[SerializeField] private CutsceneSequenceSo _newGameIntroCutscene;

	[Header("HUD Settings")]
	[SerializeField] private CanvasGroup _hudCanvasGroup;
	[SerializeField, Min(0f)] private float _hudFadeDuration = 0.25f;

	private readonly List<NPCController> _heldNpcs = new List<NPCController>();
	private Tween _activeCameraTween;
	private Coroutine _activeCutsceneRoutine;

	private Transform _cameraTarget;
	private Tween _hudFadeTween;

	public static CutsceneManager Instance { get; private set; }
	public static bool IsPlaying { get; private set; }

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void ResetStatics()
	{
		Instance = null;
		IsPlaying = false;
	}

	#region UNITY_LIFECYCLE

	private void Awake()
	{
		if (Instance != null && Instance != this)
		{
			Debug.LogWarning("[CutsceneManager] Multiple CutsceneManagers detected. Destroying duplicate.");
			Destroy(gameObject);
			return;
		}

		Instance = this;

		// Create a dedicated lightweight world anchor used by Cinemachine during camera pan steps
		GameObject targetObj = new GameObject("CutsceneCameraTarget");
		targetObj.transform.SetParent(transform, false);
		_cameraTarget = targetObj.transform;
	}

	private void OnEnable()
	{
		SceneTransitionManager.OnNewGameReadyBeforeFadeIn += HandleNewGameBeforeFadeIn;
	}

	private void OnDisable()
	{
		SceneTransitionManager.OnNewGameReadyBeforeFadeIn -= HandleNewGameBeforeFadeIn;
	}

	private void OnDestroy()
	{
		KillCameraTween();
		KillHudTween();
		ReleaseAllHeldNpcs();

		if (Instance == this)
		{
			if (IsPlaying)
				WorldTime.SetTimePaused(false);

			IsPlaying = false;
			Instance = null;
		}
	}

	#endregion

	#region PUBLIC_API

	/// <summary>
	/// Plays <paramref name="sequence"/> sequentially if no other cutscene is currently active.
	/// Returns true if playback started cleanly.
	/// </summary>
	public bool PlayCutscene(CutsceneSequenceSo sequence, bool startedBehindBlackScreen = false, Action onCompleted = null)
	{
		if (sequence == null || sequence.CutsceneStepsList == null || sequence.CutsceneStepsList.Count == 0)
		{
			Debug.LogWarning("CutsceneManager: Attempted to play a null or empty CutsceneSequenceSo.");
			return false;
		}

		if (IsPlaying)
		{
			Debug.LogWarning($"CutsceneManager: Cannot start '{sequence.CutsceneName}' while another cutscene is active.");
			return false;
		}

		_activeCutsceneRoutine = StartCoroutine(PlayCutsceneRoutine(sequence, startedBehindBlackScreen, onCompleted));
		return true;
	}

	/// <summary>
	/// Tracks an NPC staged via <see cref="NPCController.TeleportToPOI"/> so its hold is automatically released when cutscene ends.
	/// </summary>
	public void RegisterHeldNpc(NPCController npc)
	{
		if (npc == null || _heldNpcs.Contains(npc))
			return;

		_heldNpcs.Add(npc);
	}

	/// <summary>
	/// Smoothly tweens the cutscene camera anchor to <paramref name="targetPosition"/>.
	/// </summary>
	public Tween MoveCameraTarget(Vector3 targetPosition, float duration, Ease ease)
	{
		KillCameraTween();

		Vector3 clampedTarget = new Vector3(targetPosition.x, targetPosition.y, 0f);
		if (_cameraTarget == null)
			return null;

		// If there is no duration, simply move the camera instantly
		if (duration <= 0f)
		{
			_cameraTarget.position = clampedTarget;
			return null;
		}

		_activeCameraTween = _cameraTarget.DOMove(clampedTarget, duration).SetEase(ease);
		return _activeCameraTween;
	}

	/// <summary>
	/// Cancels any active camera pan tween immediately.
	/// </summary>
	public void KillCameraTween()
	{
		if (_activeCameraTween != null && _activeCameraTween.IsActive())
			_activeCameraTween.Kill();

		_activeCameraTween = null;
	}

	#endregion

	#region PLAYBACK_FLOW

	private bool HandleNewGameBeforeFadeIn()
	{
		if (_newGameIntroCutscene == null || IsPlaying)
			return false;

		return PlayCutscene(_newGameIntroCutscene, startedBehindBlackScreen: true);
	}

	private IEnumerator PlayCutsceneRoutine(CutsceneSequenceSo sequence, bool startedBehindBlackScreen, Action onCompleted)
	{
		// 1. Mark cutscene active BEFORE closing menus so UIManager does not restore Player Input or movement and clears npc list
		IsPlaying = true;
		_heldNpcs.Clear();
		EventBus.RequestCloseAllMenus();

		// 2. Resolves player controller and lock player into cutscene state with locked input
		ControllerPlayer player = FindPlayerController();
		LockPlayerControls(player);

		// 3. Optionally pause the WorldTime and hides the HUD
		if (sequence.PauseWorldTime)
			WorldTime.SetTimePaused(true);

		if (sequence.HideHud)
			SetHudVisible(false, instant: startedBehindBlackScreen);

		// 4. Execute each CutsceneStep
		CutsceneContext context = new CutsceneContext(this, player, _cameraTarget);
		IReadOnlyList<CutsceneStep> cutsceneStepsList = sequence.CutsceneStepsList;

		for (int i = 0; i < cutsceneStepsList.Count; i++)
		{
			CutsceneStep cutsceneStep = cutsceneStepsList[i];
			if (cutsceneStep == null)
				continue;

			yield return cutsceneStep.Execute(context);
		}

		// 5. Restore camera target if any step redirected Cinemachine away from the player
		KillCameraTween();
		if (context.IsCameraRedirected && CameraManager.Instance != null)
		{
			CameraManager.Instance.ResetFollowTargetToPlayer();
			context.IsCameraRedirected = false;
		}

		// 6. Set optional completion GameFlag BEFORE releasing held NPCs so overrides evaluate new flag immediately
		if (sequence.CompletionFlag != null && GameFlagManager.Instance != null)
			GameFlagManager.Instance.SetGameFlag(sequence.CompletionFlag, sequence.CompletionFlagSetState);

		// 7. Release any NPCs staged during the cutscene so they resume schedules or newly unlocked overrides
		ReleaseAllHeldNpcs();

		// 8. Resume world clock and fade HUD back in
		if (sequence.PauseWorldTime)
			WorldTime.SetTimePaused(false);

		if (sequence.HideHud)
			SetHudVisible(true, instant: false);

		// 9. Restore player controls, clear active flag, and notify caller
		UnlockPlayerControls(player);
		_activeCutsceneRoutine = null;
		IsPlaying = false;

		onCompleted?.Invoke();

	}

	#endregion

	#region HELPERS

	private ControllerPlayer FindPlayerController()
	{
		GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
		return playerObj != null ? playerObj.GetComponent<ControllerPlayer>() : null;
	}

	private void LockPlayerControls(ControllerPlayer player)
	{
		if (player != null)
			player.EnterCutsceneMode();

		if (PlayerInputManager.Instance != null && PlayerInputManager.Instance.PlayerInput != null)
			PlayerInputManager.Instance.PlayerInput.SwitchCurrentActionMap("UI");
	}

	private void UnlockPlayerControls(ControllerPlayer player)
	{
		if (player != null)
			player.ExitCutsceneMode();

		if (PlayerInputManager.Instance != null && PlayerInputManager.Instance.PlayerInput != null)
			PlayerInputManager.Instance.PlayerInput.SwitchCurrentActionMap("Player");
	}

	private void SetHudVisible(bool visible, bool instant)
	{
		if (_hudCanvasGroup == null)
			return;

		KillHudTween();

		float targetAlpha = visible ? 1f : 0f;
		_hudCanvasGroup.interactable = visible;
		_hudCanvasGroup.blocksRaycasts = visible;

		if (instant || _hudFadeDuration <= 0f)
		{
			_hudCanvasGroup.alpha = targetAlpha;
			return;
		}

		_hudFadeTween = _hudCanvasGroup.DOFade(targetAlpha, _hudFadeDuration).SetUpdate(true);
	}

	private void KillHudTween()
	{
		if (_hudFadeTween != null && _hudFadeTween.IsActive())
			_hudFadeTween.Kill();

		_hudFadeTween = null;
	}

	private void ReleaseAllHeldNpcs()
	{
		for (int i = 0; i < _heldNpcs.Count; i++)
		{
			if (_heldNpcs[i] != null)
				_heldNpcs[i].ReleaseCutsceneHold();
		}

		_heldNpcs.Clear();
	}

	#endregion
}
