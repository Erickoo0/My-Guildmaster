using System;
using System.Reflection;
using UnityEngine;
/// <summary>
/// Modifies a field on the first matching Effect within a SkillDataInstance (including nested effect lists).
/// </summary>
[Serializable]
public class ModifierSkillEffect : ModifierSkillBase
{
	[Header("Effect Modification")]
	[Tooltip("The ID/Name of the effect class (e.g., 'EffectSpawnProjectile').")]
	[EffectTypeSelector]
	[SerializeField] private string _effectTypeID;
	[Tooltip("The field name inside that effect to modify.")]
	[EffectFieldSelector("_effectTypeID")]
	[SerializeField] private string _effectParameter;
	[SerializeField] private StatModificationOperation _operation;
	[Tooltip("For bool fields: Value >= 1 is true, < 1 is false.")]
	[SerializeField] private float _value;

	[Header("Complex Object Modifications")]
	[Tooltip("Only used if the target field is an AnimationCurve.")]
	[SerializeField] private AnimationCurve _curveValue;
	[NonSerialized] private string _cachedParameterName;
	[NonSerialized] private FieldInfo _cachedTargetField;

	[NonSerialized] private Type _cachedTargetType;
	[NonSerialized] private string _cachedTypeID;
	[NonSerialized] private bool _hasAttemptedCache;

	public override int CompilationPriority => GetOperationPriority(_operation);

	#region MODIFIER_APPLICATION

	/// <summary>
	/// Finds the matching Effect on the skill instance and mutates the configured field.
	/// </summary>
	public override void ApplyModifier(SkillDataInstance skillDataInstance)
	{
		if (skillDataInstance?.EffectsList == null) return;
		if (string.IsNullOrWhiteSpace(_effectTypeID) || string.IsNullOrWhiteSpace(_effectParameter)) return;

		// 1. Resolve and cache reflection metadata once (or re-resolve if inspector values changed)
		if (!_hasAttemptedCache || _cachedTypeID != _effectTypeID || _cachedParameterName != _effectParameter)
			InitializeReflectionCache();

		if (_cachedTargetType == null || _cachedTargetField == null)
			return;

		// 2. Locate the target effect across the skill's root and nested effect lists
		Effect targetEffect = FindEffectRecursive(skillDataInstance.EffectsList, _cachedTargetType);
		if (targetEffect == null)
		{
			Debug.LogWarning($"[ModifierSkillEffect] Skill '{skillDataInstance.ID}' does not have an effect of type '{_effectTypeID}'.");
			return;
		}

		// 3. Apply the configured modification to the resolved field
		ApplyValueToField(targetEffect);
	}

	#endregion

	#region REFLECTION_HELPERS

	private void ApplyValueToField(Effect targetEffect)
	{
		object currentValue = _cachedTargetField.GetValue(targetEffect);
		Type fieldType = _cachedTargetField.FieldType;

		if (fieldType == typeof(float))
		{
			float current = (float)currentValue;
			float newValue = _operation switch
			{
				StatModificationOperation.Set => _value,
				StatModificationOperation.Add => current + _value,
				StatModificationOperation.Multiply => current*_value,
				_ => current
			};
			_cachedTargetField.SetValue(targetEffect, newValue);
		} else if (fieldType == typeof(int))
		{
			int current = (int)currentValue;
			int newValue = _operation switch
			{
				StatModificationOperation.Set => Mathf.RoundToInt(_value),
				StatModificationOperation.Add => current + Mathf.RoundToInt(_value),
				StatModificationOperation.Multiply => Mathf.RoundToInt(current*_value),
				_ => current
			};
			_cachedTargetField.SetValue(targetEffect, newValue);
		} else if (fieldType == typeof(bool))
		{
			if (_operation == StatModificationOperation.Set)
				_cachedTargetField.SetValue(targetEffect, _value >= 1f);
		} else if (fieldType.IsEnum)
		{
			if (_operation == StatModificationOperation.Set)
			{
				int intValue = Mathf.RoundToInt(_value);
				_cachedTargetField.SetValue(targetEffect, Enum.ToObject(fieldType, intValue));
			}
		} else if (fieldType == typeof(AnimationCurve))
		{
			if (_operation == StatModificationOperation.Set && _curveValue != null)
				_cachedTargetField.SetValue(targetEffect, new AnimationCurve(_curveValue.keys));
		}
	}

	/// <summary>
	/// Resolves and caches the target Effect type and FieldInfo once per unique configuration.
	/// </summary>
	private void InitializeReflectionCache()
	{
		_hasAttemptedCache = true;
		_cachedTypeID = _effectTypeID;
		_cachedParameterName = _effectParameter;
		_cachedTargetType = null;
		_cachedTargetField = null;

		// 1. Resolve the Effect subclass type
		_cachedTargetType = ResolveEffectType(_effectTypeID);
		if (_cachedTargetType == null)
		{
			Debug.LogError($"[ModifierSkillEffect] Cannot find class named '{_effectTypeID}'. Make sure spelling is exact.");
			return;
		}

		// 2. Resolve the target field on the type or its base classes
		_cachedTargetField = FindFieldRecursive(_cachedTargetType, _effectParameter);
		if (_cachedTargetField == null)
		{
			Debug.LogError($"[ModifierSkillEffect] Class '{_effectTypeID}' does not have a field named '{_effectParameter}'.");
			return;
		}

		// 3. Validate that the field type is supported
		Type fieldType = _cachedTargetField.FieldType;
		if (fieldType != typeof(float) &&
			fieldType != typeof(int) &&
			fieldType != typeof(bool) &&
			!fieldType.IsEnum &&
			fieldType != typeof(AnimationCurve))
		{
			Debug.LogError($"[ModifierSkillEffect] Field '{_effectParameter}' on '{_effectTypeID}' is not a supported type (float, int, bool, Enum, AnimationCurve).");
			_cachedTargetField = null;
		}
	}

	#endregion
}
