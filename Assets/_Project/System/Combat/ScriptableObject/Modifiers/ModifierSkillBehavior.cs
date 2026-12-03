using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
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
	[SerializeField, EffectFieldSelector("_effectTypeFromList")]
	private string _stackParameter;
	[SerializeField] private float _stackValue;

	[Header("Targeting")]
	[Tooltip("If true, targets a nested effect list (like On-Hit effects) instead of the root skill cast.")]
	[SerializeField] private bool _targetNestedEffect = false;
	[SerializeField, EffectTypeSelector] private string _targetEffectTypeID;

	// Reflection cache
	[NonSerialized] private FieldInfo _cachedStackField;
	[NonSerialized] private string _cachedStackParameter;
	[NonSerialized] private Type _cachedStackType;
	[NonSerialized] private bool _hasAttemptedStackCache;

	public override int CompilationPriority => 0;

	#region MODIFIER_APPLICATION

	public override void ApplyModifier(SkillDataInstance skillDataInstance)
	{
		if (skillDataInstance?.EffectsList == null)
		{
			Debug.LogWarning("[ModifierSkillBehavior] Cannot apply modifier: SkillDataInstance or its EffectsList is null.");
			return;
		}

		// 1. Resolve target effect list (root skill list by default, or nested effect list when configured)
		List<Effect> targetList = skillDataInstance.EffectsList;
		if (_targetNestedEffect && !string.IsNullOrWhiteSpace(_targetEffectTypeID))
		{
			Type parentType = ResolveEffectType(_targetEffectTypeID);
			if (parentType == null)
			{
				Debug.LogWarning($"[ModifierSkillBehavior] Could not resolve nested target effect type '{_targetEffectTypeID}'.");
				return;
			}

			Effect parentEffect = FindEffectRecursive(skillDataInstance.EffectsList, parentType);
			List<Effect> nestedList = parentEffect?.GetNestedEffects();
			if (nestedList == null)
			{
				Debug.LogWarning($"[ModifierSkillBehavior] Could not find nested effects list for '{_targetEffectTypeID}'.");
				return;
			}

			targetList = nestedList;
		}

		// 2. If stack-on-existing is enabled, check whether the primary effect type already exists in the target list
		Effect existingEffect = null;
		if (_stackOnExisting && _effectsList != null && _effectsList.Count > 0 && _effectsList[0] != null)
		{
			Type targetType = _effectsList[0].GetType();
			foreach (Effect effect in targetList)
			{
				if (effect != null && effect.GetType() == targetType)
				{
					existingEffect = effect;
					break;
				}
			}
		}

		// 3. Either stack onto the existing effect or apply the list operation
		if (existingEffect != null)
			StackExistingEffect(existingEffect);
		else
			ApplyOperation(targetList);
	}

	#endregion

	#region EFFECT_OPERATIONS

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

		// 2. Add stack value to the existing effect field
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
