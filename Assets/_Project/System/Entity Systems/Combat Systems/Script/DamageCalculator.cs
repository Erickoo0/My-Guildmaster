using UnityEngine;
/// <summary>
/// Centralized source of truth for all combat damage math.
/// All damage calculations should flow through here so formulas live in one place.
/// </summary>
public static class DamageCalculator
{
	#region PUBLIC_API

	/// <summary>
	/// Primary entry point for impact-time direct hit damage resolution (called by HurtBox.TakeDamage).
	///
	/// Full combat damage flow:
	/// [Cast Time]   Skill State -> ComputeBaseSkillDamage -> GetEffectiveOffensePower (AttackPower + ElementPower)
	///               * DamageScalingRatio * (1 + SkillDamageBonus) -> stored in EffectPayload.SkillDamageBase.
	/// [Impact Prep] EffectDealDamage -> EffectPayload.SkillDamageBase * SkillDamageMultiplier -> stored in DamageData.Amount (rawDamage).
	/// [This Method] rawDamage
	///               -> ApplyBonusDamageMultipliers (attacker outgoing damage buffs)
	///               -> ApplyCriticalStrikes (crit chance roll &amp; crit damage multiplier)
	///               -> ApplyDamageTakenMultiplier (target incoming modifiers, e.g. Shock)
	///               -> ApplyDefense (K = 400 %DR, floored at 1)
	///               -> Final Damage (sent to Health.ApplyDamage for Shield -> HP).
	/// </summary>
	public static float CalculateFinalDamage(
		float rawDamage, ElementType element, GameObject user, GameObject target,
		out bool isCrit, float bonusCritChance = 0f, float bonusCritDamage = 0f
	)
	{
		isCrit = false;

		// 1. Preserve non-damaging hits as 0 damage
		if (rawDamage <= 0f)
			return 0f;

		// 2. Apply attacker's outgoing damage multiplier and roll crit
		IStatProvider userStatProvider = null;
		if (user != null)
			user.TryGetComponent(out userStatProvider);

		float resolvedDamage = ApplyBonusDamageMultipliers(rawDamage, userStatProvider);
		resolvedDamage = ApplyCriticalStrikes(resolvedDamage, userStatProvider, bonusCritChance, bonusCritDamage, out isCrit);

		// 3. Apply target's incoming damage multiplier and defense
		if (target != null && target.TryGetComponent(out IStatProvider targetStatProvider))
		{
			resolvedDamage = ApplyDamageTakenMultiplier(resolvedDamage, targetStatProvider);
			resolvedDamage = ApplyDefense(resolvedDamage, targetStatProvider);
		} else
		{
			resolvedDamage = Mathf.Max(1f, resolvedDamage);
		}

		return resolvedDamage;
	}

	/// <summary>
	/// Convenience overload when the caller does not need. 
	/// </summary>
	public static float CalculateFinalDamage(float rawDamage, ElementType element, GameObject user, GameObject target)
	{
		return CalculateFinalDamage(rawDamage, element, user, target, out _, 0f, 0f);
	}

	/// <summary>
	/// [ADDED - Phase 5B]
	/// Resolves a single periodic Burn DoT tick against the target's incoming damage multiplier and Defense.
	/// Burn scales off SkillPower at application time and is mitigated by target Defense just like direct hits,
	/// without rolling critical strikes or requiring the original caster GameObject to still be alive.
	/// </summary>
	public static float CalculateBurnTickDamage(float rawTickDamage, GameObject target)
	{
		// 1. Preserve non-damaging ticks as 0
		if (rawTickDamage <= 0f)
			return 0f;

		float resolvedTick = rawTickDamage;

		// 2. Apply target DamageTakenMultiplier and DR
		if (target != null && target.TryGetComponent(out IStatProvider targetStatProvider))
		{
			resolvedTick = ApplyDamageTakenMultiplier(resolvedTick, targetStatProvider);
			resolvedTick = ApplyDefense(resolvedTick, targetStatProvider);
		} else
		{
			resolvedTick = Mathf.Max(1f, resolvedTick);
		}

		return resolvedTick;
	}

	/// <summary>
	/// Returns the caster's combined Attack Power + Matching Elemental Power
	/// </summary>
	public static float GetEffectiveOffensePower(ElementType elementType, IStatProvider statProvider)
	{
		if (statProvider?.EntityStats == null)
			return 0f;

		// 1. Sum Attack Power with Elemental Power matching Skill
		EntityStats entityStats = statProvider.EntityStats;
		return entityStats.AttackPower + entityStats.GetElementPower(elementType);
	}

