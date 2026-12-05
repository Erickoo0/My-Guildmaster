using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.Pool;
/// <summary>
/// Displays a pooled floating combat number that rises and fades out while respecting <see cref="PauseManager"/>.
/// </summary>
public class FloatingText : MonoBehaviour
{
	[Header("References")]
	[SerializeField] private TMP_Text textMesh;

	[Header("Settings")]
	[SerializeField, Min(0.05f)] private float duration = 3f;

	private Sequence _animationSequence;
	private bool _isReleased;
	private IObjectPool<FloatingText> _pool;

	#region PUBLIC_API

	/// <summary>
	/// Initializes and animates this floating number at <paramref name="spawnPosition"/>.
	/// </summary>
	public void Initialize(int amount, Vector3 spawnPosition, Color color, IObjectPool<FloatingText> pool)
	{
		_pool = pool;
		_isReleased = false;

		KillActiveSequence();

		if (textMesh == null)
		{
			ReleaseToPool();
			return;
		}

		// 1. Format numeric display and apply initial visual state
		string displayText = amount >= 0 ? "+" + amount : amount.ToString();
		transform.position = spawnPosition;
		textMesh.color = color;
		textMesh.text = displayText;
		textMesh.alpha = 1f;

		// 2. Start the tracked rise-and-fade tween sequence
		Animate();
	}

	#endregion

	#region LIFECYCLE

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

	private void Animate()
	{
		float safeDuration = Mathf.Max(0.05f, duration);

		_animationSequence = DOTween.Sequence()
			.SetLink(gameObject)
			.Join(transform.DOMoveY(transform.position.y + 1f, safeDuration).SetEase(Ease.OutBack))
			.Join(textMesh.DOFade(0f, safeDuration))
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
