using System;
using UnityEngine;
/// <summary>
/// Modifies a top-level SkillStat on a SkillDataInstance (e.g., DamageBase, Cooldown, MpCost, CastTime).
/// </summary>
[Serializable]
public class ModifierSkillStat : ModifierSkillBase
{
	[Header("Stat Modification")]
	[SerializeField] private SkillStat _skillStat;
	[SerializeField] private StatModificationOperation _operation;
	[SerializeField] private float _value;

	public override int CompilationPriority => GetOperationPriority(_operation);

	public override void ApplyModifier(SkillDataInstance skillDataInstance)
	{
		if (skillDataInstance == null)
		{
			Debug.LogWarning("[ModifierSkillStat] Stat modification failed: SkillDataInstance is null.");
			return;
		}

		switch (_operation)
		{
		case StatModificationOperation.Set:
			skillDataInstance.SetStat(_skillStat, _value);
			break;
		case StatModificationOperation.Add:
			skillDataInstance.AddToStat(_skillStat, _value);
			break;
		case StatModificationOperation.Multiply:
			skillDataInstance.MultiplyStat(_skillStat, _value);
			break;
		default:
			Debug.LogWarning($"[ModifierSkillStat] Unhandled StatModificationOperation: {_operation}");
			break;
		}
	}
}

public enum StatModificationOperation
{
	Set,
	Add,
	Multiply
}