	/// <summary>
	/// Computes a skill's total base scaled (AttackPower + Matching Element Power) * DamageScalingRatio * Max(0, 1 + SkillDamageBonus).
	/// </summary>
	public static float ComputeBaseSkillDamage(SkillDataInstance skillDataInstance, IStatProvider statProvider)
	{
		if (skillDataInstance == null)
			return 0f;

		// 1. Resolve combined Attack Power + Matching Element Power
		float offensivePower = GetEffectiveOffensePower(skillDataInstance.Element, statProvider);

		// 2. Apply skill's damage scaling ratio and skill bonus damage.
		float scalingRatio = skillDataInstance.DamageScalingRatio;
		float bonusDamageMultipliers = Mathf.Max(0f, 1f + skillDataInstance.SkillDamageBonus);

		return offensivePower*scalingRatio*bonusDamageMultipliers;
	}

	/// <summary>
	/// Applies attacker's outgoing damage multiplier (Buffs / Potions) to the given damage.
	/// </summary>
	public static float ApplyBonusDamageMultipliers(float damage, IStatProvider statProvider)
	{
		if (statProvider?.EntityStats == null)
			return damage;

		return damage*statProvider.EntityStats.DamageMultiplier;
	}

	/// <summary>
	/// Rolls a critical strike using EntityStats + exterior crit bonuses.
	/// </summary>
	public static float ApplyCriticalStrikes(float damage, IStatProvider statProvider, float bonusCritChance, float bonusCritDamage, out bool isCrit)
	{
		float baseCritChance = statProvider?.EntityStats != null ? statProvider.EntityStats.CritChance : 0f;
		float totalCritChance = Mathf.Clamp01(baseCritChance + bonusCritChance);

		// 1. If crit chance is 0 or critical strike didn't roll
		if (totalCritChance <= 0f || Random.value >= totalCritChance)
		{
			isCrit = false;
			return damage;
		}

		// 2. Combine entity base crit damage multiplier with exterior crit damage multiplier bonuses
		float baseCritDamage = statProvider?.EntityStats != null
			? statProvider.EntityStats.CritDamageMultiplier
			: ProgressionFormulas.BASE_CRIT_DAMAGE_MULTIPLIER;

		// 3. Return the final damage after crit
		float totalCritMultiplier = Mathf.Max(1f, baseCritDamage + bonusCritDamage);
		isCrit = true;
		return damage*totalCritMultiplier;
	}

	/// <summary>
	/// Applies the target's incoming damage multiplier (e.g., from Shock or vulnerability effects).
	/// </summary>
	public static float ApplyDamageTakenMultiplier(float damage, IStatProvider targetStatProvider)
	{
		if (targetStatProvider?.EntityStats == null)
			return damage;

		return damage*targetStatProvider.EntityStats.DamageTakenMultiplier;
	}

	/// <summary>
	/// Applies the target's percentage based DR.
	/// </summary>
	public static float ApplyDefense(float damage, IStatProvider targetStatProvider)
	{
		if (damage <= 0f)
			return 0f;
		if (targetStatProvider?.EntityStats == null)
			return Mathf.Max(1f, damage);

		float defenseMultiplier = ProgressionFormulas.CalculateDefenseMultiplier(targetStatProvider.EntityStats.Defense);
		return Mathf.Max(1f, damage*defenseMultiplier);
	}

	/// <summary>
	/// Pure deterministic damage formula helper used by automated unit tests to verify Hits-To-Kill
	/// and multiplier brackets without needing Unity MonoBehaviours or random crit rolls.
	/// </summary>
	public static float EvaluateDamageDeterministic(
		float attackPower,
		float elementPower,
		float damageScalingRatio,
		float skillDamageBonus,
		float outgoingDamageMultiplier,
		float incomingDamageMultiplier,
		float targetDefense,
		bool isCrit = false,
		float critDamageMultiplier = ProgressionFormulas.BASE_CRIT_DAMAGE_MULTIPLIER
	)
	{
		float skillPower = (attackPower + elementPower)*Mathf.Max(0f, damageScalingRatio)*Mathf.Max(0f, 1f + skillDamageBonus);
		if (skillPower <= 0f) return 0f;

		float resolved = skillPower*Mathf.Max(0f, outgoingDamageMultiplier);
		if (isCrit)
			resolved *= Mathf.Max(1f, critDamageMultiplier);

		resolved *= Mathf.Max(0f, incomingDamageMultiplier);
		resolved *= ProgressionFormulas.CalculateDefenseMultiplier(targetDefense);

		return Mathf.Max(1f, resolved);
	}

	#endregion
}
