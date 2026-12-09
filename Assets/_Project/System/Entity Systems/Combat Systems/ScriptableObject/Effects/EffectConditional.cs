using System;
using System.Collections.Generic;
using UnityEngine;
/// <summary>
/// Executes a nested list of effects only when every attached EffectCondition evaluates to true.
/// </summary>
[Serializable]
public class EffectConditional : Effect
{
	[Header("Conditions")]
	[SerializeReference, SubclassSelector] public List<EffectCondition> ConditionsList = new List<EffectCondition>();

	[Header("Effects")]
	[SerializeReference, SubclassSelector] public List<Effect> EffectsList = new List<Effect>();

	/// <summary>
	/// Evaluates all conditions and runs nested effects if every condition succeeds.
	/// </summary>
	public override bool Execute(EffectPayload payload)
	{
		// 1. Abort if any configured condition fails
		if (ConditionsList != null)
		{
			foreach (EffectCondition condition in ConditionsList)
			{
				if (condition != null && !condition.Evaluate(payload))
					return false;
			}
		}

		// 2. Execute all nested effects and report whether any succeeded
		bool hasAnyEffectSucceeded = false;
		if (EffectsList != null)
		{
			foreach (Effect effect in EffectsList)
			{
				if (effect != null && effect.Execute(payload))
					hasAnyEffectSucceeded = true;
			}
		}

		return hasAnyEffectSucceeded;
	}

	/// <summary>
	/// Returns a deep clone of this conditional effect and its nested conditions and effects.
	/// </summary>
	public override Effect Clone()
	{
		// 1. Clone all conditions
		List<EffectCondition> clonedConditions = new List<EffectCondition>();
		if (ConditionsList != null)
		{
			foreach (EffectCondition condition in ConditionsList)
			{
				if (condition != null)
					clonedConditions.Add(condition.Clone());
			}
		}

		// 2. Return a new conditional with cloned conditions and effects
		return new EffectConditional
		{
			ConditionsList = clonedConditions,
			EffectsList = CloneList(EffectsList)
		};
	}

	/// <summary>
	/// Exposes nested effects so skill-tree modifiers can reach inside the conditional.
	/// </summary>
	public override List<Effect> GetNestedEffects() => EffectsList;
}
