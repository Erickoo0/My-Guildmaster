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
	[field: SerializeField] public float InvulnerableTimer { get; private set; } = 0.4f;
	[field: SerializeField] public bool BonusHit { get; private set; } = false;
	[Tooltip("If true, uses the skill's pre-computed BaseSkillDamage instead of Amount.")]
	[field: SerializeField] public bool UseSkillBaseDamage { get; private set; } = true;
	[Tooltip("Multiplier on BaseSkillDamage. Useful for explosions for example.")]
	[field: SerializeField] public float SkillDamageMultiplier { get; private set; } = 1f;

	[Header("Impact & Knockback Settings")]
	[field: SerializeField] public KnockbackTier KnockbackTier { get; private set; } = KnockbackTier.Light;
	[Tooltip("Scales the knockback force of Medium/Heavy tiers (can be modified by Skill Tree nodes).")]
	[field: SerializeField] public float KnockbackForceMultiplier { get; private set; } = 1f;

	/// <summary>
	/// Resolves the target's IDamagable component and delivers the computed DamageData packet.
	/// </summary>
	public override bool Execute(EffectPayload effectPayload)
	{
		// 1. Validate the target and resolve its IDamagable receiver
		if (effectPayload.Target == null)
			return false;

		IDamagable target = effectPayload.Target.GetComponentInParent<IDamagable>();
		if (target == null)
			return false;

		// 2. Compute raw damage and resolve knockback physics from knockback tier
		float rawDamage = UseSkillBaseDamage
			? effectPayload.SkillDamageBase*SkillDamageMultiplier
			: Amount;

		KnockbackProfile knockbackProfile = CombatImpactPresets.GetKnockbackProfile(KnockbackTier, KnockbackForceMultiplier);

		DamageData data = new DamageData
		{
			Amount = rawDamage,
			Direction = effectPayload.HitDirection,
			ImpactPoint = effectPayload.HitImpactPoint,
			KnockbackTier = KnockbackTier,
			KnockbackForce = knockbackProfile.Force,
			KnockbackDuration = knockbackProfile.Duration,
			KnockbackHeight = knockbackProfile.Height,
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
			KnockbackTier = KnockbackTier,
			KnockbackForceMultiplier = KnockbackForceMultiplier
		};
	}
}
