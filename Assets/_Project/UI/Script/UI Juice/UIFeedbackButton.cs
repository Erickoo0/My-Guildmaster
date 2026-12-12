using DG.Tweening;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
/// <summary>
/// Adds tactile press-down squish, springy release, hover scale, and error shake / success punch for UI buttons.
/// </summary>
public class UIFeedbackButton : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerUpHandler, IPointerDownHandler, IPointerClickHandler
{
	[Header("References")]
	[SerializeField] private RectTransform _targetVisual;
	[SerializeField] private Image _hoverBorder;
	[SerializeField] private Button _button;

	[Header("Hover Settings")]
	[SerializeField] private bool _enableHoverScale = true;
	[SerializeField, Min(1f)] private float _hoverScale = 1.06f;
	[SerializeField, Min(0.01f)] private float _hoverEnterDuration = 0.12f;
	[SerializeField, Min(0.01f)] private float _hoverExitDuration = 0.1f;
	[SerializeField, Min(0f)] private float _hoverOvershoot = 1.3f;
	[SerializeField, Range(0, 1f)] private float _hoverBorderAlpha = 1f;

	[Header("Press Settings")]
	[SerializeField, Range(0f, 1f)] private float _pressScale = 0.94f;
	[SerializeField, Min(0.01f)] private float _pressDuration = 0.06f;
	[SerializeField, Min(0.01f)] private float _releaseDuration = 0.15f;
	[SerializeField, Min(1f)] private float _releaseOvershoot = 1.4f;

	[Header("Error Shake Settings")]
	[SerializeField, Min(0.01f)] private float _shakeDuration = 0.2f;
	[SerializeField, Min(0.5f)] private float _shakeStrengthX = 6f;
	[SerializeField, Min(1)] private int _shakeVibrato = 18;
	[Tooltip("When enabled, clicking this button while Button.interactable is false plays an error shake and error burst.")]
	[SerializeField] private bool _shakeOnDisabledClick;

	[Header("Success Punch Settings")]
	[SerializeField, Min(0.01f)] private float _punchStrength = 0.1f;
	[SerializeField, Min(0.01f)] private float _punchDuration = 0.2f;

	[Header("Particle Settings")]
	[SerializeField] private bool _playBurstOnClick;
	[SerializeField] private bool _playBurstOnSuccess = true;
	[SerializeField] private bool _playBurstOnError = true;
	[Tooltip("Optional preset asset for click and success bursts. Leave empty to use the default success preset.")]
	[SerializeField] private UIParticleBurstPresetSo _successBurstPreset;
	[Tooltip("Optional preset asset for error bursts. Leave empty to use the default error preset.")]
	[SerializeField] private UIParticleBurstPresetSo _errorBurstPreset;

	[Header("Sorting Settings")]
	[SerializeField] private bool _bringToFrontOnHover;
	[SerializeField] private int _hoverSortingOrder = 10;

	private Vector2 _baseAnchoredPosition;
	private Vector3 _baseScale;
	private bool _hasActiveShakeOffset;
	private Tween _hoverBorderTween;
	private bool _isHovered;
	private bool _isInitialized;
	private bool _isPressed;
	private Canvas _overrideCanvas;

	private Tween _scaleTween;
	private Tween _shakeTween;
	private bool _wasInteractable;

	#region UNITY_LIFECYCLE

	private void Awake()
	{
		InitializeBaseState();
	}

	private void OnDisable()
	{
		_isHovered = false;
		_isPressed = false;
		_wasInteractable = false;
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

		_isHovered = true;

		if (!CanAnimatePointerFeedback())
			return;

		// 1. Raise sorting order
		SetSortOverride(true, _hoverSortingOrder);

		// 2. Gently scale up with a soft overshoot
		if (_enableHoverScale && !_isPressed)
			AnimateScale(_baseScale*_hoverScale, _hoverEnterDuration, Ease.OutBack, _hoverOvershoot);

		// 3. Fade in highlight hover border
		if (_hoverBorder != null)
			AnimateHoverBorder(_hoverBorderAlpha, _hoverEnterDuration);
	}

