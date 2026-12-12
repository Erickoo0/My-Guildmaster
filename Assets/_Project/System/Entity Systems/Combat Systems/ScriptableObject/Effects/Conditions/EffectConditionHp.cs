using System;
using UnityEngine;
/// <summary>
/// Checks the User's or Target's HP against a flat Value or normalized percentage (0.0 to 1.0).
/// </summary>
[Serializable]
public class EffectConditionHp : EffectCondition
{
	/// <summary>
	/// Selects whose Health component is evaluated by this condition.
	/// </summary>
	public enum HpContext
	{
		User,
		Target
	}

	/// <summary>
	/// Selects whether HP is compared as a flat amount or normalized percentage.
	/// </summary>
	public enum HpValueMode
	{
		Flat,
		Percentage
	}

	[Header("Condition Settings")]
	[field: SerializeField] public HpContext Context { get; private set; } = HpContext.Target;
	[field: SerializeField] public HpValueMode ValueMode { get; private set; } = HpValueMode.Percentage;
	[field: SerializeField] public ComparisonOperation Operation { get; private set; } = ComparisonOperation.LessThan;
	[field: SerializeField] public float Value { get; private set; } = 0.5f;

	/// <summary>
	/// Evaluates the subject's current HP against the configured threshold.
	/// </summary>
	public override bool Evaluate(EffectPayload payload)
	{
		// 1. Resolve the subject GameObject based on context
		GameObject subject = Context == HpContext.Target ? payload.Target : payload.User;
		if (subject == null) return false;

		// 2. Retrieve the subject's Health component
		if (!subject.TryGetComponent(out IStatProvider statProvider) || statProvider.EntityHealth == null)
			return false;

		Health health = statProvider.EntityHealth;

		// 3. Compute flat or normalized HP safely and compare against threshold
		float currentValue;
		if (ValueMode == HpValueMode.Flat)
		{
			currentValue = health.HpCurrent;
		} else
		{
			if (health.HpMax <= 0f) return false;
			currentValue = health.HpCurrent/health.HpMax;
		}

		return Compare(currentValue, Value, Operation);
	}

	/// <summary>
	/// Returns a clone of this HP condition.
	/// </summary>
	public override EffectCondition Clone()
	{
		return new EffectConditionHp
		{
			Context = Context,
			ValueMode = ValueMode,
			Operation = Operation,
			Value = Value
		};
	}
}
