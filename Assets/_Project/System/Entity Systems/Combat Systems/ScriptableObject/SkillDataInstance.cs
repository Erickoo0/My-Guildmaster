using System.Collections.Generic;
using UnityEngine;
/// <summary>
/// Runtime instance of a SkillData blueprint holding mutable stats and cloned effects.
/// Skill-tree modifiers mutate this instance without affecting the shared ScriptableObject asset.
/// </summary>
public class SkillDataInstance
{
	private readonly SkillData _skillDataSource;
	private readonly Dictionary<SkillStat, float> _skillStatDictionary;

	public SkillDataInstance(SkillData skillDataSource, Dictionary<SkillStat, float> skillStatDictionary, List<Effect> clonedEffectsList)
	{
		_skillDataSource = skillDataSource;
		_skillStatDictionary = skillStatDictionary ?? new Dictionary<SkillStat, float>();
		EffectsList = clonedEffectsList ?? new List<Effect>();
		AnimationWeight = _skillDataSource != null ? _skillDataSource.AnimationWeight : SkillAnimationWeight.Light;
	}

	public List<Effect> EffectsList { get; private set; }
	public SkillAnimationWeight AnimationWeight { get; private set; }

	// Mutable runtime stats
	public float DamageScalingRatio => Mathf.Max(0f, GetStat(SkillStat.DamageScalingRatio));
	public float SkillDamageBonus => GetStat(SkillStat.SkillDamageBonus);
	public float CritChanceBonus => GetStat(SkillStat.CritChanceBonus);
	public float CritDamageBonus => GetStat(SkillStat.CritDamageBonus);
	public float Cooldown => Mathf.Max(0f, GetStat(SkillStat.Cooldown));
	public float MpCost => Mathf.Max(0f, GetStat(SkillStat.MpCost));
	public float CastTime => Mathf.Max(0f, GetStat(SkillStat.CastTime));
	public bool DisplayCastBar => GetStat(SkillStat.DisplayCastBar) > 0.5f;
	public float CastMoveSpeedMultiplier => Mathf.Clamp01(GetStat(SkillStat.CastMoveSpeedMultiplier));
	public bool IsUninterruptible => GetStat(SkillStat.Uninterruptible) > 0.5f;

	// Immutable blueprint pass-throughs
	public string ID => _skillDataSource != null ? _skillDataSource.ID : string.Empty;
	public string Name => _skillDataSource != null ? _skillDataSource.Name : string.Empty;
	public Sprite Icon => _skillDataSource != null ? _skillDataSource.Icon : null;

	public ElementType Element => _skillDataSource != null ? _skillDataSource.Element : ElementType.Physical;
	public GameObject Prefab => _skillDataSource != null ? _skillDataSource.Prefab : null;
	public List<Requirement> RequirementsList => _skillDataSource != null ? _skillDataSource.RequirementsList : null;
	public float SelectionWeight => _skillDataSource != null ? _skillDataSource.SelectionWeight : 0f;
	public SoundCueSo SoundEffect => _skillDataSource != null ? _skillDataSource.SoundEffect : null;

	#region PUBLIC_API

	/// <summary>
	/// Returns true if all configured RequirementsList on the source SkillData are met for the given context.
	/// </summary>
	public bool AreRequirementsMet(GameObject context) => _skillDataSource != null && _skillDataSource.AreRequirementsMet(context);

	/// <summary>
	/// Gets the Value of a stat, returning the provided default if not present.
	/// </summary>
	public float GetStat(SkillStat stat, float defaultValue = 0f) => _skillStatDictionary.GetValueOrDefault(stat, defaultValue);

	/// <summary>
	/// Sets a stat Value directly.
	/// </summary>
	public void SetStat(SkillStat stat, float value) => _skillStatDictionary[stat] = value;

	/// <summary>
	/// Adds Value to an existing stat, or initializes it if not yet present.
	/// </summary>
	public void AddToStat(SkillStat stat, float value)
	{
		if (_skillStatDictionary.ContainsKey(stat))
			_skillStatDictionary[stat] += value;
		else
			_skillStatDictionary[stat] = value;
	}

	/// <summary>
	/// Multiplies an existing stat Value by the given multiplier.
	/// </summary>
	public void MultiplyStat(SkillStat stat, float multiplier)
	{
		if (_skillStatDictionary.ContainsKey(stat))
			_skillStatDictionary[stat] *= multiplier;
	}

	#endregion
}

/// <summary>
/// Enumeration of all skill stats that can be modified at runtime.
/// IMPORTANT: Always append new values at the end so existing SkillTree assets dont break their indices.
/// </summary>
public enum SkillStat
{
	// Core stats
	DamageScalingRatio = 1,
	Cooldown = 2,
	MpCost = 3,
	CastTime = 4,

	// Hit & UI behavior
	MaxEnemiesHit = 5,
	HitOncePerTarget = 6,
	DestroyOnMaxHits = 7,
	DisplayCastBar = 8, // Treated as bool: > 0.5f = true

	CastMoveSpeedMultiplier = 9,
	Uninterruptible = 10,

	// Damage & Crit brackets
	SkillDamageBonus = 11,
	CritChanceBonus = 12,
	CritDamageBonus = 13
}
