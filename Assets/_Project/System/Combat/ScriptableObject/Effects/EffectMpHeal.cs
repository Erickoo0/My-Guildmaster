using System;
using UnityEngine;
/// <summary>
/// Instantly restores (or drains when negative) the target's Mana component.
/// </summary>
[Serializable]
public class EffectMpHeal : Effect
{
	[field: SerializeField] public float MpHealBase { get; private set; }

	/// <summary>
	/// Restores or drains MP on the resolved target's Mana component.
	/// </summary>
	public override bool Execute(EffectPayload payload)
	{
		// 1. Resolve the target and its Mana component
		GameObject healTarget = payload.ResolveTarget();
		if (healTarget == null || !healTarget.TryGetComponent(out IStatProvider statProvider))
			return false;

		Mana mana = statProvider.EntityMana;
		if (mana == null) return false;

		// 2. Restore mana when positive (skip if already at max MP)
		if (MpHealBase > 0f)
		{
			if (mana.MpCurrent >= mana.MpMax) return false;
			mana.MpHealInstant(MpHealBase);
			return true;
		}

		// 3. Drain mana when negative (skip if already at 0 MP)
		if (MpHealBase < 0f)
		{
			if (mana.MpCurrent <= 0f) return false;
			mana.MpHealInstant(MpHealBase);
			return true;
		}

		return false;
	}

	/// <summary>
	/// Returns a clone of this MP heal effect.
	/// </summary>
	public override Effect Clone()
	{
		return new EffectMpHeal
		{
			MpHealBase = MpHealBase
		};
	}
}
