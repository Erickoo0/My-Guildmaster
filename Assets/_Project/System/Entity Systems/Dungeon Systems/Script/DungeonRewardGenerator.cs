using System.Collections.Generic;
using UnityEngine;
/// <summary>
/// Pure C# helper that converts a <see cref="DungeonData"/> reward profile and round reached
/// into a concrete list of <see cref="Reward"/> objects (Gold, XP, and merged weighted loot items).
/// </summary>
public static class DungeonRewardGenerator
{
	/// <summary>
	/// Generates end-of-run dungeon rewards scaled by <paramref name="roundReached"/>.
	/// </summary>
	public static List<Reward> GenerateRewards(DungeonData dungeonData, int roundReached)
	{
		List<Reward> rewards = new List<Reward>();
		DungeonRewardSettings dungeonRewardSettings = dungeonData?.RewardSettings;
		if (dungeonRewardSettings == null)
			return rewards;

		int scalingSteps = (Mathf.Max(1, roundReached)) - 1;

		// 1. Add gold reward
		int totalGold = dungeonRewardSettings.BaseGold + (scalingSteps * dungeonRewardSettings.GoldPerRound);
		if (totalGold > 0)
			rewards.Add(new RewardGold(totalGold));

		// 2. Add scaled xp reward (BaseXp + linear + quadratic round bonus)
		float rawXp = dungeonRewardSettings.BaseExp
			+ (scalingSteps * dungeonRewardSettings.ExpPerRound)
			+ (scalingSteps * scalingSteps * dungeonRewardSettings.ExpQuadraticPerRound);
		int totalXp = Mathf.Max(0, Mathf.RoundToInt(rawXp));
		if (totalXp > 0)
			rewards.Add(new RewardXp(totalXp));

		// 3. Roll weighted loot items and merge duplicate item stacks
		int bonusRolls = dungeonRewardSettings.RoundsPerBonusRoll > 0 ? scalingSteps / dungeonRewardSettings.RoundsPerBonusRoll : 0;
		int totalRolls = Mathf.Clamp(dungeonRewardSettings.BaseItemRolls + bonusRolls, 0, dungeonRewardSettings.MaxItemRolls);
		RollMergedLoot(dungeonRewardSettings.LootPool, Mathf.Max(1, roundReached), totalRolls, rewards);

		return rewards;
	}

	private static void RollMergedLoot(List<DungeonLootEntry> lootPool, int roundReached, int itemRollCount, List<Reward> rewards)
	{
		if (lootPool == null || lootPool.Count == 0 || itemRollCount <= 0)
			return;

		// 1. Sum weights for all loot entries eligible at this round
		int totalWeight = 0;
		for (int i = 0; i < lootPool.Count; i++)
		{
			DungeonLootEntry entry = lootPool[i];
			if (entry.IsEligibleForRound(roundReached))
				totalWeight += entry.Weight;
		}

		// 2. If there are no valid loot entries, return early
		if (totalWeight <= 0)
			return;

		// 3. Roll items and accumulate quantities per distinct ItemDataSo
		List<ItemDataSo> itemOrder = new List<ItemDataSo>();
		Dictionary<ItemDataSo, int> totals = new Dictionary<ItemDataSo, int>();

		for (int roll = 0; roll < itemRollCount; roll++)
		{
			if (!TryPickWeighted(lootPool, roundReached, totalWeight, out DungeonLootEntry picked))
				continue;

			int minQuantity = Mathf.Max(1, picked.MinQuantity);
			int maxQuantity = Mathf.Max(minQuantity, picked.MaxQuantity);
			int quantity = Random.Range(minQuantity, maxQuantity + 1);

			// Check if ItemDataSo already exists, if so, add to its quantity
			if (totals.ContainsKey(picked.Item))
			{
				totals[picked.Item] += quantity;
			} else
			{
				itemOrder.Add(picked.Item);
				totals[picked.Item] = quantity;
			}
		}

		// 4. Emit one combined RewardItem per unique item rolled
		for (int i = 0; i < itemOrder.Count; i++)
			rewards.Add(new RewardItem(itemOrder[i], totals[itemOrder[i]]));
	}

	private static bool TryPickWeighted(List<DungeonLootEntry> lootPool, int roundReached, int totalWeight, out DungeonLootEntry picked)
	{
		int roll = Random.Range(0, totalWeight);
		int cursor = 0;

		for (int i = 0; i < lootPool.Count; i++)
		{
			DungeonLootEntry entry = lootPool[i];
			if (!entry.IsEligibleForRound(roundReached))
				continue;

			cursor += entry.Weight;
			if (cursor > roll)
			{
				picked = entry;
				return true;
			}
		}
		picked = default;
		return false;
	}
}
