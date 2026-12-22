using System;
using System.Collections.Generic;
using UnityEngine;
/// <summary>
/// Identified any combat or resource stat on an entity that can be modified by Equipment, Buffs, or Ailments
/// </summary>
public enum EntityStatType
{
	MaxHp,
	MaxMp,
	AttackPower,
	Defense,
	CritChance,
	CritDamage,
	DamageDealt,
	DamageTaken,
	MoveSpeed,
	PhysicalPower,
	FirePower,
	WaterPower,
	EarthPower,
	AirPower,
	LightPower,
	DarkPower
}

/// <summary>
/// Controls how a <see cref="StatModifier"/> combines in the formula.
/// FinalStat = (Base + Sum(Flat)) * Max(0, 1 + Sum(Percent)).
/// </summary>
public enum StatModifierMode
{
	Flat,
	Percent
}

/// <summary>
/// Stat modifier registered by Equipment, Buffs, Ailments, or Passives.
/// Allows sources of stats to cleanly add and remove themselves without *=, /= on the base stat.
/// </summary>
public readonly struct StatModifier
{
	public readonly EntityStatType Stat;
	public readonly float Value;
	public readonly StatModifierMode Mode;
	public readonly object Source;

	public StatModifier(EntityStatType stat, float value, StatModifierMode mode, object source)
	{
		Stat = stat;
		Value = value;
		Mode = mode;
		Source = source;
	}
}

/// <summary>
/// Holds an entity's level-scaled base combat stats, elemental powers, critical strike stats,
/// and deterministic runtime StatModifiers (Equipment, Buffs, Ailments).
/// </summary>
public class EntityStats : MonoBehaviour
{
	[Header("Archetype")]
	[Tooltip("Select a preset mob archetype (auto-sets HP, Attack Power, and Base Defense) or Custom to use Inspector overrides (Player / unique bosses).")]
	[SerializeField] private EntityArchetype _archetype = EntityArchetype.Custom;

	[Header("Attack Power Scaling")]
	[SerializeField, Min(0f)] private float _attackPowerLvl1 = 40f;
	[SerializeField, Min(0f)] private float _attackPowerLvl100 = 1000f;

	[Header("Custom Overrides (Used only when Archetype = Custom)")]
	[SerializeField, Min(0.01f)] private float _customHpMultiplier = 1f;
	[SerializeField, Min(0f)] private float _customAttackPowerMultiplier = 1f;

	[Header("Defense & Critical Strike")]
	[Tooltip("Baseline Defense used when Archetype is Custom (Player = 0). Preset archetypes pull standardized Defense from ProgressionFormulas.")]
	[SerializeField] private float _defenseBase = 100f;
	[SerializeField, Range(0f, 1f)] private float _critChanceBase = 0f;
	[SerializeField, Min(1f)] private float _critDamageBase = ProgressionFormulas.BASE_CRIT_DAMAGE_MULTIPLIER;

	[Header("Elemental Power Bases")]
	[SerializeField] private float _physicalPowerBase = 0f;
	[SerializeField] private float _firePowerBase = 0f;
	[SerializeField] private float _waterPowerBase = 0f;
	[SerializeField] private float _earthPowerBase = 0f;
	[SerializeField] private float _airPowerBase = 0f;
	[SerializeField] private float _lightPowerBase = 0f;
	[SerializeField] private float _darkPowerBase = 0f;

	private readonly List<StatModifier> _statModifiersList = new List<StatModifier>();
	private int _cachedLevel = 1;

	public EntityArchetype Archetype => _archetype;
	public float HpMultiplier => _archetype == EntityArchetype.Custom
		? _customHpMultiplier
		: ProgressionFormulas.GetArchetypeProfile(_archetype).HpMultiplier;
	public float AttackPowerMultiplier => _archetype == EntityArchetype.Custom
		? _customAttackPowerMultiplier
		: ProgressionFormulas.GetArchetypeProfile(_archetype).AttackPowerMultiplier;
	public float EffectiveBaseDefense => _archetype == EntityArchetype.Custom
		? _defenseBase
		: ProgressionFormulas.GetArchetypeProfile(_archetype).BaseDefense;

	public float Defense { get; private set; }
	public float AttackPower { get; private set; }
	public float CritChance { get; private set; }
	public float CritDamageMultiplier { get; private set; } = ProgressionFormulas.BASE_CRIT_DAMAGE_MULTIPLIER;

	public float AttackPowerPhysical { get; private set; }
	public float AttackPowerFire { get; private set; }
	public float AttackPowerWater { get; private set; }
	public float AttackPowerEarth { get; private set; }
	public float AttackPowerAir { get; private set; }
	public float AttackPowerLight { get; private set; }
	public float AttackPowerDark { get; private set; }

	public float MoveSpeedMultiplier { get; private set; } = 1f;
	public float DamageMultiplier { get; private set; } = 1f;
	public float DamageTakenMultiplier { get; private set; } = 1f;

	public event Action OnStatsRecalculated;


	#region PUBLIC_API

	public void RecalculateStats(int level)
	{
		_cachedLevel = Mathf.Max(1, level);
		RecalculateStats();
	}

