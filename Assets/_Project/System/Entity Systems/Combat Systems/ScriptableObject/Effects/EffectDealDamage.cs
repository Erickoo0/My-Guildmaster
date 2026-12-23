using System;
using UnityEngine;
/// <summary>
/// Deals combat damage and knockback to the payload target's IDamagable receiver.
/// </summary>
[Serializable]
public class EffectDealDamage : Effect
{

	[Header("Damage Settings")]
	[field: SerializeField] public bool BonusHit { get; private set; } = false;
	[field: SerializeField] public float InvulnerableTimer { get; private set; } = 0.4f;
	[Tooltip("Multiplier on the cast's SkillPower. Use 1.0 for normal hits, <1.0 for multi-hit/AoE splinters (e.g., 0.5 explosion).")]
	[field: SerializeField] public float SkillDamageMultiplier { get; private set; } = 1f;

	[Header("Impact & Knockback Settings")]
	[field: SerializeField] public KnockbackTier KnockbackTier { get; private set; } = KnockbackTier.Light;
	[Tooltip("Scales the knockback force of Medium/Heavy tiers (can be modified by Skill Tree nodes).")]
	[field: SerializeField] public float KnockbackForceMultiplier { get; private set; } = 1f;

	/// <summary>
	/// Resolves the target's IDamagable component and delivers the scaled DamageData packet
	/// including the skill's unified ElementType and skill-tree Crit bonuses.
	/// </summary>
	public override bool Execute(EffectPayload effectPayload)
	{
		// 1. Validate the target and resolve its IDamagable receiver
		if (effectPayload.Target == null)
			return false;

		IDamagable target = effectPayload.Target.GetComponentInParent<IDamagable>();
		if (target == null)
			return false;

		// 2. Compute raw scaled damage and resolve element + skill-tree crit bonuses from SkillDataInstance
		float rawDamage = effectPayload.SkillDamageBase*SkillDamageMultiplier;

		SkillDataInstance skill = effectPayload.SkillDataInstance;
		ElementType resolvedElement = skill != null ? skill.Element : ElementType.Physical;
		float critChanceBonus = skill != null ? skill.CritChanceBonus : 0f;
		float critDamageBonus = skill != null ? skill.CritDamageBonus : 0f;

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
			Type = resolvedElement,
			Source = effectPayload.User,
			IsBonusHit = BonusHit || effectPayload.IsBonusHit,
			InvulnerableTimer = InvulnerableTimer,
			CritChanceBonus = critChanceBonus,
			CritDamageBonus = critDamageBonus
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
			InvulnerableTimer = InvulnerableTimer,
			BonusHit = BonusHit,
			SkillDamageMultiplier = SkillDamageMultiplier,
			KnockbackTier = KnockbackTier,
			KnockbackForceMultiplier = KnockbackForceMultiplier
		};
	}
}