	public void OnPointerExit(PointerEventData eventData)
	{
		InitializeBaseState();
		if (_targetVisual == null)
			return;

		_isHovered = false;

		// 1. Lower sorting order by 1 while shrinking so any newly hovered neighbor always appears on top
		if (_bringToFrontOnHover && _overrideCanvas != null && _overrideCanvas.overrideSorting)
			_overrideCanvas.sortingOrder = _hoverSortingOrder - 1;

		// 2. Smoothly return scale to rest unless user is still holding down the mouse button
		if (!_isPressed)
			AnimateScale(_baseScale, _hoverExitDuration, Ease.OutQuad, overshoot: 0f, onComplete: () => SetSortOverride(false, 0));

		// 3. Smoothly fade out hover border highlight
		if (_hoverBorder != null)
			AnimateHoverBorder(0f, _hoverExitDuration);
	}

	public void OnPointerDown(PointerEventData eventData)
	{
		InitializeBaseState();
		if (!CanAnimatePointerFeedback())
			return;

		// 1. Mark pressed state so pointer-exit while holding and click validation behave cleanly
		_isPressed = true;
		_wasInteractable = true;

		// 2. Squish button gently inwards
		AnimateScale(_baseScale*_pressScale, _pressDuration, Ease.OutQuad);
	}

	public void OnPointerUp(PointerEventData eventData)
	{
		InitializeBaseState();
		if (!_isPressed)
			return;

		// 1. Clear pressed state
		_isPressed = false;

		if (_targetVisual == null)
			return;

		// 2. Spring back to hover scale if the pointer is still over the button, otherwise return to base scale
		bool shouldReturnToHover = _isHovered && _enableHoverScale && CanAnimatePointerFeedback();
		TweenCallback onComplete = _isHovered ? null : () => SetSortOverride(false, 0);
		Vector3 targetScale = shouldReturnToHover ? _baseScale*_hoverScale : _baseScale;
		AnimateScale(targetScale, _releaseDuration, Ease.OutBack, _releaseOvershoot, onComplete: onComplete);
	}

	public void OnPointerClick(PointerEventData eventData)
	{
		// 1. Capture whether the button was interactable on pointer down and reset the flag
		bool canFire = _wasInteractable;
		_wasInteractable = false;

		if (eventData.button != PointerEventData.InputButton.Left)
			return;

		// 2. Optionally play denied feedback when clicking an un-interactable action button
		if (!canFire)
		{
			if (_shakeOnDisabledClick && _button != null && !_button.interactable)
				PlayErrorShake();

			return;
		}

		// 3. Emit a burst on click when direct click bursts are enabled
		if (_playBurstOnClick)
			PlaySuccessBurst();
	}

	#endregion

	#region PUBLIC_API

	/// <summary>
	/// Plays a brief horizontal shake to signal a denied or invalid action,
	/// using this component's <c>_playBurstOnError</c> setting for particles.
	/// </summary>
	public void PlayErrorShake()
	{
		PlayErrorShake(_playBurstOnError);
	}

	/// <summary>
	/// Plays a brief horizontal shake to signal a denied or invalid action,
	/// with explicit control over whether error particles emit.
	/// </summary>
	public void PlayErrorShake(bool emitParticles)
	{
		InitializeBaseState();
		if (_targetVisual == null)
			return;

		// 1. Reuse resting Position if already mid-shake so rapid clicks never drift; otherwise capture live Position
		if (_hasActiveShakeOffset)
		{
			KillShakeTween();
			_targetVisual.anchoredPosition = _baseAnchoredPosition;
		} else
		{
			_baseAnchoredPosition = _targetVisual.anchoredPosition;
			_hasActiveShakeOffset = true;
		}

		// 2. Shake horizontally and restore the resting Position on completion
		_shakeTween = _targetVisual
			.DOShakeAnchorPos(
				duration: _shakeDuration,
				strength: new Vector2(_shakeStrengthX, 0f),
				vibrato: _shakeVibrato,
				randomness: 0f,
				snapping: false,
				fadeOut: true)
			.SetUpdate(true)
			.SetLink(gameObject)
			.OnComplete(() =>
			{
				if (_targetVisual != null)
					_targetVisual.anchoredPosition = _baseAnchoredPosition;

				_hasActiveShakeOffset = false;
				_shakeTween = null;
			});

		// 3. Optionally emit error burst particles
		if (emitParticles)
			PlayErrorBurst();
	}