	/// <summary>
	/// Recomputes all final stats using the last synced level and current modifier list.
	/// </summary>
	public void RecalculateStats()
	{
		// 1. Compute level-scaled base Attack Power (scaled by EntityArchetype profile or Custom override)
		float baseAttackPower = ProgressionFormulas.CalculateScaledStat(_attackPowerLvl1, _attackPowerLvl100, _cachedLevel)
			*AttackPowerMultiplier;

		// 2. Resolve core offense, defense, and crit stats
		AttackPower = Mathf.Max(0f, EvaluateModifiedStat(EntityStatType.AttackPower, baseAttackPower));
		Defense = EvaluateModifiedStat(EntityStatType.Defense, EffectiveBaseDefense);
		CritChance = Mathf.Clamp01(EvaluateModifiedStat(EntityStatType.CritChance, _critChanceBase));
		CritDamageMultiplier = Mathf.Max(1f, EvaluateModifiedStat(EntityStatType.CritDamage, _critDamageBase));

		// 3. Resolve all elemental powers
		AttackPowerPhysical = Mathf.Max(0f, EvaluateModifiedStat(EntityStatType.PhysicalPower, _physicalPowerBase));
		AttackPowerFire = Mathf.Max(0f, EvaluateModifiedStat(EntityStatType.FirePower, _firePowerBase));
		AttackPowerWater = Mathf.Max(0f, EvaluateModifiedStat(EntityStatType.WaterPower, _waterPowerBase));
		AttackPowerEarth = Mathf.Max(0f, EvaluateModifiedStat(EntityStatType.EarthPower, _earthPowerBase));
		AttackPowerAir = Mathf.Max(0f, EvaluateModifiedStat(EntityStatType.AirPower, _airPowerBase));
		AttackPowerLight = Mathf.Max(0f, EvaluateModifiedStat(EntityStatType.LightPower, _lightPowerBase));
		AttackPowerDark = Mathf.Max(0f, EvaluateModifiedStat(EntityStatType.DarkPower, _darkPowerBase));

		// 4. Resolve global combat & movement multipliers (additive within each bracket)
		// Example: +0.25 Damage Boost Potion + +0.15 Damage Buff = 1.40x DamageMultiplier
		DamageMultiplier = Mathf.Max(0f, EvaluateModifiedStat(EntityStatType.DamageDealt, 1f));
		DamageTakenMultiplier = Mathf.Max(0f, EvaluateModifiedStat(EntityStatType.DamageTaken, 1f));
		MoveSpeedMultiplier = Mathf.Max(0.1f, EvaluateModifiedStat(EntityStatType.MoveSpeed, 1f));

		OnStatsRecalculated?.Invoke();
	}

	/// <summary>
	/// Returns the entity's elemental power matching <paramref name="element"/>.
	/// </summary>
	public float GetElementPower(ElementType element)
	{
		return element switch
		{
			ElementType.Physical => AttackPowerPhysical,
			ElementType.Fire => AttackPowerFire,
			ElementType.Water => AttackPowerWater,
			ElementType.Earth => AttackPowerEarth,
			ElementType.Air => AttackPowerAir,
			ElementType.Light => AttackPowerLight,
			ElementType.Dark => AttackPowerDark,
			_ => 0f
		};
	}

	/// <summary>
	/// Registers a stat modifier (from Equipment, Buff, Ailments, or other sources) and recalculates stats.
	/// </summary>
	public void AddStatModifier(StatModifier modifier)
	{
		_statModifiersList.Add(modifier);
		RecalculateStats();
	}

	/// <summary>
	/// Removes every modifier registered by <paramref name="statModifierSource"/> and recalculates stats.
	/// </summary>
	/// <param name="statModifierSource"></param>
	public void RemoveStatModifierBySource(object statModifierSource)
	{
		if (statModifierSource == null)
			return;

		int removedCount = _statModifiersList.RemoveAll(m => ReferenceEquals(m.Source, statModifierSource));
		if (removedCount > 0)
			RecalculateStats();
	}

	/// <summary>
	/// Evaluates (baseValue + Sum(Flat)) * Max(0, 1 + Sum(Percent)) for any <see cref="EntityStatType"/>.
	/// Exposed publicly so <see cref="Health"/> and <see cref="Mana"/> can apply MaxHp / MaxMp gear and buff
	/// modifiers without circular dependencies or call-order bugs during save/load.
	/// </summary>
	public float EvaluateModifiedStat(EntityStatType statType, float baseValue)
	{
		float flatSum = 0f;
		float percentSum = 0f;

		// 1. Loop through all stat modifiers
		for (int i = 0; i < _statModifiersList.Count; i++)
		{
			// 2. Find matching stat type
			StatModifier mod = _statModifiersList[i];
			if (mod.Stat != statType)
				continue;

			// 3. Add to correct bracket
			if (mod.Mode == StatModifierMode.Flat)
				flatSum += mod.Value;
			else
				percentSum += mod.Value;
		}

		// 4. Return the final modified stat value after applying brackets
		float percentMultiplier = Mathf.Max(0f, 1f + percentSum);
		return (baseValue + flatSum)*percentMultiplier;
	}

	#endregion
}
