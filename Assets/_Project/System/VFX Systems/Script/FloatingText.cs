using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.Pool;
/// <summary>
/// Displays a pooled floating combat number with a snappy pop-in scale punch, slight angled arc,
/// and delayed fade-out.
/// </summary>
public class FloatingText : MonoBehaviour
{
	[Header("References")]
	[SerializeField] private TMP_Text _textMesh;

	[Header("Motion Settings")]
	[SerializeField, Min(0.01f)] private float _duration = 0.85f;
	[SerializeField] private float _riseHeight = 0.95f;
	[SerializeField, Min(0f)] private float _horizontalDriftDistance = 0.4f;

	[Header("Pop & Fade Settings")]
	[SerializeField, Min(0.1f)] private float _popStartScale = 0.55f;
	[SerializeField, Min(0.1f)] private float _popPeakScale = 1.25f;
	[SerializeField, Min(0.01f)] private float _popDuration = 0.14f;
	[Tooltip("What % of total lifetime before fade-out begins")]
	[SerializeField, Range(0.2f, 0.85f)] private float _fadeStartRatio = 0.6f;

	private Sequence _animationSequence;
	private bool _hasCachedOriginalScale;
	private bool _isReleased;
	private Vector3 _originalScale = Vector3.one;
	private IObjectPool<FloatingText> _pool;

	#region PUBLIC_API

	/// <summary>
	/// Initializes and animates this floating number at <paramref name="spawnPosition"/>.
	/// Pass <paramref name="driftDirection"/> (-1 to 1) to fan rapid consecutive numbers cleanly apart,
	/// and <paramref name="scaleMultiplier"/> to make bigger hits visually pop.
	/// </summary>
	public void Initialize(
		int amount,
		Vector3 spawnPosition,
		Color color,
		IObjectPool<FloatingText> pool,
		float scaleMultiplier = 1f,
		float driftDirection = 0f,
		bool isCrit = false
	)
	{
		_pool = pool;
		_isReleased = false;

		KillActiveSequence();

		if (_textMesh == null)
		{
			ReleaseToPool();
			return;
		}

		if (!_hasCachedOriginalScale)
		{
			_originalScale = transform.localScale;
			_hasCachedOriginalScale = true;
		}

		// 1. Format numeric display (append "!" on crits) and reset visual state cleanly for pool reuse
		string displayText = amount >= 0
			? "+" + amount
			: (isCrit ? $"{amount}!" : amount.ToString());
		float safeScale = Mathf.Clamp(scaleMultiplier, 0.5f, 2f);

		transform.position = spawnPosition;
		transform.localScale = _originalScale * (_popStartScale * safeScale);
		_textMesh.color = color;
		_textMesh.fontStyle = isCrit ? FontStyles.Bold : FontStyles.Normal;
		_textMesh.text = displayText;
		_textMesh.alpha = 1f;

		// 2. Start the pop, arc, and delayed-fade tween sequence
		Animate(safeScale, driftDirection);
	}

	#endregion

	#region UNITY_LIFECYCLE

	private void Awake()
	{
		_originalScale = transform.localScale;
		_hasCachedOriginalScale = true;
	}

	private void OnEnable()
	{
		PauseManager.OnPauseStateChanged += HandlePauseStateChanged;
	}

	private void OnDisable()
	{
		PauseManager.OnPauseStateChanged -= HandlePauseStateChanged;
		KillActiveSequence();
	}

	private void OnDestroy()
	{
		KillActiveSequence();
	}

	#endregion

	#region HELPERS

	private void HandlePauseStateChanged(bool isPaused)
	{
		if (_animationSequence == null || !_animationSequence.IsActive())
			return;

		if (isPaused)
			_animationSequence.Pause();
		else
			_animationSequence.Play();
	}

	/// <summary>
	/// Builds a single DOTween timeline where pop-in scale, upward rise, sideways drift, and late fade-out
	/// run in parallel at exact start timestamps via Sequence.Insert().
	/// </summary>
	private void Animate(float scaleMultiplier, float driftDirection)
	{
		float safeDuration = Mathf.Max(0.1f, _duration);
		float safePopDuration = Mathf.Min(_popDuration, safeDuration * 0.35f);
		float settleDuration = safePopDuration * 0.75f;
		float fadeDelay = safeDuration * _fadeStartRatio;
		float fadeDuration = Mathf.Max(0.05f, safeDuration - fadeDelay);

		// 1. Pick a gentle horizontal drift so rapid multi-hits fan apart instead of overlapping
		float horizontalDrift = Mathf.Approximately(driftDirection, 0f)
			? Random.Range(-_horizontalDriftDistance, _horizontalDriftDistance)
			: Mathf.Clamp(driftDirection, -1f, 1f) * _horizontalDriftDistance;

		Vector3 peakScale = _originalScale * (_popPeakScale * scaleMultiplier);
		Vector3 restingScale = _originalScale * scaleMultiplier;

		// 2. Build a snappy pop-in, upward rise, subtle sideways drift, and crisp late fade-out
		_animationSequence = DOTween.Sequence()
			.SetLink(gameObject)
			.Insert(0f, transform.DOScale(peakScale, safePopDuration).SetEase(Ease.OutBack))
			.Insert(safePopDuration, transform.DOScale(restingScale, settleDuration).SetEase(Ease.OutQuad))
			.Insert(0f, transform.DOMoveY(transform.position.y + _riseHeight, safeDuration).SetEase(Ease.OutCubic))
			.Insert(0f, transform.DOMoveX(transform.position.x + horizontalDrift, safeDuration).SetEase(Ease.OutQuad))
			.Insert(fadeDelay, _textMesh.DOFade(0f, fadeDuration).SetEase(Ease.InQuad))
			.OnComplete(ReleaseToPool);

		if (PauseManager.IsGamePaused)
			_animationSequence.Pause();
	}

	private void KillActiveSequence()
	{
		if (_animationSequence != null)
		{
			_animationSequence.Kill();
			_animationSequence = null;
		}
	}

	private void ReleaseToPool()
	{
		if (_isReleased)
			return;

		_isReleased = true;
		_animationSequence = null;

		if (_pool != null)
			_pool.Release(this);
		else
			Destroy(gameObject);
	}

	#endregion
}
