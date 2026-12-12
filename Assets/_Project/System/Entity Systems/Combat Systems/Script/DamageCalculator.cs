using UnityEngine;
/// <summary>
/// Identifies which offensive stat scales a skill's base damage.
/// </summary>
public enum DamageScalingStat
{
	AttackPower,
	AttackPowerFire,
	AttackPowerWater,
	AttackPowerEarth,
	AttackPowerLightning,
	AttackPowerAir,
	AttackPowerHoly,
	AttackPowerDark
}

/// <summary>
/// Centralized source of truth for all combat damage math.
/// All damage calculations should flow through here so formulas live in one place.
/// </summary>
public static class DamageCalculator
{
	#region PUBLIC_API

	/// <summary>
	/// Returns the Value of the requested scaling stat from the given stat provider.
	/// </summary>
	public static float GetScalingStat(DamageScalingStat scalingStat, IStatProvider statProvider)
	{
		// 1. Guard against missing stat provider or stats component
		if (statProvider?.EntityStats == null)
		{
			Debug.LogWarning("[DamageCalculator] EntityStats is null; returning 0 scaling stat.");
			return 0f;
		}

		// 2. Return the requested scaling stat
		return scalingStat switch
		{
			DamageScalingStat.AttackPower => statProvider.EntityStats.AttackPower,
			DamageScalingStat.AttackPowerFire => statProvider.EntityStats.AttackPowerFire,
			DamageScalingStat.AttackPowerWater => statProvider.EntityStats.AttackPowerWater,
			DamageScalingStat.AttackPowerEarth => statProvider.EntityStats.AttackPowerEarth,
			DamageScalingStat.AttackPowerLightning => statProvider.EntityStats.AttackPowerLightning,
			DamageScalingStat.AttackPowerAir => statProvider.EntityStats.AttackPowerAir,
			DamageScalingStat.AttackPowerHoly => statProvider.EntityStats.AttackPowerHoly,
			DamageScalingStat.AttackPowerDark => statProvider.EntityStats.AttackPowerDark,
			_ => 0f
		};
	}

	/// <summary>
	/// Computes a skill's scaled base damage for a cast: DamageBase + (ScalingStat * ScalingRatio).
	/// Multi-hit skills only need to call this once when starting the cast.
	/// </summary>
	public static float ComputeBaseSkillDamage(SkillDataInstance skillDataInstance, IStatProvider statProvider)
	{
		if (skillDataInstance == null) return 0f;

		float damageBase = skillDataInstance.DamageBase;
		float damageScalingStat = GetScalingStat(skillDataInstance.DamageScalingStat, statProvider);
		float damageScalingRatio = skillDataInstance.DamageScalingRatio;

		return damageBase + damageScalingStat*damageScalingRatio;
	}

	/// <summary>
	/// Applies the attacker's outgoing damage multiplier to the given damage.
	/// </summary>
	public static float ApplyDamageMultiplier(float damage, IStatProvider userStatProvider)
	{
		if (userStatProvider?.EntityStats == null) return damage;

		return damage*userStatProvider.EntityStats.DamageMultiplier;
	}

	/// <summary>
	/// Applies the target's incoming damage multiplier (e.g., from Shock or vulnerability effects).
	/// </summary>
	public static float ApplyDamageTakenMultiplier(float damage, IStatProvider targetStatProvider)
	{
		if (targetStatProvider?.EntityStats == null) return damage;

		return damage*targetStatProvider.EntityStats.DamageTakenMultiplier;
	}

	/// <summary>
	/// Applies the target's flat defense reduction while keeping positive hits at a minimum of 1 damage.
	/// </summary>
	public static float ApplyDefense(float damage, IStatProvider targetStatProvider)
	{
		if (damage <= 0f) return 0f;
		if (targetStatProvider?.EntityStats == null) return damage;

		return Mathf.Max(1f, damage - targetStatProvider.EntityStats.Defense);
	}

	/// <summary>
	/// Single entry point for final damage resolution.
	/// Applies attacker damage multiplier, target damage-taken multiplier, and target defense.
	/// </summary>
	public static float CalculateFinalDamage(float rawDamage, DamageType damageType, GameObject user, GameObject target)
	{
		// 1. Preserve non-damaging hits as 0 damage
		if (rawDamage <= 0f) return 0f;

		// 2. Apply the attacker's outgoing damage multiplier
		if (user != null && user.TryGetComponent(out IStatProvider userStatProvider))
			rawDamage = ApplyDamageMultiplier(rawDamage, userStatProvider);

		// 3. Apply the target's incoming damage multiplier and defense
		if (target != null && target.TryGetComponent(out IStatProvider targetStatProvider))
		{
			rawDamage = ApplyDamageTakenMultiplier(rawDamage, targetStatProvider);
			rawDamage = ApplyDefense(rawDamage, targetStatProvider);
		}

		return rawDamage;
	}

	#endregion
}
