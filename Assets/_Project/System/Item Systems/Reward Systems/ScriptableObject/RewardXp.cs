using System;
using UnityEngine;
/// <summary>
/// Reward that grants experience points to the player's <see cref="Level"/> component.
/// </summary>
[Serializable]
public class RewardXp : Reward
{
	[SerializeField, Min(1)] private int _amount = 1;

	public RewardXp() {}

	public RewardXp(int amount)
	{
		_amount = Mathf.Max(1, amount);
	}

	public override bool TryApply(RewardGrantContext context, out RewardDisplayEntry displayEntry)
	{
		displayEntry = default;
		if (_amount <= 0 || PlayerStatsManager.Instance == null || PlayerStatsManager.Instance.LevelComponent == null)
			return false;

		PlayerStatsManager.Instance.LevelComponent.AddExperience(_amount);

		displayEntry = new RewardDisplayEntry
		{
			Category = RewardDisplayCategory.Xp,
			Title = "Experience",
			AmountText = $"+{_amount}xp"
		};

		return true;
	}
}
