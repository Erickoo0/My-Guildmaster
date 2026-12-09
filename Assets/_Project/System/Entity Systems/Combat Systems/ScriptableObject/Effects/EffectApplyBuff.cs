using System;
using UnityEngine;
using Object = UnityEngine.Object;

/// <summary>
/// Stat or defensive buff category applied by combat effects.
/// </summary>
public enum BuffType
{
	Health,
	Mana,
	Damage,
	Shield,
	MoveSpeed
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
	[field: SerializeField] public float Amount { get; private set; }
	[field: SerializeField] public float Duration { get; private set; }

	/// <summary>
	/// Applies or refreshes the configured buff on the resolved target.
	/// </summary>
	public override bool Execute(EffectPayload payload)
	{
		// 1. Resolve the buff target
		GameObject buffTarget = payload.ResolveTarget();
		if (buffTarget == null) return false;

		// 2. Refresh if a buff of the same type is already active on the target
		Buff[] activeBuffs = buffTarget.GetComponentsInChildren<Buff>();
		foreach (Buff buff in activeBuffs)
		{
			if (buff.Type == Type)
			{
				buff.Refresh(Amount, Duration);
				return true;
			}
		}

		// 3. Instantiate a new buff prefab and initialize it
		if (Prefab == null) return false;

		GameObject buffInstance = Object.Instantiate(Prefab, buffTarget.transform);
		if (buffInstance.TryGetComponent(out Buff buffComponent))
		{
			buffComponent.Setup(buffTarget, Type, Amount, Duration);
			return true;
		}

		// 4. Clean up the orphaned instance if the prefab lacks a Buff component
		Debug.LogError($"[EffectApplyBuff] Prefab '{Prefab.name}' does not have a Buff component.");
		Object.Destroy(buffInstance);
		return false;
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
			Amount = Amount,
			Duration = Duration
		};
	}
}
