using System;
using UnityEngine;
/// <summary>
/// Instantly heals (or damages when negative) the target's Health component.
/// </summary>
[Serializable]
public class EffectHpHeal : Effect
{
	[field: SerializeField] public float HpHealBase { get; private set; }

	/// <summary>
	/// Restores or drains HP on the resolved target's Health component.
	/// </summary>
	public override bool Execute(EffectPayload payload)
	{
		// 1. Resolve the heal target and its Health component
		GameObject healTarget = payload.ResolveTarget();
		if (healTarget == null || !healTarget.TryGetComponent(out IStatProvider statProvider))
			return false;

		Health health = statProvider.EntityHealth;
		if (health == null) return false;

		// 2. Apply healing when positive (skip if already at max HP)
		if (HpHealBase > 0f)
		{
			if (health.HpCurrent >= health.HpMax) return false;
			health.HpHealInstant(HpHealBase);
			return true;
		}

		// 3. Apply self-damage / HP drain when negative (skip if already at 0 HP)
		if (HpHealBase < 0f)
		{
			if (health.HpCurrent <= 0f) return false;
			health.HpHealInstant(HpHealBase);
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
			HpHealBase = HpHealBase
		};
	}
}
