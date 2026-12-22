using System;
using UnityEngine;
/// <summary>
/// Manages an entity's current level, experience progression, level-up events, and death EXP yield.
/// </summary>
public class Level : MonoBehaviour
{

	[Header("Level Settings")]
	[SerializeField] private int _lvlCurrent = 1;
	[SerializeField] private int _lvlMax = ProgressionFormulas.MAX_LEVEL;
	[SerializeField] private int _expCurrent = 0;
	[SerializeField] private bool _grantExpOnDeath = true;
	[SerializeField] private int _baseExpOnDeath = 10;

	public int LvlMax => _lvlMax;
	public int LvlCurrent
	{
		get => _lvlCurrent;
		set => _lvlCurrent = Mathf.Max(1, value);
	}
	public int ExpCurrent
	{
		get => _expCurrent;
		set => _expCurrent = Mathf.Max(0, value);
	}
	public bool GrantExpOnDeath
	{
		get => _grantExpOnDeath;
		set => _grantExpOnDeath = value;
	}
	public int ExpToNextLvl => CalculateRequiredExp(_lvlCurrent);
	public int ExpYield => _grantExpOnDeath ? _baseExpOnDeath*_lvlCurrent : 0;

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
		if (_lvlCurrent >= _lvlMax)
			return;
		if (amount <= 0)
			return;

		// 2. Add the incoming experience
		_expCurrent += amount;

		// 3. Process level-ups while remaining experience meets the next level threshold
		while (_lvlCurrent < _lvlMax)
		{
			int expRequired = ExpToNextLvl;

			// Guard against misconfigured curves/formulas returning <= 0 to prevent an infinite loop
			if (expRequired <= 0 || _expCurrent < expRequired)
				break;

			_expCurrent -= expRequired;
			_lvlCurrent += 1;
			OnLevelUpdated?.Invoke();

			if (_lvlCurrent >= _lvlMax)
			{
				_expCurrent = 0;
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
		_lvlCurrent = Mathf.Clamp(level, 1, _lvlMax);
		_expCurrent = _lvlCurrent >= _lvlMax ? 0 : Mathf.Max(0, exp);
		OnExperienceGained?.Invoke();
	}

	/// <summary>
	/// Sets an enemy's runtime combat level directly without firing level up toasts or xp events.
	/// </summary>
	public void SetEnemyLevel(int enemyLevel)
	{
		_lvlCurrent = Mathf.Max(1, enemyLevel);
		_expCurrent = 0;
	}

	/// <summary>
	/// Calculates the total EXP required to advance from the given level to the next level
	/// via <see cref="ProgressionFormulas.CalculateRequiredExp"/>.
	/// </summary>
	public int CalculateRequiredExp(int level)
	{
		if (level >= _lvlMax)
			return 0;

		int clampedLevel = Mathf.Max(1, level);

		// 1. Otherwise apply the default power scaling formula
		return ProgressionFormulas.CalculateRequiredExp(clampedLevel);
	}

	#endregion
}
