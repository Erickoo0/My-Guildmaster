using System;
using UnityEngine;
/// <summary>
/// Grants experience points to the target's Level component.
/// </summary>
[Serializable]
public class EffectGiveXp : Effect
{
	[field: SerializeField] public int Amount { get; private set; }

	/// <summary>
	/// Awards the configured XP amount to the resolved target's Level component.
	/// </summary>
	public override bool Execute(EffectPayload payload)
	{
		GameObject target = payload.ResolveTarget();
		if (target == null) return false;

		if (target.TryGetComponent(out IStatProvider statProvider) && statProvider.EntityLevel != null)
		{
			statProvider.EntityLevel.AddExperience(Amount);
			return true;
		}

		return false;
	}

	/// <summary>
	/// Returns a clone of this XP grant effect.
	/// </summary>
	public override Effect Clone()
	{
		return new EffectGiveXp
		{
			Amount = Amount
		};
	}
}
