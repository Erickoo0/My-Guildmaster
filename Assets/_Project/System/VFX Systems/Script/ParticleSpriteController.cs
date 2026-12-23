using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.U2D.Animation;
/// <summary>
/// Controls attack particle visibility (<see cref="SpriteRenderer"/> and <see cref="Light2D"/>)
/// so particles only render during particle-enabled attack states, and keeps the <see cref="Light2D"/>
/// cookie synchronized with the resolved particle sprite.
/// </summary>
// Must run after SpriteResolver (-20) resolves the current sprite and before Light2D (0) updates its cookie RTHandle for URP RenderGraph
[DefaultExecutionOrder(-10)]
public class ParticleSpriteController : MonoBehaviour
{
	private static readonly int _lightAttackStateHash = Animator.StringToHash("LightAttack");
	private static readonly int _mediumAttackStateHash = Animator.StringToHash("MediumAttack");
	private static readonly int _heavyAttackStateHash = Animator.StringToHash("HeavyAttack");

	[Header("Particle-Enabled Attack States")]
	[SerializeField] private bool _enableOnLightAttack = false;
	[SerializeField] private bool _enableOnMediumAttack = true;
	[SerializeField] private bool _enableOnHeavyAttack = true;

	private EntityAnimator _entityAnimator;
	private bool _isShowingParticles;
	private Light2D _light;
	private SpriteRenderer _spriteRenderer;
	private SpriteResolver _spriteResolver;

	#region EVENT_HANDLERS

	private void HandleAnimationCanceled()
	{
		HideParticleVisual();
	}

	#endregion

	#region UNITY_LIFECYCLE

	private void Awake()
	{
		// 1. Cache particle rendering and parent animation references
		_spriteRenderer = GetComponent<SpriteRenderer>();
		if (_spriteRenderer == null)
			_spriteRenderer = GetComponentInChildren<SpriteRenderer>();

		_spriteResolver = GetComponent<SpriteResolver>();
		if (_spriteResolver == null)
			_spriteResolver = GetComponentInChildren<SpriteResolver>();

		_light = GetComponent<Light2D>();
		_entityAnimator = GetComponentInParent<EntityAnimator>();

		// 2. Start hidden so any serialized prefab sprite never flashes on spawn
		HideParticleVisual();
	}

	private void OnEnable()
	{
		if (_entityAnimator != null)
			_entityAnimator.OnAnimationCanceled += HandleAnimationCanceled;
	}

	private void LateUpdate()
	{
		if (_spriteRenderer == null)
			return;

		// 1. Hide particles whenever the entity is not actively playing a particle-enabled attack state
		if (!ShouldShowParticles())
		{
			if (_isShowingParticles || _spriteRenderer.enabled || (_light != null && _light.enabled))
				HideParticleVisual();

			return;
		}

		// 2. Force SpriteResolver to sync once when particles turn on so frame 0 is never stale
		if (!_isShowingParticles && _spriteResolver != null)
			_spriteResolver.ResolveSpriteToSpriteRenderer();

		_isShowingParticles = true;

		// 3. Show the particle sprite and keep the Light2D cookie synchronized
		bool hasSprite = _spriteRenderer.sprite != null;
		if (_spriteRenderer.enabled != hasSprite)
			_spriteRenderer.enabled = hasSprite;

		if (_light == null)
			return;

		if (_light.lightCookieSprite != _spriteRenderer.sprite)
			_light.lightCookieSprite = _spriteRenderer.sprite;

		if (_light.enabled != hasSprite)
			_light.enabled = hasSprite;
	}

	private void OnDisable()
	{
		if (_entityAnimator != null)
			_entityAnimator.OnAnimationCanceled -= HandleAnimationCanceled;

		HideParticleVisual();
	}

	#endregion

	#region HELPERS

	private bool ShouldShowParticles()
	{
		// 1. Require an active attack animation on the parent EntityAnimator
		if (_entityAnimator == null || !_entityAnimator.IsAttackAnimationActive || _entityAnimator.Animator == null)
			return false;

		// 2. Keep particles hidden while transitioning between Animator states
		Animator animator = _entityAnimator.Animator;
		if (animator.IsInTransition(0))
			return false;

		// 3. Allow particles only when the Animator is in a state whose clips animate Particles
		int stateHash = animator.GetCurrentAnimatorStateInfo(0).shortNameHash;
		if (stateHash == _heavyAttackStateHash) return _enableOnHeavyAttack;
		if (stateHash == _mediumAttackStateHash) return _enableOnMediumAttack;
		if (stateHash == _lightAttackStateHash) return _enableOnLightAttack;

		return false;
	}

	private void HideParticleVisual()
	{
		_isShowingParticles = false;

		if (_spriteRenderer != null)
			_spriteRenderer.enabled = false;

		if (_light != null)
		{
			_light.enabled = false;
			_light.lightCookieSprite = null;
		}
	}

	#endregion
}
