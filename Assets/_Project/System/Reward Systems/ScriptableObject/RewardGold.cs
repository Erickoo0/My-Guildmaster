using System;
using UnityEngine;
/// <summary>
/// Reward that grants gold currency via <see cref="GoldManager"/>.
/// </summary>
[Serializable]
public class RewardGold : Reward
{
	[SerializeField, Min(1)] private int _amount = 1;

	public RewardGold() {}

	public RewardGold(int amount)
	{
		_amount = Mathf.Max(1, amount);
	}

	public override bool TryApply(RewardGrantContext context, out RewardDisplayEntry displayEntry)
	{
		displayEntry = default;
		if (_amount <= 0 || GoldManager.Instance == null)
			return false;

		GoldManager.Instance.AddGold(_amount);

		displayEntry = new RewardDisplayEntry
		{
			Category = RewardDisplayCategory.Gold,
			Title = "Gold",
			AmountText = $"+{_amount}g"
		};

		return true;
	}
}
