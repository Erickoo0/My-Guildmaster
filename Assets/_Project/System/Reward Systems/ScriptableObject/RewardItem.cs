using System;
using UnityEngine;
/// <summary>
/// Reward that adds an item stack to <see cref="ItemStoragePlayer"/>,
/// recording any full-inventory overflow in <see cref="RewardGrantContext.OverflowItems"/>.
/// </summary>
[Serializable]
public class RewardItem : Reward
{
	[SerializeField] private ItemDataSo _item;
	[SerializeField, Min(1)] private int _amount = 1;

	public RewardItem() {}

	public RewardItem(ItemDataSo item, int amount = 1)
	{
		_item = item;
		_amount = Mathf.Max(1, amount);
	}

	public override bool TryApply(RewardGrantContext context, out RewardDisplayEntry displayEntry)
	{
		displayEntry = default;
		if (_item == null || _amount <= 0)
			return false;

		// 1. Add items to player's inventory
		ItemInstance itemInstance = new ItemInstance(_item, _amount);
		if (ItemStoragePlayer.Instance != null)
		{
			bool addedAll = ItemStoragePlayer.Instance.AddItems(itemInstance);
			if (!addedAll && itemInstance.stackSize > 0 && context != null)
				context.OverflowItems.Add(itemInstance);
		} else if (context != null)
			context.OverflowItems.Add(itemInstance);

		// 2. Build display entry for the Reward menu UI
		displayEntry = new RewardDisplayEntry
		{
			Category = RewardDisplayCategory.Item,
			Title = _item.ItemName,
			AmountText = _amount > 1 ? $"x{_amount}" : string.Empty,
			Icon = _item.PrimaryIcon
		};

		return true;
	}
}
