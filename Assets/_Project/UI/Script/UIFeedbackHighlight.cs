using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;
/// <summary>
/// Adds a visual highlight state (border highlight, background tint, gentle punch) for any selectable UI slots.
/// </summary>
public class UIFeedbackHighlight : MonoBehaviour
{
	[Header("References")]
	[SerializeField] private Image _highlightImage;
	[Tooltip("Background tint that swaps between normal and selected colors.")]
	[SerializeField] private Image _backgroundTintedImage;

	[Header("Visual Settings")]
	[SerializeField, Range(0f, 1f)] private float _selectedHighlightAlpha;
	[SerializeField] private float _fadeDuration;
	[SerializeField] private Color _normalBackgroundTint = Color.white;
	[SerializeField] private Color _selectedBackgroundTint = new Color(1f, 0.95f, 0.82f, 1f);
	private Tween _backgroundTintTween;

	private Tween _highlightTween;

	private bool _isInitialized;
	private bool _isSelected;
	private Tween _punchTween;

	#region PUBLIC_API

	/// <summary>
	/// Updates this slot's visual selection state.
	/// Pass <paramref name="instant"/> = true during list rebuilds to avoid re-playing selection animations on refresh.
	/// </summary>
	public void SetSelected(bool isSelected, bool instant = false)
	{
		InitializeBaseState();

		// Avoid re-triggering animations if the slot is already in the requested state
		if (!instant && _isSelected == isSelected)
			return;

		// 1. Set the slots state
		_isSelected = isSelected;
		KillActiveTweens();

		// 2. Apply states immediately when rebuilding lists or initializing
		if (instant)
		{
			ApplyVisualsImmediate();
			return;
		}

		// 3. Smoothly fade the highlight border in or out
		if (_highlightImage != null)
		{
			float targetAlpha = _isSelected ? _selectedHighlightAlpha : 0f;
			_highlightTween = _highlightImage
				.DOFade(targetAlpha, _fadeDuration)
				.SetEase(Ease.OutQuad)
				.SetUpdate(true)
				.SetLink(gameObject);
		}

		// 4. Smoothly tint the background tint image
		if (_backgroundTintedImage != null)
		{
			Color targetColor = _isSelected ? _selectedBackgroundTint : _normalBackgroundTint;
			_backgroundTintTween = _backgroundTintedImage
				.DOColor(targetColor, _fadeDuration)
				.SetEase(Ease.OutQuad)
				.SetUpdate(true)
				.SetLink(gameObject);
		}
	}

	#endregion

	#region UNITY_LIFECYCLE

	private void Awake()
	{
		InitializeBaseState();
	}

	private void OnDisable()
	{
		KillActiveTweens();
	}

	private void OnDestroy()
	{
		KillActiveTweens();
	}

	#endregion

	#region HELPERS

	private void InitializeBaseState()
	{
		if (_isInitialized)
			return;

		ApplyVisualsImmediate();
		_isInitialized = true;
	}

	private void ApplyVisualsImmediate()
	{
		if (_highlightImage != null)
		{
			Color color = _highlightImage.color;
			color.a = _isSelected ? _selectedHighlightAlpha : 0f;
			_highlightImage.color = color;
		}

		if (_backgroundTintedImage != null)
			_backgroundTintedImage.color = _isSelected ? _selectedBackgroundTint : _normalBackgroundTint;
	}

	private void KillActiveTweens()
	{
		if (_highlightTween != null)
		{
			_highlightTween.Kill();
			_highlightTween = null;
		}

		if (_backgroundTintTween != null)
		{
			_backgroundTintTween.Kill();
			_backgroundTintTween = null;
		}
	}

	#endregion
}
