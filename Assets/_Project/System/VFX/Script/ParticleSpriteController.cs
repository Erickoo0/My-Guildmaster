using UnityEngine;
using UnityEngine.Rendering.Universal;
/// <summary>
/// Keeps a <see cref="Light2D"/> cookie sprite synchronized with a particle's animated <see cref="SpriteRenderer"/>
/// and clears both when the parent entity cancels its animation.
/// </summary>
public class ParticleSpriteController : MonoBehaviour
{
	private EntityAnimator _entityAnimator;
	private Light2D _light;
	private SpriteRenderer _spriteRenderer;

	private void Awake()
	{
		_spriteRenderer = GetComponent<SpriteRenderer>();
		if (_spriteRenderer == null)
			_spriteRenderer = GetComponentInChildren<SpriteRenderer>();

		_light = GetComponent<Light2D>();
		_entityAnimator = GetComponentInParent<EntityAnimator>();
	}

	private void LateUpdate()
	{
		if (_light == null || _spriteRenderer == null)
			return;

		if (_light.lightCookieSprite != _spriteRenderer.sprite)
			_light.lightCookieSprite = _spriteRenderer.sprite;
	}

	private void OnEnable()
	{
		if (_entityAnimator != null)
			_entityAnimator.OnAnimationCanceled += ClearParticles;
	}

	private void OnDisable()
	{
		if (_entityAnimator != null)
			_entityAnimator.OnAnimationCanceled -= ClearParticles;
	}

	private void ClearParticles()
	{
		if (_spriteRenderer != null)
			_spriteRenderer.sprite = null;

		if (_light != null)
			_light.lightCookieSprite = null;
	}
}
