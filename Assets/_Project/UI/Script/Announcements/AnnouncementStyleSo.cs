using UnityEngine;
/// <summary>
/// Target display channel for an announcement request.
/// </summary>
public enum AnnouncementChannel
{
	Banner,
	NotificationToast
}

/// <summary>
/// Reusable visual, layout, timing, animation, and audio style preset for announcements and notification toasts.
/// </summary>
[CreateAssetMenu(fileName = "AnnouncementStyle_", menuName = "UI/Announcement Style", order = 0)]
public class AnnouncementStyleSo : ScriptableObject
{
	[Header("Channel & Layout")]
	[SerializeField] private AnnouncementChannel _channel = AnnouncementChannel.Banner;

	[Header("Visuals")]
	[SerializeField] private Color _titleColor = Color.white;
	[SerializeField] private Color _messageColor = new Color(0.92f, 0.92f, 0.92f, 1f);
	[SerializeField, Min(8f)] private float _titleFontSize = 32f;
	[SerializeField, Min(8f)] private float _messageFontSize = 22f;

	[Header("Background")]
	[Tooltip("Optional sprite override for the banner ribbon or toast panel. Leave null for empty.")]
	[SerializeField] private Sprite _backgroundSprite;
	[SerializeField] private Color _backgroundTint = Color.white;


	[Header("Timing & Audio")]
	[SerializeField, Min(0f)] private float _fadeDuration = 0.35f;
	[SerializeField, Min(0f)] private float _holdDuration = 2.0f;
	[SerializeField] private SoundCueSo _soundCue;

	public AnnouncementChannel Channel => _channel;
	public Color TitleColor => _titleColor;
	public Color MessageColor => _messageColor;
	public float TitleFontSize => _titleFontSize;
	public float MessageFontSize => _messageFontSize;
	public Sprite BackgroundSprite => _backgroundSprite;
	public Color BackgroundTint => _backgroundTint;
	public float FadeDuration => _fadeDuration;
	public float HoldDuration => _holdDuration;
	public SoundCueSo SoundCue => _soundCue;
}
