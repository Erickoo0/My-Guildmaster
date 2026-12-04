using System;
using UnityEngine;
/// <summary>
/// Deals combat damage and knockback to the payload target's IDamagable receiver.
/// </summary>
[Serializable]
public class EffectDealDamage : Effect
{
	[Header("Damage Settings")]
	[field: SerializeField] public float Amount { get; private set; }
	[field: SerializeField] public DamageType Type { get; private set; }
	[field: SerializeField] public float InvulnerableTimer { get; private set; } = 0.5f;
	[field: SerializeField] public bool BonusHit { get; private set; } = false;
	[Tooltip("If true, uses the skill's pre-computed BaseSkillDamage instead of Amount.")]
	[field: SerializeField] public bool UseSkillBaseDamage { get; private set; } = true;
	[Tooltip("Multiplier on BaseSkillDamage. Useful for explosions for example.")]
	[field: SerializeField] public float SkillDamageMultiplier { get; private set; } = 1f;

	[Header("Knockback Settings")]
	[field: SerializeField] public float KnockbackForce { get; private set; } = 10f;
	[field: SerializeField] public float KnockbackDuration { get; private set; } = 0.2f;
	[field: SerializeField] public float KnockbackHeight { get; private set; } = 0.1f;

	/// <summary>
	/// Resolves the target's IDamagable component and delivers the computed DamageData packet.
	/// </summary>
	public override bool Execute(EffectPayload effectPayload)
	{
		// 1. Validate the target and resolve its IDamagable receiver
		if (effectPayload.Target == null) return false;

		IDamagable target = effectPayload.Target.GetComponentInParent<IDamagable>();
		if (target == null) return false;

		// 2. Compute raw damage and construct the damage payload
		float rawDamage = UseSkillBaseDamage
			? effectPayload.SkillDamageBase*SkillDamageMultiplier
			: Amount;

		DamageData data = new DamageData
		{
			Amount = rawDamage,
			Direction = effectPayload.HitDirection,
			ImpactPoint = effectPayload.HitImpactPoint,
			KnockbackForce = KnockbackForce,
			KnockbackDuration = KnockbackDuration,
			KnockbackHeight = KnockbackHeight,
			Type = Type,
			Source = effectPayload.User,
			IsBonusHit = BonusHit || effectPayload.IsBonusHit,
			InvulnerableTimer = InvulnerableTimer
		};

		// 3. Deliver damage to the target
		target.TakeDamage(data);
		return true;
	}

	/// <summary>
	/// Returns a clone of this damage effect.
	/// </summary>
	public override Effect Clone()
	{
		return new EffectDealDamage
		{
			Amount = Amount,
			Type = Type,
			InvulnerableTimer = InvulnerableTimer,
			BonusHit = BonusHit,
			UseSkillBaseDamage = UseSkillBaseDamage,
			SkillDamageMultiplier = SkillDamageMultiplier,
			KnockbackForce = KnockbackForce,
			KnockbackDuration = KnockbackDuration,
			KnockbackHeight = KnockbackHeight
		};
	}
}
