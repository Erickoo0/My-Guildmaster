using System.Collections.Generic;
using UnityEngine;
/// <summary>
/// Primary data packet carrying the context of a skill cast or impact through the Effect pipeline.
/// </summary>
public struct EffectPayload
{
	// Core context
	public GameObject User;
	public GameObject Target;
	public Vector3 TargetPosition;

	// Hit data
	public Vector2 HitDirection;
	public Vector2 HitImpactPoint;
	public float HitImpact;
	public HashSet<IDamagable> HitTargets;
	public bool IsBonusHit;

	// Skill data
	public SkillDataInstance SkillDataInstance;
	public float SkillDamageBase;

	public EffectPayload(GameObject user) : this()
	{
		User = user;
	}

	/// <summary>
	/// Returns Target if assigned, otherwise falls back to User.
	/// </summary>
	public readonly GameObject ResolveTarget() => Target != null ? Target : User;
}

/// <summary>
/// Carries the compiled runtime cast data from a skill state to projectiles and hitboxes.
/// </summary>
public struct CombatContext
{
	public GameObject User;
	public SkillDataInstance SkillDataInstance;
	public float SkillDamageBase;
	public List<Effect> EffectsList;
	public bool IsBonusHit;
}

/// <summary>
/// Hit-tracking and destruction rules for a HitBox instance.
/// </summary>
public struct HitBoxSettings
{
	public int MaxEnemiesHit;
	public bool HitOncePerTarget;
	public bool DestroyOnMaxHits;
	public float HitImpact;
	public HashSet<IDamagable> InheritedTargetsList;
}

/// <summary>
/// Trajectory parameters used by Projectile to drive linear or arced flight.
/// </summary>
public struct ProjectileFlightData
{
	public Vector3 TargetPosition;
	public float Speed;
	public float Duration;
	public float MaxHeight;
	public AnimationCurve Curve;
	public float Scale;
}

/// <summary>
/// Elemental or physical category of incoming combat damage.
/// </summary>
public enum DamageType { Physical, Fire, Water, Earth, Lightning, Holy, Shadow }

/// <summary>
/// Final damage packet passed into IDamagable.TakeDamage.
/// </summary>
public struct DamageData
{
	public float Amount;
	public Vector2 Direction;
	public Vector2 ImpactPoint;
	public float KnockbackForce;
	public float KnockbackDuration;
	public float KnockbackHeight;
	public DamageType Type;
	public GameObject Source;
	public bool IsBonusHit;
	public float InvulnerableTimer;
}
