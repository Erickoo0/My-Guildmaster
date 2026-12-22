using UnityEngine;
/// <summary>
/// Standardized combat stat archetype for entities.
/// Custom uses the raw Inspector values (ideal for the Player and unique bosses);
/// all other values automatically resolve HP, Attack Power, and baseline Defense from <see cref="ProgressionFormulas"/>.
/// </summary>
public enum EntityArchetype
{
	Custom = 0,
	Trash = 1,
	Melee = 2,
	Ranged = 3,
	Tank = 4,
	Boss = 5
}

/// <summary>
/// Standardized stat multipliers and baseline Defense associated with an <see cref="EntityArchetype"/>.
/// </summary>
public readonly struct EntityArchetypeProfile
{
	public readonly float HpMultiplier;
	public readonly float AttackPowerMultiplier;
	public readonly float BaseDefense;

	public EntityArchetypeProfile(float hpMultiplier, float attackPowerMultiplier, float baseDefense)
	{
		HpMultiplier = hpMultiplier;
		AttackPowerMultiplier = attackPowerMultiplier;
		BaseDefense = baseDefense;
	}
}

/// <summary>
/// Centralized source of truth for all stat progression curves and archetype profiles.
/// </summary>
public static class ProgressionFormulas
{
	public const int MAX_LEVEL = 100;
	public const float DEFENSE_CONSTANT_K = 400f;
	public const float BASE_CRIT_DAMAGE_MULTIPLIER = 1.5f;

	private const float LINEAR_CURVE_WEIGHT = 0.20F;
	private const float QUADRATIC_CURVE_WEIGHT = 0.80F;

	private const float EXP_BASE = 100F;
	private const float EXP_LINEAR_SLOPE = 30f;
	private const float EXP_QUADRATIC_SLOPE = 0.6F;

	/// <summary>
	/// Returns the standardized HP multiplier, Attack Power multiplier, and baseline Defense
	/// for <paramref name="archetype"/>. Changing values here rebalances every entity of that archetype at once.
	/// </summary>
	public static EntityArchetypeProfile GetArchetypeProfile(EntityArchetype archetype)
	{
		return archetype switch
		{
			EntityArchetype.Trash => new EntityArchetypeProfile(hpMultiplier: 0.60f, attackPowerMultiplier: 0.85f, baseDefense: 40f),
			EntityArchetype.Melee => new EntityArchetypeProfile(hpMultiplier: 1.00f, attackPowerMultiplier: 1.00f, baseDefense: 100f),
			EntityArchetype.Ranged => new EntityArchetypeProfile(hpMultiplier: 0.75f, attackPowerMultiplier: 1.10f, baseDefense: 40f),
			EntityArchetype.Tank => new EntityArchetypeProfile(hpMultiplier: 1.35f, attackPowerMultiplier: 1.10f, baseDefense: 200f),
			EntityArchetype.Boss => new EntityArchetypeProfile(hpMultiplier: 10.00f, attackPowerMultiplier: 1.25f, baseDefense: 250f),
			_ => new EntityArchetypeProfile(hpMultiplier: 1.00f, attackPowerMultiplier: 1.00f, baseDefense: 0f)
		};
	}

	/// <summary>
	/// Evaluates normalized smooth quad-blend curve f(L) = 0.20t + 0.80t^2
	/// where t = (L - 1) / 99.
	/// Returns 0 at lvl 1, ~0.295 at lvl 50, and 1.0 at lvl 100.
	/// </summary>
	public static float EvaluateProgress(int level)
	{
		float normalizedLevel = Mathf.Max(0, level - 1)/(float)(MAX_LEVEL - 1);
		return (LINEAR_CURVE_WEIGHT*normalizedLevel) + (QUADRATIC_CURVE_WEIGHT*normalizedLevel*normalizedLevel);
	}

	/// <summary>
	/// Interpolates a stat from <paramref name="level1Value"/> to <paramref name="level100Value"/>
	/// along the shared quad-blend progression curve.
	/// </summary>
	public static float CalculateScaledStat(float level1Value, float level100Value, int level)
	{
		float progress = EvaluateProgress(level);
		return level1Value + ((level100Value - level1Value)*progress);
	}

	/// <summary>
	/// Interpolates a stat linearly from <paramref name="level1Value"/> (Level 1) to <paramref name="level100Value"/> (Level 100).
	/// Used for Max MP (100 -> 500) so spell capacity grows steadily without exponential inflation.
	/// </summary>
	public static float CalculateLinearStat(float level1Value, float level100Value, int level)
	{
		float normalizedLevel = Mathf.Max(0, level - 1)/(float)(MAX_LEVEL - 1);
		return level1Value + ((level100Value - level1Value)*normalizedLevel);
	}

	/// <summary>
	/// Computes the incoming damage multiplier from unified defense using fixed K = 400.
	/// Handles negative defense (from defense-shred debuffs).
	/// </summary>
	public static float CalculateDefenseMultiplier(float defense)
	{
		if (defense >= 0f)
			return DEFENSE_CONSTANT_K/(DEFENSE_CONSTANT_K + defense);

		// Symmetric amplification when debuffed below 0 Defense (e.g., -400 Def = 1.5x damage taken)
		return 2f - (DEFENSE_CONSTANT_K/(DEFENSE_CONSTANT_K - defense));
	}

	/// <summary>
	/// Returns the displayed damage reduction ratio (e.g., 0.20 = 20% DR at 100 Defense; negative if shredded below 0).
	/// </summary>
	public static float CalculateDamageReductionRatio(float defense)
	{
		return 1f - CalculateDefenseMultiplier(defense);
	}

	/// <summary>
	/// Calculates the XP required to advance from <paramref name="level"/> to <paramref name="level"/> + 1.
	/// Produces smooth, readable numbers (100 at Lvl 1 -> 3,011 at Lvl 50 -> 8,802 at Lvl 99).
	/// </summary>
	public static int CalculateRequiredExp(int level)
	{
		int levelIndex = Mathf.Max(0, level - 1);
		float required = EXP_BASE + (EXP_LINEAR_SLOPE*levelIndex) + (EXP_QUADRATIC_SLOPE*levelIndex*levelIndex);
		return Mathf.Max(1, Mathf.RoundToInt(required));
	}
}
