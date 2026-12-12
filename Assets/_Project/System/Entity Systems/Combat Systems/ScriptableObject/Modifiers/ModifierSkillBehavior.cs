using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
/// <summary>
/// List mutation operation performed by ModifierSkillBehavior on a skill's effect list.
/// </summary>
public enum BehaviorOperation
{
	Append,
	Prepend,
	InsertAtIndex,
	ReplaceAll,
	Clear
}

/// <summary>
/// Modifies the top-level EffectsList of a SkillDataInstance, or targets a nested effect list
/// (such as projectile impact or explosion effects) to append, prepend, insert, replace, clear, or stack effects.
/// </summary>
[Serializable]
public class ModifierSkillBehavior : ModifierSkillBase
{
	[Header("Effect Data")]
	[SerializeField] private BehaviorOperation _operation;
	[SerializeReference, SubclassSelector] private List<Effect> _effectsList = new List<Effect>();
	[SerializeField] private int _insertIndex;

	[Header("Stack Behavior")]
	[SerializeField] private bool _stackOnExisting = false;
	[EffectFieldSelector("_effectTypeFromList")]
	[SerializeField] private string _stackParameter;
	[SerializeField] private float _stackValue;

	[Header("Targeting")]
	[Tooltip("If true, targets a nested effect list (like On-Hit effects) instead of the root skill cast.")]
	[SerializeField] private bool _targetNestedEffect = false;
	[EffectTypeSelector]
	[SerializeField] private string _targetEffectTypeID;

	[NonSerialized] private FieldInfo _cachedStackField;
	[NonSerialized] private string _cachedStackParameter;
	[NonSerialized] private Type _cachedStackType;
	[NonSerialized] private bool _hasAttemptedStackCache;

	public override int CompilationPriority => 0;

	#region MODIFIER_APPLICATION

	/// <summary>
	/// Applies the configured list mutation or stacks onto a matching existing effect on the skill instance.
	/// </summary>
	public override void ApplyModifier(SkillDataInstance skillDataInstance)
	{
		if (skillDataInstance?.EffectsList == null)
		{
			Debug.LogWarning("[ModifierSkillBehavior] Cannot apply modifier: SkillDataInstance or its EffectsList is null.");
			return;
		}

		// 1. Resolve target effect list (root skill list or nested effect list)
		List<Effect> targetList = ResolveTargetEffectsList(skillDataInstance);
		if (targetList == null) return;

		// 2. Check for an existing primary effect when stack-on-existing is enabled
		Effect existingEffect = FindExistingEffectOfPrimaryType(targetList);

		// 3. Stack onto the existing effect or apply the configured list operation
		if (existingEffect != null)
			StackExistingEffect(existingEffect);
		else
			ApplyOperation(targetList);
	}

	#endregion

	#region EFFECT_OPERATIONS

	private List<Effect> ResolveTargetEffectsList(SkillDataInstance skillDataInstance)
	{
		if (!_targetNestedEffect || string.IsNullOrWhiteSpace(_targetEffectTypeID))
			return skillDataInstance.EffectsList;

		Type parentType = ResolveEffectType(_targetEffectTypeID);
		if (parentType == null)
		{
			Debug.LogWarning($"[ModifierSkillBehavior] Could not resolve nested target effect type '{_targetEffectTypeID}'.");
			return null;
		}

		Effect parentEffect = FindEffectRecursive(skillDataInstance.EffectsList, parentType);
		List<Effect> nestedList = parentEffect?.GetNestedEffects();
		if (nestedList == null)
		{
			Debug.LogWarning($"[ModifierSkillBehavior] Could not find nested effects list for '{_targetEffectTypeID}'.");
			return null;
		}

		return nestedList;
	}

	private Effect FindExistingEffectOfPrimaryType(List<Effect> targetList)
	{
		if (!_stackOnExisting || _effectsList == null || _effectsList.Count == 0 || _effectsList[0] == null)
			return null;

		Type targetType = _effectsList[0].GetType();
		foreach (Effect effect in targetList)
		{
			if (effect != null && effect.GetType() == targetType)
				return effect;
		}

		return null;
	}

	private void ApplyOperation(List<Effect> targetList)
	{
		switch (_operation)
		{
		case BehaviorOperation.Append:
			targetList.AddRange(Effect.CloneList(_effectsList));
			break;
		case BehaviorOperation.Prepend:
			targetList.InsertRange(0, Effect.CloneList(_effectsList));
			break;
		case BehaviorOperation.InsertAtIndex:
			int index = Mathf.Clamp(_insertIndex, 0, targetList.Count);
			targetList.InsertRange(index, Effect.CloneList(_effectsList));
			break;
		case BehaviorOperation.ReplaceAll:
			targetList.Clear();
			targetList.AddRange(Effect.CloneList(_effectsList));
			break;
		case BehaviorOperation.Clear:
			targetList.Clear();
			break;
		default:
			Debug.LogWarning($"[ModifierSkillBehavior] Unhandled BehaviorOperation: {_operation}");
			break;
		}
	}

	private void StackExistingEffect(Effect existingEffect)
	{
		if (existingEffect == null || string.IsNullOrWhiteSpace(_stackParameter)) return;

		Type targetType = existingEffect.GetType();

		// 1. Resolve and cache the stackable field, invalidating if inspector fields changed
		if (!_hasAttemptedStackCache || _cachedStackType != targetType || _cachedStackParameter != _stackParameter)
		{
			_hasAttemptedStackCache = true;
			_cachedStackType = targetType;
			_cachedStackParameter = _stackParameter;
			_cachedStackField = FindFieldRecursive(targetType, _stackParameter);

			if (_cachedStackField == null)
			{
				Debug.LogWarning($"[ModifierSkillBehavior] Stack mode could not find field '{_stackParameter}' on '{targetType.Name}'.");
				return;
			}

			if (_cachedStackField.FieldType != typeof(float) && _cachedStackField.FieldType != typeof(int))
			{
				Debug.LogWarning($"[ModifierSkillBehavior] Stack field '{_stackParameter}' on '{targetType.Name}' must be float or int.");
				_cachedStackField = null;
				return;
			}
		}

		if (_cachedStackField == null) return;

		// 2. Add stack Value to the existing effect field
		if (_cachedStackField.FieldType == typeof(float))
		{
			float currentValue = (float)_cachedStackField.GetValue(existingEffect);
			_cachedStackField.SetValue(existingEffect, currentValue + _stackValue);
		} else if (_cachedStackField.FieldType == typeof(int))
		{
			int currentValue = (int)_cachedStackField.GetValue(existingEffect);
			_cachedStackField.SetValue(existingEffect, currentValue + Mathf.RoundToInt(_stackValue));
		}
	}

	#endregion
}
