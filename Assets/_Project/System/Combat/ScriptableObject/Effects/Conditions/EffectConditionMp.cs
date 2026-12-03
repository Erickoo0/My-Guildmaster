using System;
using UnityEngine;
/// <summary>
/// Checks the User's or Target's MP against a flat value or normalized percentage (0.0 to 1.0).
/// </summary>
[Serializable]
public class EffectConditionMp : EffectCondition
{
	public enum MpContext { User, Target }

	public enum MpValueMode { Flat, Percentage }

	[field: SerializeField] public MpContext Context { get; private set; } = MpContext.Target;
	[field: SerializeField] public MpValueMode ValueMode { get; private set; } = MpValueMode.Percentage;
	[field: SerializeField] public ComparisonOperation Operation { get; private set; } = ComparisonOperation.LessThan;
	[field: SerializeField] public float Value { get; private set; } = 0.5f;

	public override bool Evaluate(EffectPayload payload)
	{
		// 1. Resolve the subject GameObject based on context
		GameObject subject = Context == MpContext.Target ? payload.Target : payload.User;
		if (subject == null) return false;

		// 2. Retrieve the subject's Mana component
		if (!subject.TryGetComponent(out IStatProvider statProvider) || statProvider.EntityMana == null)
			return false;

		Mana mana = statProvider.EntityMana;

		// 3. Compute flat or normalized MP safely and compare against threshold
		float currentValue;
		if (ValueMode == MpValueMode.Flat)
		{
			currentValue = mana.MpCurrent;
		} else
		{
			if (mana.MpMax <= 0f) return false;
			currentValue = mana.MpCurrent/mana.MpMax;
		}

		return Compare(currentValue, Value, Operation);
	}

	public override EffectCondition Clone()
	{
		return new EffectConditionMp
		{
			Context = Context,
			ValueMode = ValueMode,
			Operation = Operation,
			Value = Value
		};
	}
}
