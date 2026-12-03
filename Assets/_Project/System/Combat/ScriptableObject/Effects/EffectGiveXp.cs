using System;
using UnityEngine;
/// <summary>
/// Grants experience points to the target's Level component.
/// </summary>
[Serializable]
public class EffectGiveXp : Effect
{
	[field: SerializeField] public int Amount { get; private set; }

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

	public override Effect Clone()
	{
		return new EffectGiveXp
		{
			Amount = Amount
		};
	}
}
