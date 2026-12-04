using System.Collections;
using UnityEngine;
/// <summary>
/// Controls full-screen fade-out and fade-in transitions using a CanvasGroup overlay.
/// </summary>
[RequireComponent(typeof(CanvasGroup))]
public class FadeController : MonoBehaviour
{

	[SerializeField, Min(0f)] private float fadeTime = 0.5f;
	[SerializeField, Range(0f, 0.45f)] private float snapThreshold = 0.10f;

	private CanvasGroup _fadeCanvas;
	private int _fadeVersion;
	public static FadeController Instance { get; private set; }

	private void Awake()
	{
		if (Instance != null && Instance != this)
		{
			Debug.LogWarning("FadeController: Multiple FadeControllers detected. Destroying duplicate.");
			Destroy(gameObject);
			return;
		}
		Instance = this;
		_fadeCanvas = GetComponent<CanvasGroup>();
	}

	private void OnDestroy()
	{
		if (Instance == this)
			Instance = null;
	}

	/// <summary>
	/// Fades the screen overlay to opaque black while blocking UI raycasts.
	/// </summary>
	public IEnumerator FadeOut()
	{
		if (_fadeCanvas == null) yield break;

		int version = ++_fadeVersion;
		_fadeCanvas.blocksRaycasts = true;

		if (fadeTime <= 0f)
		{
			_fadeCanvas.alpha = 1f;
			yield break;
		}

		float targetThreshold = 1f - Mathf.Clamp(snapThreshold, 0f, 0.45f);
		while (_fadeCanvas.alpha < targetThreshold)
		{
			if (_fadeVersion != version) yield break;

			_fadeCanvas.alpha = Mathf.MoveTowards(_fadeCanvas.alpha, 1f, Time.unscaledDeltaTime/fadeTime);
			yield return null;
		}

		if (_fadeVersion == version)
			_fadeCanvas.alpha = 1f;
	}

	/// <summary>
	/// Fades the screen overlay back to transparent and re-enables UI raycasts.
	/// </summary>
	public IEnumerator FadeIn()
	{
		if (_fadeCanvas == null) yield break;

		int version = ++_fadeVersion;

		if (fadeTime <= 0f)
		{
			_fadeCanvas.alpha = 0f;
			_fadeCanvas.blocksRaycasts = false;
			yield break;
		}

		float clampedThreshold = Mathf.Clamp(snapThreshold, 0f, 0.45f);
		while (_fadeCanvas.alpha > clampedThreshold)
		{
			if (_fadeVersion != version) yield break;

			_fadeCanvas.alpha = Mathf.MoveTowards(_fadeCanvas.alpha, 0f, Time.unscaledDeltaTime/fadeTime);
			yield return null;
		}

		if (_fadeVersion == version)
		{
			_fadeCanvas.alpha = 0f;
			_fadeCanvas.blocksRaycasts = false;
		}
	}
}
