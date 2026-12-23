using System.Collections;
using UnityEngine;
/// <summary>
/// Provides brief, micro hit-stop freezes on heavy combat impacts without interfering with <see cref="PauseManager"/>.
/// Clamps maximum freeze duration and applies a short cooldown so AoE multi-hits never cause stutter.
/// </summary>
public class HitstopManager : MonoBehaviour
{
	[Header("Hit-Stop Safety Limits")]
	[Tooltip("Hard upper cap on any single hit-stop freeze so AoE hits stay responsive.")]
	[SerializeField, Range(0.01f, 0.1f)] private float _maxHitstopDuration = 0.06f;

	[SerializeField, Min(0f)] private float _cooldownBetweenHitstops = 0.12f;

	private Coroutine _activeRoutine;
	private float _hitstopEndRealTime;
	private bool _isHitstop;
	private float _nextAllowedRealTime;
	private float _savedTimeScale = 1f;

	public static HitstopManager Instance { get; private set; }

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void ResetStatics()
	{
		Instance = null;
	}

	#region PUBLIC_API

	/// <summary>
	/// Triggers short freeze for heavy combat impacts.
	/// </summary>
	public void TriggerHitstop(float duration)
	{
		// 1. Ignore invalid requests
		if (duration <= 0f || PauseManager.IsGamePaused)
			return;

		float safeDuration = Mathf.Min(duration, _maxHitstopDuration);
		float now = Time.unscaledTime;

		// 2. If already mid hit stop, keep the longer end time without stacking
		if (_isHitstop)
		{
			float candidateEnd = now + safeDuration;
			if (candidateEnd > _hitstopEndRealTime)
				_hitstopEndRealTime = candidateEnd;
			return;
		}

		// 3. Enforce cooldown between seperate hit stops so rapid impacts feel smooth
		if (now < _nextAllowedRealTime)
			return;

		// 4. Start hit stop coroutine
		_savedTimeScale = Time.timeScale > 0f ? Time.timeScale : 1f;
		_hitstopEndRealTime = now + safeDuration;
		_activeRoutine = StartCoroutine(HitStopRoutine());
	}

	#endregion

	#region UNITY_LIFECYCLE

	private void Awake()
	{
		if (Instance != null && Instance != this)
		{
			Debug.LogWarning("[HitStopManager] Multiple HitStopManagers detected. Destroying duplicate.");
			Destroy(gameObject);
			return;
		}

		Instance = this;
	}

	private void OnEnable()
	{
		PauseManager.OnPauseStateChanged += HandlePauseStateChanged;
	}

	private void OnDisable()
	{
		PauseManager.OnPauseStateChanged -= HandlePauseStateChanged;
		RestoreTimeScaleImmediately();
	}

	private void OnDestroy()
	{
		RestoreTimeScaleImmediately();

		if (Instance == this)
			Instance = null;
	}

	#endregion

	#region HELPERS

	private IEnumerator HitStopRoutine()
	{
		_isHitstop = true;
		Time.timeScale = 0f;

		// Wait in real time until target timeStamp passes or the game enters pause
		while (Time.unscaledTime < _hitstopEndRealTime && !PauseManager.IsGamePaused)
			yield return null;

		RestoreTimeScaleImmediately();
		_nextAllowedRealTime = Time.unscaledTime + _cooldownBetweenHitstops;
	}

	private void HandlePauseStateChanged(bool isPaused)
	{
		if (isPaused && _isHitstop)
			RestoreTimeScaleImmediately();
	}

	private void RestoreTimeScaleImmediately()
	{
		if (_activeRoutine != null)
		{
			StopCoroutine(_activeRoutine);
			_activeRoutine = null;
		}
		if (_isHitstop)
		{
			Time.timeScale = _savedTimeScale > 0f ? _savedTimeScale : 1f;
			_isHitstop = false;
		}
	}

	#endregion
}
