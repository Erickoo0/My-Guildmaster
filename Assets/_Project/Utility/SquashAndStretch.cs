using System.Collections;
using UnityEngine;
/// <summary>
/// Animates a child SpriteRenderer's local scale along X and Y curves for a squash-and-stretch impact effect.
/// </summary>
public class SquashAndStretch : MonoBehaviour
{
	[Header("Curve Settings")]
	[SerializeField] private AnimationCurve xCurve;
	[SerializeField] private AnimationCurve yCurve;
	[SerializeField, Min(0.01f)] private float duration = 0.16f;
	private Coroutine _activeRoutine;
	private bool _hasCachedOriginalScale;
	private Vector3 _originalScale = Vector3.one;

	private SpriteRenderer _spriteRenderer;

	#region UNITY_LIFECYCLE

	private void Awake()
	{
		_spriteRenderer = GetComponentInChildren<SpriteRenderer>();
		RefreshOriginalScale();
	}

	private void OnDisable()
	{
		if (_activeRoutine != null)
		{
			StopCoroutine(_activeRoutine);
			_activeRoutine = null;
		}

		RestoreOriginalScale();
	}

	#endregion

	#region PUBLIC_API

	/// <summary>
	/// Plays the squash-and-stretch scale animation on the child sprite renderer.
	/// </summary>
	public void SquishAndSquash(float intensity = 1f)
	{
		if (!isActiveAndEnabled || _spriteRenderer == null)
			return;

		if (xCurve == null || yCurve == null || xCurve.length == 0 || yCurve.length == 0)
			return;

		float safeIntensity = Mathf.Clamp(intensity, 0f, 2f);
		if (safeIntensity <= 0f)
			return;

		if (!_hasCachedOriginalScale)
			RefreshOriginalScale();

		if (_activeRoutine != null)
			StopCoroutine(_activeRoutine);

		_activeRoutine = StartCoroutine(SquishAndSquashRoutine(safeIntensity));
	}

	/// <summary>
	/// Recaches child sprite's current local scale as its resting scale. 
	/// </summary>
	public void RefreshOriginalScale()
	{
		if (_spriteRenderer == null)
			return;

		_originalScale = _spriteRenderer.transform.localScale;
		_hasCachedOriginalScale = true;
	}

	#endregion

	#region HELPERS

	private IEnumerator SquishAndSquashRoutine(float intensity)
	{
		float safeDuration = Mathf.Max(0.01f, duration);
		float elapsedTime = 0f;

		while (elapsedTime < safeDuration)
		{
			// 1. Freeze squash progress while the game is paused
			if (!PauseManager.IsGamePaused)
			{
				elapsedTime += Time.deltaTime;
				float progress = Mathf.Clamp01(elapsedTime/safeDuration);

				// 2. Scale each curve's deviation from 1.0 by intensity so Light hits nudge softly and Heavy hits punch harder
				float xScale = Mathf.LerpUnclamped(1f, xCurve.Evaluate(progress), intensity);
				float yScale = Mathf.LerpUnclamped(1f, yCurve.Evaluate(progress), intensity);

				_spriteRenderer.transform.localScale = new Vector3(
					_originalScale.x*xScale,
					_originalScale.y*yScale,
					_originalScale.z
					);
			}

			yield return null;
		}

		// 3. Always snap cleanly back to cached original scale
		RestoreOriginalScale();
		_activeRoutine = null;
	}

	private void RestoreOriginalScale()
	{
		if (_spriteRenderer != null && _hasCachedOriginalScale)
			_spriteRenderer.transform.localScale = _originalScale;
	}

	#endregion
}
