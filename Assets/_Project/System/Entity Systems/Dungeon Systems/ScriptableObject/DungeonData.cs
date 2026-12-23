using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

/// <summary>
/// Weighted spawn entry for an enemy eligible to appear in a dungeon within a round range.
/// </summary>
[Serializable]
public struct EnemySpawnWeight
{
	public GameObject EnemyPrefab;
	[Range(0, 100)] public int SpawnWeight;
	[Min(1)] public int MinRoundRequirement;
	[Tooltip("Maximum round this enemy can spawn in (inclusive). Set to 0 for no upper limit.")]
	[Min(0)] public int MaxRoundRequirement;

	/// <summary>
	/// Returns true if this entry has a valid prefab, positive weight, and qualifies for <paramref name="currentRound"/>.
	/// </summary>
	public bool IsEligibleForRound(int currentRound)
	{
		if (EnemyPrefab == null || SpawnWeight <= 0)
			return false;

		if (currentRound < MinRoundRequirement)
			return false;

		if (MaxRoundRequirement > 0 && currentRound > MaxRoundRequirement)
			return false;

		return true;
	}
}

/// <summary>
/// Weighted loot entry eligible to roll in dungeon end-of-run rewards within an optional round range.
/// </summary>
[Serializable]
public struct DungeonLootEntry
{
	public ItemDataSo Item;
	[Range(1, 100)] public int Weight;
	[Min(1)] public int MinRoundRequirement;
	[Tooltip("Maximum round this item can drop in (inclusive). Set to 0 for no upper limit.")]
	[Min(0)] public int MaxRoundRequirement;
	[Min(1)] public int MinQuantity;
	[Min(1)] public int MaxQuantity;

	/// <summary>
	/// Returns true if this loot entry has a valid item, positive weight, and qualifies for <paramref name="roundReached"/>.
	/// </summary>
	public bool IsEligibleForRound(int roundReached)
	{
		if (Item == null || Weight <= 0)
			return false;

		if (roundReached < MinRoundRequirement)
			return false;

		if (MaxRoundRequirement > 0 && roundReached > MaxRoundRequirement)
			return false;

		return true;
	}
}

/// <summary>
/// Gold/EXP scaling and weighted loot pool settings evaluated by <see cref="DungeonRewardGenerator"/>.
/// </summary>
[Serializable]
public class DungeonRewardSettings
{
	[Header("Gold and EXP Scaling Settings")]
	[Min(0)] public int BaseGold = 25;
	[Min(0)] public int GoldPerRound = 15;
	[Min(0)] public int BaseExp = 30;
	[Min(0)] public int ExpPerRound = 20;
	[Tooltip("Quadratic XP bonus per (round - 1)^2 so deep tower clears stay rewarding at higher levels. Set 0 for linear.")]
	[Min(0f)] public float ExpQuadraticPerRound = 2.5f;

	[Header("Loot Scaling Settings")]
	[Min(0)] public int BaseItemRolls = 1;
	[Min(0)] public int RoundsPerBonusRoll = 2;
	[Min(0)] public int MaxItemRolls = 10;
	public List<DungeonLootEntry> LootPool = new List<DungeonLootEntry>();

	[Header("UI")]
	public string RewardMenuTitle = "Dungeon Rewards";
}

/// <summary>
/// Configuration asset defining a dungeon's location tag, round/wave scaling, enemy level progression,
/// checkpoint recovery interval, and weighted enemy spawn pool.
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

	[Header("Level & Checkpoint Settings")]
	[Min(1)] public int BaseEnemyLevel = 1;
	[Min(1)] public int RoundsPerEnemyLevel = 2;
	[Tooltip("Full HP & MP recovery checkpoint every N cleared floors (default 5: after Rounds 5, 10, 15...). Set 0 to disable.")]
	[Min(0)] public int CheckpointInterval = 5;

	[Header("Enemy Pool")]
	public List<EnemySpawnWeight> EnemySpawnPool = new List<EnemySpawnWeight>();

	[Header("Rewards")]
	public DungeonRewardSettings RewardSettings = new DungeonRewardSettings();

	/// <summary>
	/// Computes the combat level assigned to enemies spawned on <paramref name="currentRound"/>
	/// </summary>
	public int GetEnemyLevelForRound(int currentRound)
	{
		int safeRound = Mathf.Max(1, currentRound);
		int safeInterval = Mathf.Max(1, RoundsPerEnemyLevel);
		return Mathf.Max(1, BaseEnemyLevel + ((safeRound - 1) / safeInterval));
	}

	/// <summary>
	/// Selects a weighted random eligible enemy prefab for <paramref name="currentRound"/>, or null if none qualify.
	/// </summary>
	public GameObject SelectRandomEligibleEnemy(int currentRound)
	{
		if (EnemySpawnPool == null || EnemySpawnPool.Count == 0)
			return null;

		// 1. Sum spawn weights for all valid enemies eligible in the current round
		int totalWeight = 0;
		foreach (EnemySpawnWeight enemy in EnemySpawnPool)
		{
			if (enemy.IsEligibleForRound(currentRound))
				totalWeight += enemy.SpawnWeight;
		}

		if (totalWeight <= 0)
			return null;

		// 2. Roll a weighted Index and pick the matching eligible enemy prefab
		int randomValue = Random.Range(0, totalWeight);
		int cursor = 0;

		foreach (EnemySpawnWeight enemy in EnemySpawnPool)
		{
			if (!enemy.IsEligibleForRound(currentRound))
				continue;

			cursor += enemy.SpawnWeight;
			if (cursor > randomValue)
				return enemy.EnemyPrefab;
		}

		return null;
	}
}
