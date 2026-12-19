using UnityEngine;
/// <summary>
/// Drives hit-flash decay and invulnerability blink shader properties across child SpriteRenderers.
/// </summary>
public class FlashShader : MonoBehaviour
{
	private static readonly int FlashFactorProperty = Shader.PropertyToID("_FlashFactor");
	private static readonly int AlphaProperty = Shader.PropertyToID("_Alpha");


	[Header("Flash Settings")]
	[SerializeField, Min(0f)] private float flashHoldDuration = 0.04f;
	[SerializeField] private float flashDecaySpeed = 8f;

	[Header("Blink Settings")]
	[SerializeField] private float blinkFrequency = 20f;
	private float _blinkTimer;
	private float _currentAlpha = 1f;
	private float _flashFactor;
	private float _flashHoldTimer;
	private bool _hasActiveEffect;
	private bool _isBlinking;

	private MaterialPropertyBlock _materialPropertyBlock;
	private SpriteRenderer[] _spriteRenderers;

	#region HELPERS

	private void ApplyProperties()
	{
		foreach (SpriteRenderer spriteRenderer in _spriteRenderers)
		{
			if (spriteRenderer == null)
				continue;

			spriteRenderer.GetPropertyBlock(_materialPropertyBlock);
			_materialPropertyBlock.SetFloat(FlashFactorProperty, _flashFactor);
			_materialPropertyBlock.SetFloat(AlphaProperty, _currentAlpha);
			spriteRenderer.SetPropertyBlock(_materialPropertyBlock);
		}
	}

	#endregion

	#region UNITY_LIFECYCLE

	private void Awake()
	{
		_spriteRenderers = GetComponentsInChildren<SpriteRenderer>();
		_materialPropertyBlock = new MaterialPropertyBlock();
	}

	private void Update()
	{
		// 1. Freeze flash decay and blinking while paused, and skip work when completely idle
		if (PauseManager.IsGamePaused || !_hasActiveEffect)
			return;

		// 2. Hold peak white briefly before decaying the flash
		if (_flashHoldTimer > 0)
		{
			_flashHoldTimer -= Time.deltaTime;
		} else if (_flashFactor > 0f)
		{
			_flashFactor = Mathf.MoveTowards(_flashFactor, 0f, flashDecaySpeed*Time.deltaTime);
		}

		// 3. Toggle alpha while blinking, keeping the sprite visible during peak hit-flash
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

		// 4. Push updated shader properties and mark idle once both flash and blink finish
		ApplyProperties();

		if (_flashFactor <= 0f && _flashHoldTimer <= 0f && !_isBlinking)
			_hasActiveEffect = false;
	}

	private void OnDisable()
	{
		_flashFactor = 0f;
		_flashHoldTimer = 0f;
		_isBlinking = false;
		_blinkTimer = 0f;
		_currentAlpha = 1f;
		_hasActiveEffect = false;

		if (_spriteRenderers != null && _materialPropertyBlock != null)
			ApplyProperties();
	}

	#endregion

	#region PUBLIC_API

	/// <summary>
	/// Triggers a crisp hit flash that briefly holds at peak intensity before decaying smoothly.
	/// </summary>
	public void ApplyFlash(float intensity = 1f)
	{
		_flashFactor = Mathf.Clamp01(intensity);
		_flashHoldTimer = flashHoldDuration;
		_hasActiveEffect = true;

		ApplyProperties();
	}

	/// <summary>
	/// Enables or disables invulnerability blinking.
	/// </summary>
	public void SetBlinking(bool active)
	{
		if (_isBlinking == active)
			return;

		_isBlinking = active;

		if (active)
		{
			_blinkTimer = 0f;
			_hasActiveEffect = true;
		} else
		{
			_currentAlpha = 1f;
			_blinkTimer = 0f;
			ApplyProperties();

			if (_flashFactor <= 0f && _flashHoldTimer <= 0f)
				_hasActiveEffect = false;
		}
	}

	#endregion
}
