using System;
using UnityEngine;
/// <summary>
/// Instantly heals (or damages when negative) the target's Health component.
/// </summary>
[Serializable]
public class EffectHpHeal : Effect
{
	[Header("Heal Scaling")]
	[field: SerializeField] public bool UseSkillPower { get; private set; } = false;
	[Tooltip("Multiplier on the skill's precomputed SkillPower when UseSkillPower is true (1.0 = full SkillPower).")]
	[field: SerializeField] public float SkillPowerMultiplier { get; private set; } = 1f;
	[Tooltip("Amount of HP to heal if 'UseSkillPower' is set to false")]
	[field: SerializeField] public float HpHealBase { get; private set; }

	/// <summary>
	/// Resolves either flat HpHealBase or scaled SkillPower and applies it to the target's Health component.
	/// </summary>
	public override bool Execute(EffectPayload payload)
	{
		// 1. Resolve the heal target and its Health component
		GameObject healTarget = payload.ResolveTarget();
		if (healTarget == null || !healTarget.TryGetComponent(out IStatProvider statProvider))
			return false;

		Health health = statProvider.EntityHealth;
		if (health == null) return false;

		// 2. Resolve final heal amount (SkillPower for spells when UseSkillPower is enabled, flat HpHealBase for items)
		float resolvedAmount = UseSkillPower && (payload.SkillDataInstance != null || payload.SkillDamageBase > 0f)
			? payload.SkillDamageBase*SkillPowerMultiplier
			: HpHealBase;

		// 3. Apply healing when positive (skip if already at max HP)
		if (resolvedAmount > 0f)
		{
			if (health.HpCurrent >= health.HpMax)
				return false;

			health.HpHealInstant(resolvedAmount);
			return true;
		}

		// 4. Apply self-damage / HP drain when negative (skip if already at 0 HP)
		if (resolvedAmount < 0f)
		{
			if (health.HpCurrent <= 0f)
				return false;

			health.HpHealInstant(resolvedAmount);
			return true;
		}

		return false;
	}

	/// <summary>
	/// Returns a clone of this HP heal effect.
	/// </summary>
	public override Effect Clone()
	{
		return new EffectHpHeal
		{
			UseSkillPower = UseSkillPower,
			SkillPowerMultiplier = SkillPowerMultiplier,
			HpHealBase = HpHealBase
		};
	}
}
