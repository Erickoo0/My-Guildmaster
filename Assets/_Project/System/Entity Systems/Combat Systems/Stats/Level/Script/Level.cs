using System;
using UnityEngine;
/// <summary>
/// Manages an entity's current level, experience progression, level-up events, and death EXP yield.
/// </summary>
public class Level : MonoBehaviour
{

	[Header("Level Settings")]
	[SerializeField] private int lvlCurrent = 1;
	[SerializeField] private int lvlMax = 99;
	[SerializeField] private int expCurrent = 0;
	[SerializeField] private int baseExpOnDeath = 10;

	[Header("Experience Scaling Formula")]
	[SerializeField] private int baseExpRequirement = 100;
	[SerializeField] private float expScalingFactor = 1.5f;

	[Header("Designer Overrides")]
	[Tooltip("If true, ignores the formula and uses the curve below.")]
	[SerializeField] private bool useCustomCurve = false;
	[Tooltip("X-axis represents the Level. Y-axis represents the EXP required for that level.")]
	[SerializeField] private AnimationCurve customExpCurve;

	public int LvlCurrent
	{
		get => lvlCurrent;
		set => lvlCurrent = Mathf.Clamp(value, 1, lvlMax);
	}

	public int LvlMax => lvlMax;

	public int ExpCurrent
	{
		get => expCurrent;
		set => expCurrent = Mathf.Max(0, value);
	}

	public int ExpToNextLvl => CalculateRequiredExp(lvlCurrent);
	public int ExpYield => baseExpOnDeath*LvlCurrent;
	public event Action OnLevelUpdated;
	public event Action OnExperienceGained;
	public event Action OnMaxLevelReached;

	#region PUBLIC_API

	/// <summary>
	/// Grants experience points and processes one or more level-ups if the threshold is reached.
	/// </summary>
	public void AddExperience(int amount)
	{
		// 1. Reject invalid experience gains or already max-level entities
		if (lvlCurrent >= lvlMax) return;
		if (amount <= 0)
		{
			if (amount < 0)
				Debug.LogWarning("[Level] Cannot add negative experience. Use a separate method for draining EXP if needed.");
			return;
		}

		// 2. Add the incoming experience
		expCurrent += amount;

		// 3. Process level-ups while remaining experience meets the next level threshold
		while (lvlCurrent < lvlMax)
		{
			int expRequired = ExpToNextLvl;

			// Guard against misconfigured curves/formulas returning <= 0 to prevent an infinite loop
			if (expRequired <= 0 || expCurrent < expRequired)
				break;

			expCurrent -= expRequired;
			lvlCurrent += 1;
			OnLevelUpdated?.Invoke();

			if (lvlCurrent >= lvlMax)
			{
				expCurrent = 0;
				OnMaxLevelReached?.Invoke();
				break;
			}
		}

		// 4. Notify experience UI listeners
		OnExperienceGained?.Invoke();
	}

	/// <summary>
	/// Restores saved level and experience directly without triggering level-up HP/MP refills.
	/// Notifies experience/level UI listeners to refresh their display.
	/// </summary>
	public void SetLevelAndExp(int level, int exp)
	{
		lvlCurrent = Mathf.Clamp(level, 1, lvlMax);
		expCurrent = lvlCurrent >= lvlMax ? 0 : Mathf.Max(0, exp);
		OnExperienceGained?.Invoke();
	}

	/// <summary>
	/// Calculates the total EXP required to advance from the given level to the next level.
	/// Returns 0 when the requested level is at or above LvlMax.
	/// </summary>
	public int CalculateRequiredExp(int level)
	{
		if (level >= lvlMax) return 0;

		int clampedLevel = Mathf.Max(1, level);

		// 1. Evaluate custom designer curve when enabled
		if (useCustomCurve && customExpCurve != null && customExpCurve.length > 0)
			return Mathf.Max(1, Mathf.RoundToInt(customExpCurve.Evaluate(clampedLevel)));

		// 2. Otherwise apply the default power scaling formula
		return Mathf.Max(1, Mathf.RoundToInt(baseExpRequirement*Mathf.Pow(clampedLevel, expScalingFactor)));
	}

	#endregion
}
