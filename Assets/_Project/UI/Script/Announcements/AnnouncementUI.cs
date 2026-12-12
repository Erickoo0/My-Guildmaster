using DG.Tweening;
using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
/// <summary>
/// Generic HUD banner controller that listens for global announcement requests via <see cref="EventBus"/>
/// </summary>
public class AnnouncementUI : MonoBehaviour
{

	[Header("Banner Panel References")]
	[SerializeField] private GameObject _bannerPanel;
	[SerializeField] private Image _bannerBackground;
	[SerializeField] private Image _bannerIcon;
	[SerializeField] private TextMeshProUGUI _bannerTitleText;
	[SerializeField] private TextMeshProUGUI _bannerMessageText;

	[Header("Toast Panel References")]
	[SerializeField] private Transform _toastContainer;
	[SerializeField] private NotificationToastUI _toastPrefab;
	[SerializeField, Min(1)] private int _maxVisibleToasts = 4;

	[Header("Style Presets")]
	[SerializeField] private AnnouncementStyleSo _fallbackBannerStyle;
	[SerializeField] private AnnouncementStyleSo _fallbacktoastyle;
	[SerializeField] private List<PresetStyleBinding> _presetStyles = new List<PresetStyleBinding>();

	[Header("Fallback Timing (Used If No Style Asset Is Assigned)")]
	[SerializeField, Min(0f)] private float _defaultFadeDuration = 0.4f;
	[SerializeField, Min(0f)] private float _defaultHoldDuration = 1.5f;
	private readonly List<NotificationToastUI> _activeToasts = new List<NotificationToastUI>();

	private readonly Queue<AnnouncementRequest> _bannerQueue = new Queue<AnnouncementRequest>();
	private readonly Dictionary<AnnouncementPreset, AnnouncementStyleSo> _presetLookup = new Dictionary<AnnouncementPreset, AnnouncementStyleSo>();
	private readonly Queue<AnnouncementRequest> _toastQueue = new Queue<AnnouncementRequest>();

	private CanvasGroup _bannerCanvasGroup;
	private Coroutine _bannerRoutine;
	private Sprite _defaultBannerBackgroundSprite;
	[Serializable]
	private struct PresetStyleBinding
	{
		public AnnouncementPreset Preset;
		public AnnouncementStyleSo Style;
	}

	#region UNITY_LIFECYCLE

	private void Awake()
	{
		if (_bannerPanel != null)
			_bannerCanvasGroup = _bannerPanel.GetComponent<CanvasGroup>();

		if (_bannerBackground != null)
			_defaultBannerBackgroundSprite = _bannerBackground.sprite;

		RebuildPresetLookup();
		ResetBannerVisuals();
	}

	private void OnEnable()
	{
		EventBus.OnAnnouncementRequested += ShowAnnouncement;
		EventBus.OnAnnouncementClearRequested += ClearBanner;
	}

	private void OnDisable()
	{
		EventBus.OnAnnouncementRequested -= ShowAnnouncement;
		EventBus.OnAnnouncementClearRequested -= ClearBanner;

		ClearBanner();
		ClearToasts();
	}

	#endregion

	#region PUBLIC_API

	/// <summary>
	/// Displays <paramref name="message"/> with a fade-in, hold, and fade-out sequence, replacing any active banner.
	/// </summary>
	public void ShowAnnouncement(AnnouncementRequest request)
	{
		if (!request.HasContent)
			return;

		AnnouncementStyleSo style = ResolveStyle(request);
		AnnouncementChannel channel = style != null ? style.Channel : ResolveDefaultChannel(request.Preset);

		if (channel == AnnouncementChannel.NotificationToast)
			EnqueueToast(request);
		else
			EnqueueBanner(request);
	}

	/// <summary>
	/// Immediately cancels the active banner, clears queued banners, and hides the banner panel.
	/// </summary>
	public void ClearBanner()
	{
		_bannerQueue.Clear();
		StopCurrentBanner();
		ResetBannerVisuals();
	}

	public void ClearToasts()
	{
		_toastQueue.Clear();

		for (int i = 0; i < _activeToasts.Count; i++)
		{
			if (_activeToasts[i] != null)
				Destroy(_activeToasts[i].gameObject);
		}

		_activeToasts.Clear();
	}

	#endregion

	#region BANNER_CHANNEL

	private void EnqueueBanner(AnnouncementRequest request)
	{
		if (_bannerPanel == null)
			return;

		// 1. Interupting banners replace any active banners immediately
		if (request.InterruptCurrent)
		{
			StopCurrentBanner();
			_bannerQueue.Clear();
			StartBanner(request);
			return;
		}

		// 2. Otherwise, queue banner
		if (_bannerRoutine == null)
			StartBanner(request);
		else
			_bannerQueue.Enqueue(request);
	}

	private void StartBanner(AnnouncementRequest request)
	{
		AnnouncementStyleSo style = ResolveStyle(request) ?? _fallbackBannerStyle;
		_bannerPanel.SetActive(true);
		_bannerRoutine = StartCoroutine(ShowBannerRoutine(request, style));
	}