	/// <summary>
	/// Plays a subtle celebratory scale punch for meaningful confirmations,
	/// using this component's <c>_playBurstOnSuccess</c> setting for particles.
	/// </summary>
	public void PlaySuccessPunch()
	{
		PlaySuccessPunch(_playBurstOnSuccess);
	}

	/// <summary>
	/// Plays a subtle celebratory scale punch for meaningful confirmations,
	/// with explicit control over whether success particles emit.
	/// </summary>
	public void PlaySuccessPunch(bool emitParticles)
	{
		InitializeBaseState();
		if (_targetVisual == null)
			return;

		// 1. Reset to resting scale before punching so rapid clicks never stack scale
		KillScaleTween();
		Vector3 restingScale = _isHovered && _enableHoverScale && CanAnimatePointerFeedback()
			? _baseScale*_hoverScale
			: _baseScale;
		_targetVisual.localScale = restingScale;

		// 2. Punch scale gently outwards and restore sort override if no longer hovered
		_scaleTween = _targetVisual
			.DOPunchScale(Vector3.one*_punchStrength, _punchDuration, vibrato: 1, elasticity: 0.5f)
			.SetUpdate(true)
			.SetLink(gameObject)
			.OnComplete(() =>
			{
				if (!_isHovered)
					SetSortOverride(false, 0);
			});

		// 3. Optionally emit success burst particles
		if (emitParticles)
			PlaySuccessBurst();
	}

	/// <summary>
	/// Emits a success particle burst at this button's Position using the assigned preset or default success preset.
	/// </summary>
	public void PlaySuccessBurst()
	{
		if (UIFeedbackParticleBurst.Instance == null)
			return;

		Vector3 spawnPosition = _targetVisual != null ? _targetVisual.position : transform.position;

		if (_successBurstPreset != null)
			UIFeedbackParticleBurst.Instance.PlayBurst(spawnPosition, _successBurstPreset);
		else
			UIFeedbackParticleBurst.Instance.PlayDefaultBurst(spawnPosition);
	}

	/// <summary>
	/// Emits an error particle burst at this button's Position using the assigned error preset or default error preset.
	/// </summary>
	public void PlayErrorBurst()
	{
		if (UIFeedbackParticleBurst.Instance == null)
			return;

		Vector3 spawnPosition = _targetVisual != null ? _targetVisual.position : transform.position;

		if (_errorBurstPreset != null)
			UIFeedbackParticleBurst.Instance.PlayBurst(spawnPosition, _errorBurstPreset);
		else
			UIFeedbackParticleBurst.Instance.PlayDefaultErrorBurst(spawnPosition);
	}

	/// <summary>
	/// Alias for <see cref="PlaySuccessBurst"/> kept for inspector UnityEvent compatibility.
	/// </summary>
	public void PlayParticleBurst()
	{
		PlaySuccessBurst();
	}

	#endregion

	#region HELPERS

	private void InitializeBaseState()
	{
		if (_isInitialized)
			return;

		if (_targetVisual == null)
			_targetVisual = transform as RectTransform;

		if (_button == null)
			_button = GetComponent<Button>();

		// 1. Cache resting scale (anchoredPosition is captured lazily on shake so dynamic or layout-driven positions are never overwritten)
		if (_targetVisual != null)
		{
			_baseScale = _targetVisual.localScale;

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

		// 1. Restore scale and any active shake Position offset back to base values
		if (_targetVisual != null)
		{
			_targetVisual.localScale = _baseScale;

			if (_hasActiveShakeOffset)
			{
				_targetVisual.anchoredPosition = _baseAnchoredPosition;
				_hasActiveShakeOffset = false;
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

	private bool CanAnimatePointerFeedback()
	{
		if (_targetVisual == null)
			return false;

		// Is there a button and is it interactable?
		return _button == null || _button.interactable;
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

	private void KillHoverBorderTween()
	{
		if (_hoverBorderTween != null)
		{
			_hoverBorderTween.Kill();
			_hoverBorderTween = null;
		}
	}

	private void KillShakeTween()
	{
		if (_shakeTween != null)
		{
			_shakeTween.Kill();
			_shakeTween = null;
		}
	}

	private void KillActiveTweens()
	{
		KillScaleTween();
		KillHoverBorderTween();
		KillShakeTween();
	}

	#endregion
}
