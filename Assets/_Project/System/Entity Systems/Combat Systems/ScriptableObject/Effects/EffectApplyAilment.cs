using System;
using UnityEngine;
using Object = UnityEngine.Object;

/// <summary>
/// Elemental or control status ailment category applied by combat effects.
/// </summary>
public enum AilmentType
{
	Burn,
	Freeze,
	Chill,
	Shock,
	Slow
}

/// <summary>
/// Applies a status ailment prefab to the target, or refreshes/stacks an existing ailment of the same type.
/// </summary>
[Serializable]
public class EffectApplyAilment : Effect
{
	[Header("References")]
	[field: SerializeField] public GameObject Prefab { get; private set; }

	[Header("Ailment Settings")]
	[field: SerializeField] public AilmentType Type { get; private set; }
	[Tooltip("For Burn: true = Potency & PotencyStack scale off SkillPower (e.g., 0.15 = 15% SkillPower/sec). False = flat damage/sec.")]
	[field: SerializeField] public bool UseSkillPower { get; private set; } = true;
	[Tooltip("For Burn: Ratio of SkillPower per tick (if UseSkillPower) or flat damage per tick.\nFor Chill/Slow: Speed multiplier (< 1, e.g., 0.7 = -30% speed).\nFor Shock: Incoming damage multiplier (> 1, e.g., 1.25 = +25% damage taken).\nFor Freeze: Unused.")]
	[field: SerializeField] public float Potency { get; private set; }
	[Tooltip("For Burn: Extra potency added per stack (scaled by SkillPower if UseSkillPower is true).")]
	[field: SerializeField] public float PotencyStack { get; private set; } = 0f;
	[field: SerializeField] public float Duration { get; private set; }

	/// <summary>
	/// Applies, refreshes, or stacks the configured ailment on the resolved target.
	/// </summary>
	public override bool Execute(EffectPayload effectPayload)
	{
		// 1. Resolve the ailment target
		GameObject target = effectPayload.ResolveTarget();
		if (target == null) return false;

		// 2. Resolve Burn scaling from SkillPower (and caster outgoing DamageMultiplier) when enabled
		ResolvePotency(effectPayload, out float resolvedPotency, out float resolvedPotencyStack);

		// 3. Refresh or stack if an ailment of the same type is already active on the target
		Ailment[] activeAilments = target.GetComponentsInChildren<Ailment>();
		foreach (Ailment ailment in activeAilments)
		{
			if (ailment.Type == Type)
			{
				if (resolvedPotencyStack > 0f)
					ailment.StackPotency(resolvedPotencyStack, Duration);
				else
					ailment.RefreshAilment(resolvedPotency, Duration);

				return true;
			}
		}

		// 4. Instantiate a new ailment prefab and initialize it
		if (Prefab == null) return false;

		GameObject ailmentInstance = Object.Instantiate(Prefab, target.transform);
		if (ailmentInstance.TryGetComponent(out Ailment ailmentComponent))
		{
			ailmentComponent.Setup(Type, resolvedPotency, Duration, target, effectPayload);
			return true;
		}

		// 5. Clean up the orphaned instance if the prefab lacks an Ailment component
		Debug.LogError($"[EffectApplyAilment] Prefab '{Prefab.name}' does not have an Ailment component.");
		Object.Destroy(ailmentInstance);
		return false;
	}

	private void ResolvePotency(EffectPayload effectPayload, out float resolvedPotency, out float resolvedPotencyStack)
	{
		resolvedPotency = Potency;
		resolvedPotencyStack = PotencyStack;

		if (Type != AilmentType.Burn || !UseSkillPower)
			return;

		if (effectPayload.SkillDataInstance == null && effectPayload.SkillDamageBase <= 0f)
			return;

		// Snapshot SkillPower and caster's outgoing damage buffs at cast time so Burn still ticks if caster dies
		float scaledBase = effectPayload.SkillDamageBase;
		if (effectPayload.User != null && effectPayload.User.TryGetComponent(out IStatProvider userStatProvider))
			scaledBase = DamageCalculator.ApplyBonusDamageMultipliers(scaledBase, userStatProvider);

		resolvedPotency = scaledBase*Potency;
		resolvedPotencyStack = scaledBase*PotencyStack;
	}

	/// <summary>
	/// Returns a clone of this ailment effect.
	/// </summary>
	public override Effect Clone()
	{
		return new EffectApplyAilment
		{
			Prefab = Prefab,
			Type = Type,
			UseSkillPower = UseSkillPower,
			Potency = Potency,
			Duration = Duration,
			PotencyStack = PotencyStack
		};
	}
}
