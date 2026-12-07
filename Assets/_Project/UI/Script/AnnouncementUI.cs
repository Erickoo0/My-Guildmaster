using System.Collections;
using TMPro;
using UnityEngine;
/// <summary>
/// Generic HUD banner controller that listens for global announcement requests via <see cref="EventBus"/>
/// and fades announcement text in and out while respecting <see cref="PauseManager.IsGamePaused"/>.
/// Attach this component to an always-active UI object (not to the text object that gets toggled off).
/// </summary>
public class AnnouncementUI : MonoBehaviour
{
	[Header("References")]
	[SerializeField] private TextMeshProUGUI _announcementText;
	[SerializeField] private CanvasGroup _announcementCanvasGroup;

	[Header("Timing")]
	[SerializeField, Min(0f)] private float _fadeDuration = 2f;
	[SerializeField, Min(0f)] private float _holdDuration = 1f;

	private Coroutine _announcementRoutine;

	#region LIFECYCLE

	private void Awake()
	{
		ResetVisuals();
	}

	private void OnEnable()
	{
		EventBus.OnAnnouncementRequested += ShowAnnouncement;
		EventBus.OnAnnouncementClearRequested += ClearAnnouncement;
	}

	private void OnDisable()
	{
		EventBus.OnAnnouncementRequested -= ShowAnnouncement;
		EventBus.OnAnnouncementClearRequested -= ClearAnnouncement;

		StopCurrentAnnouncement();
	}

	#endregion

	#region PUBLIC_API

	/// <summary>
	/// Displays <paramref name="message"/> with a fade-in, hold, and fade-out sequence, replacing any active banner.
	/// </summary>
	public void ShowAnnouncement(string message)
	{
		if (string.IsNullOrWhiteSpace(message) || _announcementText == null)
			return;

		// 1. Cancel any announcement already in progress so coroutines never overlap
		StopCurrentAnnouncement();

		// 2. Activate visuals and begin the fade routine
		_announcementText.gameObject.SetActive(true);
		_announcementRoutine = StartCoroutine(ShowAnnouncementRoutine(message));
	}

	/// <summary>
	/// Immediately cancels any active announcement and hides the banner.
	/// </summary>
	public void ClearAnnouncement()
	{
		StopCurrentAnnouncement();
		ResetVisuals();
	}

	#endregion

	#region HELPERS

	private void StopCurrentAnnouncement()
	{
		if (_announcementRoutine != null)
		{
			StopCoroutine(_announcementRoutine);
			_announcementRoutine = null;
		}
	}

	private void ResetVisuals()
	{
		if (_announcementText != null)
		{
			_announcementText.text = string.Empty;
			_announcementText.gameObject.SetActive(false);
		}

		if (_announcementCanvasGroup != null)
			_announcementCanvasGroup.alpha = 0f;
	}

	private IEnumerator ShowAnnouncementRoutine(string message)
	{
		_announcementText.text = message;

		// 1. Fade in
		yield return FadeCanvasGroup(0f, 1f, _fadeDuration);

		// 2. Hold at full visibility while unpaused
		float holdElapsed = 0f;
		while (holdElapsed < _holdDuration)
		{
			if (!PauseManager.IsGamePaused)
				holdElapsed += Time.deltaTime;

			yield return null;
		}

		// 3. Fade out
		yield return FadeCanvasGroup(1f, 0f, _fadeDuration);

		// 4. Clean up banner state
		_announcementRoutine = null;
		ResetVisuals();
	}

	private IEnumerator FadeCanvasGroup(float startAlpha, float endAlpha, float duration)
	{
		if (_announcementCanvasGroup == null)
			yield break;

		if (duration <= 0f)
		{
			_announcementCanvasGroup.alpha = endAlpha;
			yield break;
		}

		_announcementCanvasGroup.alpha = startAlpha;

		float elapsed = 0f;
		while (elapsed < duration)
		{
			if (!PauseManager.IsGamePaused)
			{
				elapsed += Time.deltaTime;
				_announcementCanvasGroup.alpha = Mathf.Lerp(startAlpha, endAlpha, Mathf.Clamp01(elapsed/duration));
			}

			yield return null;
		}

		_announcementCanvasGroup.alpha = endAlpha;
	}

	#endregion
}
