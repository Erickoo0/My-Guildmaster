using System.Collections;
using UnityEngine;
/// <summary>
/// Controls full-screen fade-out and fade-in transitions,
/// with optional per-call duration overrides and instant black/clear helpers for cutscenes.
/// </summary>
[RequireComponent(typeof(CanvasGroup))]
public class FadeController : MonoBehaviour
{
	[Header("References")]
	[SerializeField] private CanvasGroup _fadeCanvas;

	[Header("Fade Settings")]
	[SerializeField, Min(0f)] private float fadeTime = 0.5f;
	[SerializeField, Range(0f, 0.45f)] private float snapThreshold = 0.10f;

	private int _fadeVersion;

	public static FadeController Instance { get; private set; }

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void ResetStatics() => Instance = null;

	#region UNITY_LIFECYCLE

	private void Awake()
	{
		if (Instance != null && Instance != this)
		{
			Debug.LogWarning("FadeController: Multiple FadeControllers detected. Destroying duplicate.");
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

	#region PUBLIC_API

	/// <summary>
	/// Fades the screen overlay to opaque black while blocking UI raycasts.
	/// </summary>
	public IEnumerator FadeOut(float durationOverride = -1f)
	{
		if (_fadeCanvas == null)
			yield break;

		// 1. Advance the fade version and block input immediately
		int version = ++_fadeVersion;
		_fadeCanvas.blocksRaycasts = true;

		// 2. Get the fade duration
		float duration = durationOverride >= 0f ? durationOverride : fadeTime;
		if (duration <= 0f)
		{
			_fadeCanvas.alpha = 1f;
			yield break;
		}

		// 3. Interpolate alpha toward opaque using unscaled time
		float targetThreshold = 1f - Mathf.Clamp(snapThreshold, 0f, 0.45f);
		while (_fadeCanvas.alpha < targetThreshold)
		{
			if (_fadeVersion != version)
				yield break;

			_fadeCanvas.alpha = Mathf.MoveTowards(_fadeCanvas.alpha, 1f, Time.unscaledDeltaTime/duration);
			yield return null;
		}

		// 4. Snap to full opacity if no newer fade superseded this one
		if (_fadeVersion == version)
			_fadeCanvas.alpha = 1f;
	}

	/// <summary>
	/// Fades the screen overlay back to transparent and re-enables UI raycasts.
	/// </summary>
	public IEnumerator FadeIn(float durationOverride = -1f)
	{
		if (_fadeCanvas == null)
			yield break;

		// 1. Advance the fade version and handle instant fade-in
		int version = ++_fadeVersion;

		// 2. Get the fade duration and handle instant clear
		float duration = durationOverride >= 0f ? durationOverride : fadeTime;
		if (duration <= 0f)
		{
			_fadeCanvas.alpha = 0f;
			_fadeCanvas.blocksRaycasts = false;
			yield break;
		}

		// 3. Interpolate alpha toward transparent using unscaled time
		float clampedThreshold = Mathf.Clamp(snapThreshold, 0f, 0.45f);
		while (_fadeCanvas.alpha > clampedThreshold)
		{
			if (_fadeVersion != version)
				yield break;

			_fadeCanvas.alpha = Mathf.MoveTowards(_fadeCanvas.alpha, 0f, Time.unscaledDeltaTime/duration);
			yield return null;
		}

		// 4. Snap to full transparency and restore raycasts if still the active fade
		if (_fadeVersion == version)
		{
			_fadeCanvas.alpha = 0f;
			_fadeCanvas.blocksRaycasts = false;
		}
	}

	public void SetBlackInstant()
	{
		if (_fadeCanvas == null)
			return;

		_fadeVersion++;
		_fadeCanvas.alpha = 1f;
		_fadeCanvas.blocksRaycasts = true;
	}

	public void SetClearInstant()
	{
		if (_fadeCanvas == null)
			return;

		_fadeVersion++;
		_fadeCanvas.alpha = 0f;
		_fadeCanvas.blocksRaycasts = false;
	}

	#endregion
}
