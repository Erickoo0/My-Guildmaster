using System.Collections;
using UnityEngine;
/// <summary>
/// Blinks a sprite's material flash shader property for a specified invulnerability duration.
/// </summary>
public class InvulnerableShader : MonoBehaviour
{
	private static readonly int _flashAmount = Shader.PropertyToID("_FlashAmount");
	private Coroutine _flashRoutine;
	private Material _material;

	private SpriteRenderer _spriteRenderer;

	private void Awake()
	{
		_spriteRenderer = GetComponent<SpriteRenderer>();
		_material = _spriteRenderer.material;
	}

	/// <summary>
	/// Starts or restarts the invulnerability blink effect for <paramref name="duration"/> seconds.
	/// </summary>
	public void ApplyFlash(float duration)
	{
		if (_flashRoutine != null)
			StopCoroutine(_flashRoutine);

		_flashRoutine = StartCoroutine(BlinkRoutine(duration));
	}

	private IEnumerator BlinkRoutine(float duration)
	{
		float timer = 0f;
		float interval = 0.1f;

		while (timer < duration)
		{
			float current = _material.GetFloat(_flashAmount);
			_material.SetFloat(_flashAmount, current == 0 ? 1 : 0);

			yield return new WaitForSeconds(interval);
			timer += interval;
		}

		_material.SetFloat(_flashAmount, 0);
	}
}
