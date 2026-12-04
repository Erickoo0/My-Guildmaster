using System;
using UnityEngine;
/// <summary>
/// Requirement that checks whether the player currently holds at least a required quantity of an <see cref="ItemDataSo"/>.
/// </summary>
[Serializable]
public class RequirementItem : Requirement
{
	public ItemDataSo requiredItem;
	[Min(1)] public int requiredAmount = 1;

	public override bool IsMet(GameObject context = null)
	{
		if (requiredItem == null || ItemStoragePlayer.Instance == null)
			return false;

		int targetAmount = Mathf.Max(1, requiredAmount);
		return ItemStoragePlayer.Instance.GetItemCount(requiredItem) >= targetAmount;
	}

	public override string GetProgressText(GameObject context = null)
	{
		int targetAmount = Mathf.Max(1, requiredAmount);
		int currentCount = (requiredItem != null && ItemStoragePlayer.Instance != null)
			? ItemStoragePlayer.Instance.GetItemCount(requiredItem)
			: 0;

		return $"{Mathf.Min(currentCount, targetAmount)} / {targetAmount}";
	}
}
