using DG.Tweening;
using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
/// <summary>
/// Displays a single stacked corner notification toast spawned by <see cref"AnnouncementUI"/>.
/// </summary>
[RequireComponent(typeof(CanvasGroup))]
public class NotificationToastUI : MonoBehaviour
{
	[Header("References")]
	[SerializeField] private Image _backgroundImage;
	[SerializeField] private Image _iconImage;
	[SerializeField] private TextMeshProUGUI _titleText;
	[SerializeField] private TextMeshProUGUI _messageText;

	private CanvasGroup _canvasGroup;
	private Action<NotificationToastUI> _onCompleted;
	private Coroutine _toastRoutine;

	#region PUBLIC_API

	/// <summary>
	/// Populaters the toast from <paramref name="request"/> abd <paramref name="style"/>, plays a fade tween sequence.
	/// Invokes <paramref name="onCompleted"/> when finished.
	/// </summary>
	public void PlayToast(AnnouncementRequest request, AnnouncementStyleSo style, Action<NotificationToastUI> onCompleted)
	{
		StopVisuals();
		_onCompleted = onCompleted;

		// 1. Apply text, icon, and background styling
		ApplyVisuals(request, style);

		// 2. Play optional sound cue
		if (style != null && style.SoundCue != null && AudioManager.Instance != null)
			AudioManager.Instance.PlaySfx(style.SoundCue);

		// 3. Run tween
		_toastRoutine = StartCoroutine(FadeRoutine(style));
	}

	#endregion

	#region UNITY_LIFECYCLE

	private void Awake()
	{
		_canvasGroup = GetComponent<CanvasGroup>();
	}

	private void OnDisable() => StopVisuals();
	private void OnDestroy() => StopVisuals();

	#endregion

	#region HELPERS

	private void ApplyVisuals(AnnouncementRequest request, AnnouncementStyleSo style)
	{
		if (_titleText != null)
		{
			bool hasTitle = !string.IsNullOrWhiteSpace(request.Title);
			_titleText.gameObject.SetActive(hasTitle);
			_titleText.text = hasTitle ? request.Title : string.Empty;

			if (style != null)
			{
				_titleText.color = style.TitleColor;
				_titleText.fontSize = style.TitleFontSize;
			}
		}

		if (_messageText != null)
		{
			bool hasMessage = !string.IsNullOrWhiteSpace(request.Message);
			_messageText.gameObject.SetActive(hasMessage);
			_messageText.text = hasMessage ? request.Message : string.Empty;

			if (style != null)
			{
				_messageText.color = style.MessageColor;
				_messageText.fontSize = style.MessageFontSize;
			}
		}

		if (_iconImage != null)
		{
			_iconImage.sprite = request.Icon;
			_iconImage.gameObject.SetActive(request.Icon != null);
		}

		if (_backgroundImage != null && style != null)
		{
			if (style.BackgroundSprite != null)
				_backgroundImage.sprite = style.BackgroundSprite;

			_backgroundImage.color = style.BackgroundTint;
		}
	}

	private IEnumerator FadeRoutine(AnnouncementStyleSo style)
	{
		float fadeDuration = style != null ? style.FadeDuration : 0.3f;
		float holdDuration = style != null ? style.HoldDuration : 2.5f;

		// 1. Fade in
		yield return FadeTo(0f, 1f, fadeDuration);

		float elapsed = 0f;
		while (elapsed < holdDuration)
		{
			if (!PauseManager.IsGamePaused)
				elapsed += Time.deltaTime;
			yield return null;
		}

		// 2. Fade out
		yield return FadeTo(1f, 0f, fadeDuration);

		// 4. Notify AnnouncementUI so this toast is destroyed and queued toasts can spawn
		_toastRoutine = null;
		Action<NotificationToastUI> callback = _onCompleted;
		_onCompleted = null;
		callback?.Invoke(this);
	}

	private IEnumerator FadeTo(float startAlpha, float endAlpha, float duration)
	{
		if (_canvasGroup == null)
			yield break;

		_canvasGroup.DOKill();
		_canvasGroup.alpha = startAlpha;

		if (duration <= 0f)
		{
			_canvasGroup.alpha = endAlpha;
			yield break;
		}

		Tween fadeTween = _canvasGroup.DOFade(endAlpha, duration).SetEase(Ease.OutQuad).SetLink(gameObject);
		yield return fadeTween.WaitForCompletion();
	}

	private void StopVisuals()
	{
		if (_toastRoutine != null)
		{
			StopCoroutine(_toastRoutine);
			_toastRoutine = null;
		}

		if (_canvasGroup != null)
			_canvasGroup.DOKill();
	}

	#endregion
}
