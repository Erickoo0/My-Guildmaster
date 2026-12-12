using System.Collections.Generic;
using UnityEngine;
/// <summary>
/// Base collision detector for combat skills and projectiles.
/// Builds an EffectPayload on valid impacts and executes the skill's effect pipeline.
/// </summary>
public abstract class HitBox : MonoBehaviour
{

	private static int _collisionsLayer = -1;
	[Header("References")]
	[HideInInspector] public Collider2D EntityCollider;

	[Header("Base Settings")]
	public LayerMask VictimLayer;

	private CombatContext _combatContext;
	private HitBoxSettings _hitBoxSettings;
	private bool _isHitBoxEnabled;
	private bool _isSetup;
	private int _remainingHits;

	public bool EnableHitBox
	{
		get => _isHitBoxEnabled;
		set
		{
			_isHitBoxEnabled = value;
			if (EntityCollider != null)
				EntityCollider.enabled = value;
		}
	}

	#region PUBLIC_API

	/// <summary>
	/// Initializes this hitbox with the cast context and hit behavior settings.
	/// </summary>
	public virtual void Setup(CombatContext combatContext, HitBoxSettings hitBoxSettings)
	{
		_combatContext = combatContext;
		_hitBoxSettings = hitBoxSettings;

		// Copy hit budget locally so shared settings are not mutated
		_remainingHits = _hitBoxSettings.MaxEnemiesHit;
		_hitBoxSettings.InheritedTargetsList ??= new HashSet<IDamagable>();
		_isSetup = true;
	}

	#endregion

	#region LIFECYCLE

	protected virtual void Awake()
	{
		EntityCollider = GetComponent<Collider2D>();

		if (_collisionsLayer == -1)
			_collisionsLayer = LayerMask.NameToLayer("Collisions");

		if (EntityCollider != null)
			EntityCollider.enabled = _isHitBoxEnabled;
	}

	public void OnTriggerEnter2D(Collider2D other) => OnTriggerStay2D(other);

	public void OnTriggerStay2D(Collider2D other)
	{
		if (!EnableHitBox) return;
		ProcessTarget(other);
	}

	#endregion

	#region PROTECTED_HOOKS

	/// <summary>
	/// Validates a target collider, builds the effect payload, executes effects, and updates hit tracking.
	/// Shared by trigger callbacks and instant AOE overlap queries.
	/// </summary>
	protected bool ProcessTarget(Collider2D other)
	{
		// 1. Validate hitbox setup, collider, and layer filters
		if (!_isSetup || other == null || other.isTrigger) return false;
		if (((1 << other.gameObject.layer) & VictimLayer) == 0) return false;

		// Ignore self-hits when the caster is still alive
		if (_combatContext.User != null && other.transform.root.gameObject == _combatContext.User.transform.root.gameObject)
			return false;

		// 2. Determine whether the collider belongs to a damagable target or a wall
		IDamagable victim = other.GetComponentInParent<IDamagable>();
		bool isWall = _collisionsLayer != -1 && other.gameObject.layer == _collisionsLayer;

		if (victim == null && !isWall) return false;
		if (victim != null && _hitBoxSettings.HitOncePerTarget && _hitBoxSettings.InheritedTargetsList.Contains(victim)) return false;

		// 3. Calculate impact geometry and construct the effect payload
		CalculateImpactPhysics(other, out Vector2 direction, out Vector2 impactPoint);

		EffectPayload effectPayload = new EffectPayload(_combatContext.User)
		{
			Target = other.gameObject,
			TargetPosition = other.transform.position,
			HitDirection = direction,
			HitImpactPoint = impactPoint,
			HitTargets = _hitBoxSettings.InheritedTargetsList,
			SkillDataInstance = _combatContext.SkillDataInstance,
			SkillDamageBase = _combatContext.SkillDamageBase,
			IsBonusHit = _combatContext.IsBonusHit
		};

		// 4. Execute all configured skill effects
		bool hasAnyEffectSucceeded = false;
		if (_combatContext.EffectsList?.Count > 0)
		{
			foreach (Effect effect in _combatContext.EffectsList)
			{
				if (effect != null && effect.Execute(effectPayload))
				{
					hasAnyEffectSucceeded = true;

					// Record the victim immediately so synchronous chained effects (e.g., instant explosions)
					// inherit this target in HitTargets and do not double-hit the direct-hit victim
					if (victim != null)
						_hitBoxSettings.InheritedTargetsList.Add(victim);
				}
			}
		}

		// 5. Handle wall impacts even if damage effects skipped the wall collider
		if (isWall)
		{
			if (hasAnyEffectSucceeded)
				HandlePostHit(other);

			if (_hitBoxSettings.DestroyOnMaxHits)
			{
				EnableHitBox = false;
				Destroy(gameObject);
			}

			return hasAnyEffectSucceeded;
		}

		// 6. Process post-hit callbacks and remaining hit budget
		if (!hasAnyEffectSucceeded) return false;

		HandlePostHit(other);

		if (_remainingHits > 0)
		{
			_remainingHits--;
			if (_remainingHits <= 0)
			{
				EnableHitBox = false;
				if (_hitBoxSettings.DestroyOnMaxHits)
					Destroy(gameObject);
			}
		}

		return true;
	}

	protected abstract void CalculateImpactPhysics(Collider2D other, out Vector2 knockbackDirection, out Vector2 impactPoint);

	protected virtual void HandlePostHit(Collider2D other)
	{}

	#endregion
}