	private IEnumerator ShowBannerRoutine(AnnouncementRequest request, AnnouncementStyleSo style)
	{
		// 1. Populate banner visuals and play optional sound cue
		ApplyBannerVisuals(request, style);

		if (style != null && style.SoundCue != null && AudioManager.Instance != null)
			AudioManager.Instance.PlaySfx(style.SoundCue);

		float fadeDuration = style != null ? style.FadeDuration : _defaultFadeDuration;
		float holdDuration = style != null ? style.HoldDuration : _defaultHoldDuration;

		// 2. Fade in
		yield return FadeBanner(0f, 1f, fadeDuration);

		// 3. Hold while unpaused
		float elapsed = 0f;
		while (elapsed < holdDuration)
		{
			if (!PauseManager.IsGamePaused)
				elapsed += Time.deltaTime;
			yield return null;
		}

		// 4. Fade in
		yield return FadeBanner(1f, 0f, fadeDuration);

		// 5. Show next enqueued banner
		_bannerRoutine = null;
		if (_bannerQueue.Count > 0)
			StartBanner(_bannerQueue.Dequeue());
		else
			ResetBannerVisuals();
	}

	private void ApplyBannerVisuals(AnnouncementRequest request, AnnouncementStyleSo style)
	{
		if (_bannerTitleText != null)
		{
			bool hasTitle = !string.IsNullOrWhiteSpace(request.Title);
			_bannerTitleText.gameObject.SetActive(hasTitle);
			_bannerTitleText.text = hasTitle ? request.Title : string.Empty;

			if (style != null)
			{
				_bannerTitleText.color = style.TitleColor;
				_bannerTitleText.fontSize = style.TitleFontSize;
			}
		}

		if (_bannerMessageText != null)
		{
			bool hasMessage = !string.IsNullOrWhiteSpace(request.Message);
			_bannerMessageText.gameObject.SetActive(hasMessage);
			_bannerMessageText.text = hasMessage ? request.Message : string.Empty;

			if (style != null)
			{
				_bannerMessageText.color = style.MessageColor;
				_bannerMessageText.fontSize = style.MessageFontSize;
			}
		}

		if (_bannerIcon != null)
		{
			_bannerIcon.sprite = request.Icon;
			_bannerIcon.gameObject.SetActive(request.Icon != null);
		}

		if (_bannerBackground != null)
		{
			_bannerBackground.sprite = style != null && style.BackgroundSprite != null
				? style.BackgroundSprite
				: _defaultBannerBackgroundSprite;
			_bannerBackground.color = style != null ? style.BackgroundTint : Color.white;
		}
	}

	private IEnumerator FadeBanner(float startAlpha, float endAlpha, float duration)
	{
		if (_bannerCanvasGroup == null)
			yield break;

		_bannerCanvasGroup.DOKill();
		_bannerCanvasGroup.alpha = startAlpha;

		if (duration <= 0f)
		{
			_bannerCanvasGroup.alpha = endAlpha;
			yield break;
		}

		Tween fadeTween = _bannerCanvasGroup.DOFade(endAlpha, duration).SetEase(Ease.OutQuad).SetLink(gameObject);
		yield return fadeTween.WaitForCompletion();
	}

	private void StopCurrentBanner()
	{
		if (_bannerRoutine != null)
		{
			StopCoroutine(_bannerRoutine);
			_bannerRoutine = null;
		}

		if (_bannerCanvasGroup != null)
			_bannerCanvasGroup.DOKill();
	}

	private void ResetBannerVisuals()
	{
		if (_bannerTitleText != null)
			_bannerTitleText.text = string.Empty;

		if (_bannerMessageText != null)
			_bannerMessageText.text = string.Empty;

		if (_bannerCanvasGroup != null)
			_bannerCanvasGroup.alpha = 0f;

		if (_bannerPanel != null)
			_bannerPanel.SetActive(false);
	}

	#endregion

	#region TOAST_CHANNEL

	private void EnqueueToast(AnnouncementRequest request)
	{
		if (_toastPrefab == null || _toastContainer == null)
		{
			EnqueueBanner(request);
			return;
		}

		_toastQueue.Enqueue(request);
		TrySpawnNextToast();
	}

	private void TrySpawnNextToast()
	{
		while (_activeToasts.Count < _maxVisibleToasts && _toastQueue.Count > 0)
		{
			AnnouncementRequest nextRequest = _toastQueue.Dequeue();
			AnnouncementStyleSo style = ResolveStyle(nextRequest) ?? _fallbacktoastyle;

			NotificationToastUI toastInstance = Instantiate(_toastPrefab, _toastContainer);
			_activeToasts.Add(toastInstance);
			toastInstance.PlayToast(nextRequest, style, HandleToastCompleted);
		}
	}

	private void HandleToastCompleted(NotificationToastUI completedToast)
	{
		if (completedToast == null)
			return;

		_activeToasts.Remove(completedToast);
		Destroy(completedToast.gameObject);
		TrySpawnNextToast();
	}

	#endregion

	#region HELPERS

	private void RebuildPresetLookup()
	{
		_presetLookup.Clear();
		if (_presetStyles == null)
			return;

		for (int i = 0; i < _presetStyles.Count; i++)
		{
			if (_presetStyles[i].Style != null)
				_presetLookup[_presetStyles[i].Preset] = _presetStyles[i].Style;
		}
	}

	private AnnouncementStyleSo ResolveStyle(AnnouncementRequest request)
	{
		if (request.StyleOverride != null)
			return request.StyleOverride;

		return _presetLookup.TryGetValue(request.Preset, out AnnouncementStyleSo style)
			? style
			: null;
	}

	private static AnnouncementChannel ResolveDefaultChannel(AnnouncementPreset preset)
	{
		return preset == AnnouncementPreset.Toast || preset == AnnouncementPreset.Unlock
			? AnnouncementChannel.NotificationToast
			: AnnouncementChannel.Banner;
	}

	#endregion
}
