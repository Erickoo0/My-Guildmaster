using System.Collections;
using UnityEngine;
/// <summary>
/// Animates a child SpriteRenderer's local scale along X and Y curves for a squash-and-stretch impact effect.
/// </summary>
public class SquashAndStretch : MonoBehaviour
{
	private const float TotalDuration = 0.2f;

	[Header("Curve Settings")]
	[SerializeField] private AnimationCurve xCurve;
	[SerializeField] private AnimationCurve yCurve;
	private Coroutine _activeRoutine;
	private float _elapsedTime;

	private SpriteRenderer _spriteRenderer;

	private void Awake()
	{
		_spriteRenderer = GetComponentInChildren<SpriteRenderer>();
	}

	/// <summary>
	/// Plays the squash-and-stretch scale animation on the child sprite renderer.
	/// </summary>
	public void SquishAndSquash()
	{
		if (_activeRoutine != null)
			StopCoroutine(SquishAndSquashRoutine());

		_activeRoutine = StartCoroutine(SquishAndSquashRoutine());
	}

	private IEnumerator SquishAndSquashRoutine()
	{
		Vector3 originalScale = _spriteRenderer.transform.localScale;
		_elapsedTime = 0f;

		while (_elapsedTime < TotalDuration)
		{
			_elapsedTime += Time.deltaTime;
			float progress = _elapsedTime/TotalDuration;
			float xScale = xCurve.Evaluate(progress);
			float yScale = yCurve.Evaluate(progress);

			_spriteRenderer.transform.localScale = new Vector3(originalScale.x*xScale, originalScale.y*yScale, originalScale.z);

			yield return null;
		}

		_spriteRenderer.transform.localScale = originalScale;
		_activeRoutine = null;
	}
}
