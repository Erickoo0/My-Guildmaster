using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

/// <summary>
/// Weighted spawn entry for an enemy eligible to appear in a dungeon starting at a minimum round.
/// </summary>
[Serializable]
public struct EnemySpawnWeight
{
	public GameObject EnemyPrefab;
	[Range(0, 100)] public int SpawnWeight;
	[Min(1)] public int MinRoundRequirement;
}

/// <summary>
/// Weighted loot entry eligible to roll in dungeon end-of-run rewards.
/// </summary>
[Serializable]
public struct DungeonLootEntry
{
	public ItemDataSo Item;
	[Range(1, 100)] public int Weight;
	[Min(1)] public int MinRoundRequirement;
	[Min(1)] public int MinQuantity;
	[Min(1)] public int MaxQuantity;
}

/// <summary>
/// Linear Gold/Xp scaling and weighted loot pool settings evaluated by <see cref="DungeonRewardGenerator"/>.
/// </summary>
[Serializable]
public class DungeonRewardSettings
{
	[Header("Gold and Xp Scaling Settings")]
	[Min(0)] public int BaseGold = 25;
	[Min(0)] public int GoldPerRound = 15;
	[Min(0)] public int BaseXp = 30;
	[Min(0)] public int XpPerRound = 20;

	[Header("Loot Scaling Settings")]
	[Min(0)] public int BaseItemRolls = 1;
	[Min(0)] public int RoundsPerBonusRoll = 2;
	[Min(0)] public int MaxItemRolls = 10;
	public List<DungeonLootEntry> LootPool = new List<DungeonLootEntry>();

	[Header("UI")]
	public string RewardMenuTitle = "Dungeon Rewards";
}

/// <summary>
/// Configuration asset defining a dungeon's location tag, round/wave scaling, and weighted enemy spawn pool.
/// </summary>
[CreateAssetMenu(fileName = "DungeonData", menuName = "Dungeon/Dungeon Data")]
public class DungeonData : ScriptableObject
{
	[Header("Dungeon Metadata")]
	public GameLocationSo DungeonLocation;

	[Header("Round Scaling")]
	[Min(1)] public int BaseEnemyCount = 5;
	[Min(0)] public int EnemiesPerRoundScaling = 2;
	[Min(0f)] public float DelayBetweenRounds = 5f;

	[Header("Wave Settings")]
	[Min(1)] public int EnemiesPerWave = 3;
	[Min(0f)] public float DelayBetweenWaves = 2f;

	[Header("Enemy Pool")]
	public List<EnemySpawnWeight> EnemySpawnPool = new List<EnemySpawnWeight>();

	[Header("Rewards")]
	public DungeonRewardSettings RewardSettings = new DungeonRewardSettings();

	/// <summary>
	/// Selects a weighted random eligible enemy prefab for <paramref name="currentRound"/>, or null if none qualify.
	/// </summary>
	public GameObject SelectRandomEligibleEnemy(int currentRound)
	{
		if (EnemySpawnPool == null || EnemySpawnPool.Count == 0)
			return null;

		// 1. Sum spawn weights for all valid enemies unlocked by the current round
		int totalWeight = 0;
		foreach (EnemySpawnWeight enemy in EnemySpawnPool)
		{
			if (enemy.EnemyPrefab != null && enemy.SpawnWeight > 0 && currentRound >= enemy.MinRoundRequirement)
				totalWeight += enemy.SpawnWeight;
		}

		if (totalWeight <= 0)
			return null;

		// 2. Roll a weighted Index and pick the matching eligible enemy prefab
		int randomValue = Random.Range(0, totalWeight);
		int cursor = 0;

		foreach (EnemySpawnWeight enemy in EnemySpawnPool)
		{
			if (enemy.EnemyPrefab == null || enemy.SpawnWeight <= 0 || currentRound < enemy.MinRoundRequirement)
				continue;

			cursor += enemy.SpawnWeight;
			if (cursor > randomValue)
				return enemy.EnemyPrefab;
		}

		return null;
	}
}
