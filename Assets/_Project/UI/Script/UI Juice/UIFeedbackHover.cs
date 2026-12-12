using DG.Tweening;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
/// <summary>
/// Adds a gentle scale, subtle upward lift, and optional highlight fade when the pointer hovers over an element.
/// For clickable buttons use <see cref="UIFeedbackButton"/> instead.
/// </summary>
/// <remarks>
/// DOTween Quick Reference used in this script:
/// - <c>DOScale / DOAnchorPos / DOFade</c>: Smoothly interpolates a property from its current Value to a target over time.
/// - <c>SetEase(Ease.OutBack, overshoot)</c>: Gently passes the target Value and settles back (cozy spring feel).
/// - <c>SetEase(Ease.OutQuad / OutCubic)</c>: Starts fast and slows smoothly to a stop without overshooting.
/// - <c>SetUpdate(true)</c>: Runs on unscaled time so UI keeps animating even if <c>Time.timeScale</c> is 0.
/// - <c>SetLink(gameObject)</c>: Automatically kills the tween if this GameObject is destroyed mid-animation.
/// </remarks>
public class UIFeedbackHover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
	[Header("References")]
	[SerializeField] private RectTransform _targetVisual; // Should be a child visual object to bypass layout groups.
	[SerializeField] private Image _hoverBorder;

	[Header("Hover Settings")]
	[SerializeField, Min(1f)] private float _hoverScale = 1.06f;
	[SerializeField] private float _hoverLiftY = 2f;
	[SerializeField, Min(0.01f)] private float _hoverEnterDuration = 0.12f;
	[SerializeField, Min(0.01f)] private float _hoverExitDuration = 0.1f;
	[SerializeField, Min(0f)] private float _hoverOvershoot = 1.3f;
	[SerializeField, Range(0, 1f)] private float _hoverBorderAlpha = 1f;

	[Header("Sorting Settings")]
	[SerializeField] private bool _bringToFrontOnHover;
	[SerializeField] private int _hoverSortingOrder = 10;

	private Vector2 _baseAnchoredPosition;
	private Vector3 _baseScale;
	private bool _hasActivePositionOffset;
	private Tween _hoverBorderTween;
	private bool _isInitialized;
	private Tween _moveTween;
	private Canvas _overrideCanvas;

	// Track individual tweens instead of calling DOKill() on the Transform so other components' tweens do not get interrupted
	private Tween _scaleTween;

	#region UNITY_LIFECYCLE

	private void Awake()
	{
		InitializeBaseState();
	}

	private void OnDisable()
	{
		KillActiveTweens();
		ResetVisualsImmediate();
	}

	private void OnDestroy()
	{
		KillActiveTweens();
	}

	#endregion

	#region POINTER_EVENTS

	public void OnPointerEnter(PointerEventData eventData)
	{
		InitializeBaseState();
		if (_targetVisual == null)
			return;

		// 1. Raise sorting order
		SetSortOverride(true, _hoverSortingOrder);

		// 2. Gently scale up with a soft overshoot
		AnimateScale(_baseScale*_hoverScale, _hoverEnterDuration, Ease.OutBack, _hoverOvershoot);

		// 3. Apply vertical lift, capturing live resting Position only when not already lifted
		if (_hoverLiftY != 0f)
		{
			if (!_hasActivePositionOffset)
			{
				_baseAnchoredPosition = _targetVisual.anchoredPosition;
				_hasActivePositionOffset = true;
			}

			Vector2 targetPosition = _baseAnchoredPosition + new Vector2(0f, _hoverLiftY);
			AnimatePosition(targetPosition, _hoverEnterDuration, Ease.OutCubic);
		}

		// 4. Fade in highlight hover border
		if (_hoverBorder != null)
			AnimateHoverBorder(_hoverBorderAlpha, _hoverEnterDuration);
	}

	public void OnPointerExit(PointerEventData eventData)
	{
		InitializeBaseState();
		if (_targetVisual == null)
			return;

		// 1. Lower sorting order by 1 while shrinking so any newly hovered neighbor always appears on top
		if (_bringToFrontOnHover && _overrideCanvas != null && _overrideCanvas.overrideSorting)
			_overrideCanvas.sortingOrder = _hoverSortingOrder - 1;

		// 2. Smoothly return scale back to default
		AnimateScale(_baseScale, _hoverExitDuration, Ease.OutQuad, overshoot: 0f, onComplete: () => SetSortOverride(false, 0));

		// 3. Smoothly return y Position back to rest
		if (_hasActivePositionOffset)
		{
			AnimatePosition(_baseAnchoredPosition, _hoverExitDuration, Ease.OutQuad, onComplete: () =>
			{
				_hasActivePositionOffset = false;
				_moveTween = null;
			});
		}

		// 4. Smoothly fade out hover border highlight
		if (_hoverBorder != null)
			AnimateHoverBorder(0f, _hoverExitDuration);
	}

	#endregion

	#region HELPERS

	private void InitializeBaseState()
	{
		if (_isInitialized)
			return;

		// Default to main RectTransform if no dedicated child visual was assigned
		if (_targetVisual == null)
			_targetVisual = transform as RectTransform;

		// 1. Cache resting scale (anchoredPosition is captured lazily on hover lift to stay safe with dynamic layouts)
		if (_targetVisual != null)
		{
			_baseScale = _targetVisual.localScale;

			// Cache or create a nested canvas for sorting
			if (_bringToFrontOnHover)
			{
				if (!_targetVisual.TryGetComponent(out _overrideCanvas))
					_overrideCanvas = _targetVisual.gameObject.AddComponent<Canvas>();

				if (!_targetVisual.TryGetComponent<GraphicRaycaster>(out _))
					_targetVisual.gameObject.AddComponent<GraphicRaycaster>();

				_overrideCanvas.overrideSorting = false;
			}
		}

		// 2. Ensure hover border starts invisible
		if (_hoverBorder != null)
		{
			Color color = _hoverBorder.color;
			color.a = 0f;
			_hoverBorder.color = color;
		}

		_isInitialized = true;
	}

	private void ResetVisualsImmediate()
	{
		if (!_isInitialized)
			return;

		// 1. Restore transform values back to base values (only reset anchoredPosition if a lift offset was active)
		if (_targetVisual != null)
		{
			_targetVisual.localScale = _baseScale;

			if (_hasActivePositionOffset)
			{
				_targetVisual.anchoredPosition = _baseAnchoredPosition;
				_hasActivePositionOffset = false;
			}
		}

		// 2. Ensure hover border is invisible
		if (_hoverBorder != null)
		{
			Color color = _hoverBorder.color;
			color.a = 0f;
			_hoverBorder.color = color;
		}

		// 3. Reset sorting order
		SetSortOverride(false, 0);
	}

	private void AnimateScale(Vector3 targetScale, float duration, Ease ease, float overshoot = 0f, TweenCallback onComplete = null)
	{
		KillScaleTween();

		Tweener tween = _targetVisual
			.DOScale(targetScale, duration)
			.SetUpdate(true)
			.SetLink(gameObject);

		if (ease == Ease.OutBack && overshoot > 0f)
			tween.SetEase(ease, overshoot);
		else
			tween.SetEase(ease);

		if (onComplete != null)
			tween.OnComplete(onComplete);

		_scaleTween = tween;
	}

	private void AnimatePosition(Vector2 targetPosition, float duration, Ease ease, TweenCallback onComplete = null)
	{
		KillMoveTween();

		Tweener tween = _targetVisual
			.DOAnchorPos(targetPosition, duration)
			.SetEase(ease)
			.SetUpdate(true)
			.SetLink(gameObject);

		if (onComplete != null)
			tween.OnComplete(onComplete);

		_moveTween = tween;
	}

	private void AnimateHoverBorder(float targetAlpha, float duration)
	{
		if (_hoverBorder == null)
			return;

		KillHoverBorderTween();

		_hoverBorderTween = _hoverBorder
			.DOFade(targetAlpha, duration)
			.SetEase(Ease.OutQuad)
			.SetUpdate(true)
			.SetLink(gameObject);
	}

	private void SetSortOverride(bool isEnabled, int sortingOrder)
	{
		if (!_bringToFrontOnHover || _overrideCanvas == null)
			return;

		// Unity requires overrideSorting = true to be set BEFORE assigning sortingOrder
		_overrideCanvas.overrideSorting = isEnabled;

		if (isEnabled)
			_overrideCanvas.sortingOrder = sortingOrder;
	}

	private void KillScaleTween()
	{
		if (_scaleTween != null)
		{
			_scaleTween.Kill();
			_scaleTween = null;
		}
	}

	private void KillMoveTween()
	{
		if (_moveTween != null)
		{
			_moveTween.Kill();
			_moveTween = null;
		}
	}

	private void KillHoverBorderTween()
	{
		if (_hoverBorderTween != null)
		{
			_hoverBorderTween.Kill();
			_hoverBorderTween = null;
		}
	}

	private void KillActiveTweens()
	{
		KillScaleTween();
		KillMoveTween();
		KillHoverBorderTween();
	}

	#endregion
}
