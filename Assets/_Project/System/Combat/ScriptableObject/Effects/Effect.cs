using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
/// <summary>
/// Base class for all composable skill effects executed with an EffectPayload.
/// </summary>
[Serializable]
public abstract class Effect
{
	/// <summary>
	/// Executes this effect using the provided payload and returns whether it succeeded.
	/// </summary>
	public abstract bool Execute(EffectPayload payload);

	/// <summary>
	/// Clones this effect so runtime modifiers on SkillDataInstance never mutate the source asset.
	/// </summary>
	public abstract Effect Clone();

	/// <summary>
	/// Returns any nested effects owned by this effect (e.g., projectile impact or conditional effects)
	/// so skill-tree modifiers can traverse and modify them.
	/// </summary>
	public virtual List<Effect> GetNestedEffects() => null;

	/// <summary>
	/// Creates a deep-cloned list of non-null effects from the given source list.
	/// </summary>
	public static List<Effect> CloneList(List<Effect> source)
	{
		List<Effect> clonedList = new List<Effect>();
		if (source == null) return clonedList;

		foreach (Effect effect in source)
		{
			if (effect != null)
				clonedList.Add(effect.Clone());
		}

		return clonedList;
	}

	/// <summary>
	/// Coroutine helper that invokes an action a given number of times with an optional delay between calls.
	/// </summary>
	public static IEnumerator RunEffectSequence(int count, float delay, Action<int> effectAction)
	{
		if (effectAction == null || count <= 0) yield break;

		for (int i = 0; i < count; i++)
		{
			effectAction.Invoke(i);

			if (i < count - 1 && delay > 0f)
				yield return new WaitForSeconds(delay);
		}
	}
}
