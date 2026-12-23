using System;
using UnityEngine;
using Object = UnityEngine.Object;

/// <summary>
/// Stat or defensive buff category applied by combat effects.
/// </summary>
public enum BuffType
{
	Health = 0,
	Shield = 1,
	Defense = 2,
	Mana = 3,
	Damage = 4,
	CritChance = 5,
	AttackPower = 6,
	PhysicalPower = 7,
	FirePower = 8,
	WaterPower = 9,
	EarthPower = 10,
	AirPower = 11,
	LightPower = 12,
	DarkPower = 13,
	MoveSpeed = 14
}

/// <summary>
/// Applies a buff prefab to the target, or refreshes an existing buff of the same type.
/// </summary>
[Serializable]
public class EffectApplyBuff : Effect
{
	[Header("References")]
	[field: SerializeField] public GameObject Prefab { get; private set; }

	[Header("Buff Settings")]
	[field: SerializeField] public BuffType Type { get; private set; }
	[Tooltip("True = scales Health HoT, Shield, Defense, AttackPower, or Elemental Power off the skill's SkillPower. False = uses BuffBase.")]
	[field: SerializeField] public bool UseSkillPower { get; private set; } = false;
	[Tooltip("Multiplier on the skill's precomputed SkillPower when UseSkillPower is true.")]
	[field: SerializeField] public float SkillPowerMultiplier { get; private set; } = 0f;
	[Tooltip("Flat total for Health/Mana/Shield/Defense/Attack/Elemental buffs, or decimal bonus for Damage/MoveSpeed/CritChance (e.g., 0.25 = +25%).")]
	[field: SerializeField] public float BuffBase { get; private set; }
	[field: SerializeField] public float Duration { get; private set; }

	/// <summary>
	/// Resolves scaled vs. flat buff amount and applies or refreshes the configured buff on the target.
	/// </summary>
	public override bool Execute(EffectPayload payload)
	{
		// 1. Resolve the buff target
		GameObject buffTarget = payload.ResolveTarget();
		if (buffTarget == null) return false;

		// 2. Resolve final buff amount (SkillPower-scaled for eligible spells, BuffBase for consumables and % buffs)
		float resolvedAmount = ResolveBuffAmount(payload);

		// 3. Refresh if a buff of the same type is already active on the target
		Buff[] activeBuffs = buffTarget.GetComponentsInChildren<Buff>();
		foreach (Buff buff in activeBuffs)
		{
			if (buff.Type == Type)
			{
				buff.Refresh(resolvedAmount, Duration);
				return true;
			}
		}

		// 4. Instantiate a new buff prefab and initialize it
		if (Prefab == null)
			return false;

		GameObject buffInstance = Object.Instantiate(Prefab, buffTarget.transform);
		if (buffInstance.TryGetComponent(out Buff buffComponent))
		{
			buffComponent.Setup(buffTarget, Type, resolvedAmount, Duration);
			return true;
		}

		// 5. Clean up the orphaned instance if the prefab lacks a Buff component
		Debug.LogError($"[EffectApplyBuff] Prefab '{Prefab.name}' does not have a Buff component.");
		Object.Destroy(buffInstance);
		return false;
	}

	private float ResolveBuffAmount(EffectPayload payload)
	{
		// Only flat-value buffs should scale off SkillPower; percent/mana buffs always use BuffBase
		bool supportsSkillScaling = Type != BuffType.Mana
			&& Type != BuffType.Damage
			&& Type != BuffType.MoveSpeed
			&& Type != BuffType.CritChance;

		if (UseSkillPower && supportsSkillScaling && (payload.SkillDataInstance != null || payload.SkillDamageBase > 0f))
			return payload.SkillDamageBase * SkillPowerMultiplier;

		return BuffBase;
	}

	/// <summary>
	/// Returns a clone of this buff effect.
	/// </summary>
	public override Effect Clone()
	{
		return new EffectApplyBuff
		{
			Prefab = Prefab,
			Type = Type,
			UseSkillPower = UseSkillPower,
			SkillPowerMultiplier = SkillPowerMultiplier,
			BuffBase = BuffBase,
			Duration = Duration
		};
	}
}
