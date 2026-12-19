using System.Collections.Generic;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

/// <summary>
/// Static ScriptableObject blueprint defining a skill's base stats, RequirementsList, and effects.
/// Runtime casts and skill-tree modifications operate on cloned SkillDataInstance objects.
/// </summary>
[CreateAssetMenu(fileName = "Skill_Data_", menuName = "Skills/Skill Data")]
public class SkillData : ScriptableObject
{
	[Header("References")]
	public string ID;
	public string Name;
	public Sprite Icon;
	public GameObject Prefab;

	[Header("Animation")]
	public SkillAnimationWeight AnimationWeight = SkillAnimationWeight.Light;

	[Header("Base Stats")]
	public float DamageBase = 0f;
	public DamageScalingStat DamageScalingStat = DamageScalingStat.AttackPower;
	public float DamageScalingRatio = 1f;
	public float CooldownBase = 5f;
	public float MpCostBase = 0f; // Not needed for enemies
	public float CastTimeBase = 1f;

	[Header("Casting Modifiers")]
	public bool CastBarDisplay = true;
	[Tooltip("Movement speed ratio allowed while casting.")]
	[Range(0f, 1f)] public float CastMoveSpeedMultiplierBase = 0f;
	public bool IsUninterruptibleBase = false;

	[Header("Game Feel Settings")]
	public SoundCueSo SoundEffect;

	[Header("Behavior Settings")]
	[SerializeReference, SubclassSelector] public List<Effect> EffectsList = new List<Effect>();
	[SerializeReference, SubclassSelector] public List<Requirement> RequirementsList = new List<Requirement>();

	[Header("Selection Settings")]
	public float SelectionWeight = 10f;

	#region UNITY_LIFECYCLE

#if UNITY_EDITOR
	protected void OnValidate()
	{
		if (ID != name)
		{
			ID = name;
			EditorUtility.SetDirty(this);
		}
	}
#endif

	#endregion

	#region PUBLIC_API

	/// <summary>
	/// Returns true if all configured RequirementsList for this skill are satisfied by the given context.
	/// </summary>
	public bool AreRequirementsMet(GameObject context)
	{
		// 1. Skills without RequirementsList are always usable
		if (RequirementsList == null || RequirementsList.Count == 0)
			return true;

		// 2. Verify every configured requirement
		foreach (Requirement requirement in RequirementsList)
		{
			if (requirement == null) continue;
			if (!requirement.IsMet(context))
				return false;
		}

		return true;
	}

	/// <summary>
	/// Creates a mutable runtime SkillDataInstance with copied base stats and cloned effects.
	/// </summary>
	public SkillDataInstance CreateSkillDataInstance()
	{
		// 1. Build the mutable base stat dictionary
		Dictionary<SkillStat, float> statsBase = new Dictionary<SkillStat, float>
		{
			{
				SkillStat.DamageBase, DamageBase
			},
			{
				SkillStat.DamageScalingRatio, DamageScalingRatio
			},
			{
				SkillStat.Cooldown, CooldownBase
			},
			{
				SkillStat.MpCost, MpCostBase
			},
			{
				SkillStat.CastTime, CastTimeBase
			},
			{
				SkillStat.DisplayCastBar, CastBarDisplay ? 1f : 0f
			},
			{
				SkillStat.CastMoveSpeedMultiplier, CastMoveSpeedMultiplierBase
			},
			{
				SkillStat.Uninterruptible, IsUninterruptibleBase ? 1f : 0f
			}
		};

		// 2. Clone the skill's effect list so runtime modifiers never mutate this asset
		List<Effect> effectsClonedList = new List<Effect>();
		if (EffectsList != null)
		{
			foreach (Effect effect in EffectsList)
			{
				if (effect != null)
					effectsClonedList.Add(effect.Clone());
			}
		}

		// 3. Construct and return the runtime instance
		return new SkillDataInstance(this, statsBase, effectsClonedList);
	}

	#endregion
}
