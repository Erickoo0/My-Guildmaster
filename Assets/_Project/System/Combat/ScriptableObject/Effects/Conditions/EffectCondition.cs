using System;
using UnityEngine;
/// <summary>
/// Comparison operator used when evaluating numeric EffectConditions against a threshold.
/// </summary>
public enum ComparisonOperation
{
	LessThan,
	LessThanOrEqual,
	Equal,
	NotEqual,
	GreaterThanOrEqual,
	GreaterThan
}

/// <summary>
/// Selects which GameObject in an EffectPayload is inspected by a condition.
/// </summary>
public enum EffectConditionContext
{
	User,
	Target
}

/// <summary>
/// Base class for conditional gates evaluated by EffectConditional before running nested effects.
/// </summary>
[Serializable]
public abstract class EffectCondition
{
	/// <summary>
	/// Evaluates whether this condition is satisfied for the given payload.
	/// </summary>
	public abstract bool Evaluate(EffectPayload payload);

	/// <summary>
	/// Clones this condition so runtime skill instances do not share mutable condition data.
	/// </summary>
	public abstract EffectCondition Clone();

	/// <summary>
	/// Compares a current value against a threshold using the configured ComparisonOperation.
	/// </summary>
	protected bool Compare(float current, float threshold, ComparisonOperation operation)
	{
		return operation switch
		{
			ComparisonOperation.LessThan => current < threshold,
			ComparisonOperation.LessThanOrEqual => current <= threshold,
			ComparisonOperation.Equal => Mathf.Approximately(current, threshold),
			ComparisonOperation.NotEqual => !Mathf.Approximately(current, threshold),
			ComparisonOperation.GreaterThanOrEqual => current >= threshold,
			ComparisonOperation.GreaterThan => current > threshold,
			_ => false
		};
	}
}

/// <summary>
/// Bridge condition that reuses existing Requirement subclasses inside EffectConditional.
/// </summary>
[Serializable]
public class EffectConditionRequirement : EffectCondition
{
	[SerializeReference, SubclassSelector] public Requirement Requirement;
	[field: SerializeField] public EffectConditionContext Context { get; private set; } = EffectConditionContext.User;

	/// <summary>
	/// Evaluates the wrapped Requirement against the configured payload context.
	/// </summary>
	public override bool Evaluate(EffectPayload payload)
	{
		GameObject context = Context == EffectConditionContext.User ? payload.User : payload.Target;
		if (context == null || Requirement == null)
			return false;

		return Requirement.IsMet(context);
	}

	/// <summary>
	/// Returns a shallow clone of this requirement condition.
	/// </summary>
	public override EffectCondition Clone()
	{
		return new EffectConditionRequirement
		{
			Context = Context,
			Requirement = Requirement
		};
	}
}
