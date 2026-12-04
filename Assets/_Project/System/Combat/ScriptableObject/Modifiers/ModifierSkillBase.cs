using System;
using System.Collections.Generic;
using System.Reflection;
/// <summary>
/// Base class for all skill-tree modifiers that mutate a SkillDataInstance during compilation.
/// </summary>
[Serializable]
public abstract class ModifierSkillBase
{
	/// <summary>
	/// Controls deterministic compilation order in SkillTreeCompiler (lower runs first).
	/// Behaviors run at 0, Set at 10, Add at 20, Multiply at 30.
	/// </summary>
	public virtual int CompilationPriority => 0;

	/// <summary>
	/// Applies this modifier's mutation to the compiled SkillDataInstance.
	/// </summary>
	public abstract void ApplyModifier(SkillDataInstance skillDataInstance);

	/// <summary>
	/// Maps a StatModificationOperation to its deterministic compilation priority phase.
	/// </summary>
	protected static int GetOperationPriority(StatModificationOperation operation)
	{
		return operation switch
		{
			StatModificationOperation.Set => 10,
			StatModificationOperation.Add => 20,
			StatModificationOperation.Multiply => 30,
			_ => 20
		};
	}

	/// <summary>
	/// Resolves an Effect subclass Type by name from the game assembly.
	/// </summary>
	protected static Type ResolveEffectType(string typeName)
	{
		if (string.IsNullOrWhiteSpace(typeName)) return null;

		Type resolved = Assembly.GetExecutingAssembly().GetType(typeName);
		return resolved ?? Type.GetType(typeName);
	}

	/// <summary>
	/// Searches the type hierarchy for an instance field matching the given name.
	/// </summary>
	protected static FieldInfo FindFieldRecursive(Type targetType, string fieldName)
	{
		if (targetType == null || string.IsNullOrWhiteSpace(fieldName)) return null;

		const BindingFlags Flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
		while (targetType != null && targetType != typeof(object))
		{
			FieldInfo field = targetType.GetField(fieldName, Flags);
			if (field != null) return field;
			targetType = targetType.BaseType;
		}

		return null;
	}

	/// <summary>
	/// Recursively finds the first Effect matching targetType across a skill's effects and nested effect lists.
	/// </summary>
	protected static Effect FindEffectRecursive(List<Effect> effectsList, Type targetType)
	{
		if (effectsList == null || targetType == null) return null;

		foreach (Effect effect in effectsList)
		{
			if (effect == null) continue;

			if (effect.GetType() == targetType)
				return effect;

			Effect nestedEffect = FindEffectRecursive(effect.GetNestedEffects(), targetType);
			if (nestedEffect != null)
				return nestedEffect;
		}

		return null;
	}
}
