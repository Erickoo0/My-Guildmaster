using UnityEngine;
/// <summary>
/// Drives hit-flash decay and invulnerability blink shader properties across child SpriteRenderers.
/// </summary>
public class FlashShader : MonoBehaviour
{
	[Header("Flash Settings")]
	[SerializeField] private float flashDecaySpeed = 5f;

	[Header("Blink Settings")]
	[SerializeField] private float blinkFrequency = 20f;
	private float _blinkTimer;
	private float _currentAlpha = 1f;
	private float _flashFactor;
	private bool _isBlinking;
	private MaterialPropertyBlock _materialPropertyBlock;

	private SpriteRenderer[] _spriteRenderers;

	#region HELPERS

	private void ApplyProperties()
	{
		foreach (SpriteRenderer spriteRenderer in _spriteRenderers)
		{
			spriteRenderer.GetPropertyBlock(_materialPropertyBlock);
			_materialPropertyBlock.SetFloat("_FlashFactor", _flashFactor);
			_materialPropertyBlock.SetFloat("_Alpha", _currentAlpha);
			spriteRenderer.SetPropertyBlock(_materialPropertyBlock);
		}
	}

	#endregion

	#region LIFECYCLE

	private void Awake()
	{
		_spriteRenderers = GetComponentsInChildren<SpriteRenderer>();
		_materialPropertyBlock = new MaterialPropertyBlock();
	}

	private void Update()
	{
		// 1. Decay the active hit-flash intensity toward zero
		if (_flashFactor > 0f)
		{
			_flashFactor = Mathf.MoveTowards(_flashFactor, 0f, flashDecaySpeed*Time.deltaTime);
		}

		// 2. Toggle alpha while blinking, keeping the sprite visible during peak hit-flash
		if (_isBlinking)
		{
			_blinkTimer += Time.deltaTime;
			_currentAlpha = (Mathf.FloorToInt(_blinkTimer*blinkFrequency)%2 == 0) ? 1f : 0f;

			if (_flashFactor > 0.5f)
			{
				_currentAlpha = 1f;
			}
		} else
		{
			_currentAlpha = 1f;
			_blinkTimer = 0f;
		}

		// 3. Push updated shader properties to all child renderers
		ApplyProperties();
	}

	#endregion

	#region PUBLIC_API

	/// <summary>
	/// Triggers a full-intensity hit flash that decays over time.
	/// </summary>
	public void ApplyFlash()
	{
		_flashFactor = 1f;
	}

	/// <summary>
	/// Enables or disables invulnerability blinking.
	/// </summary>
	public void SetBlinking(bool active)
	{
		_isBlinking = active;
	}

	#endregion
}
