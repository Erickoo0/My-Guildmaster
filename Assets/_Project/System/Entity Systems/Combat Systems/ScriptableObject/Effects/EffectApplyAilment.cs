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
	[Tooltip("For Burn: Damage per tick. For Chill/Shock/Slow: The multiplier. For Freeze: Unused.")]
	[field: SerializeField] public float Potency { get; private set; }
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

		// 2. Refresh or stack if an ailment of the same type is already active on the target
		Ailment[] activeAilments = target.GetComponentsInChildren<Ailment>();
		foreach (Ailment ailment in activeAilments)
		{
			if (ailment.Type == Type)
			{
				if (PotencyStack > 0f)
					ailment.StackPotency(PotencyStack, Duration);
				else
					ailment.RefreshAilment(Potency, Duration);

				return true;
			}
		}

		// 3. Instantiate a new ailment prefab and initialize it
		if (Prefab == null) return false;

		GameObject ailmentInstance = Object.Instantiate(Prefab, target.transform);
		if (ailmentInstance.TryGetComponent(out Ailment ailmentComponent))
		{
			ailmentComponent.Setup(Type, Potency, Duration, target, effectPayload);
			return true;
		}

		// 4. Clean up the orphaned instance if the prefab lacks an Ailment component
		Debug.LogError($"[EffectApplyAilment] Prefab '{Prefab.name}' does not have an Ailment component.");
		Object.Destroy(ailmentInstance);
		return false;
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
			Potency = Potency,
			Duration = Duration,
			PotencyStack = PotencyStack
		};
	}
}
