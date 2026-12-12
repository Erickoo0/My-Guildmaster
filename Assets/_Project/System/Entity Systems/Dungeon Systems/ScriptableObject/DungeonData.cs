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
	public GameObject enemyPrefab;
	[Range(0, 100)] public int spawnWeight;
	[Min(1)] public int minRoundRequirement;
}

/// <summary>
/// Configuration asset defining a dungeon's location tag, round/wave scaling, and weighted enemy spawn pool.
/// </summary>
[CreateAssetMenu(fileName = "DungeonData", menuName = "Dungeon/Dungeon Data")]
public class DungeonData : ScriptableObject
{
	[Header("Dungeon Metadata")]
	public GameLocationSo dungeonLocation;

	[Header("Round Scaling")]
	[Min(1)] public int baseEnemyCount = 5;
	[Min(0)] public int enemiesPerRoundScaling = 2;
	[Min(0f)] public float delayBetweenRounds = 5f;

	[Header("Wave Settings")]
	[Min(1)] public int enemiesPerWave = 3;
	[Min(0f)] public float delayBetweenWaves = 2f;

	[Header("Enemy Pool")]
	public List<EnemySpawnWeight> enemySpawnPool = new List<EnemySpawnWeight>();

	/// <summary>
	/// Selects a weighted random eligible enemy prefab for <paramref name="currentRound"/>, or null if none qualify.
	/// </summary>
	public GameObject SelectRandomEligibleEnemy(int currentRound)
	{
		if (enemySpawnPool == null || enemySpawnPool.Count == 0)
			return null;

		// 1. Sum spawn weights for all valid enemies unlocked by the current round
		int totalWeight = 0;
		foreach (EnemySpawnWeight enemy in enemySpawnPool)
		{
			if (enemy.enemyPrefab != null && enemy.spawnWeight > 0 && currentRound >= enemy.minRoundRequirement)
				totalWeight += enemy.spawnWeight;
		}

		if (totalWeight <= 0)
			return null;

		// 2. Roll a weighted Index and pick the matching eligible enemy prefab
		int randomValue = Random.Range(0, totalWeight);
		int cursor = 0;

		foreach (EnemySpawnWeight enemy in enemySpawnPool)
		{
			if (enemy.enemyPrefab == null || enemy.spawnWeight <= 0 || currentRound < enemy.minRoundRequirement)
				continue;

			cursor += enemy.spawnWeight;
			if (cursor > randomValue)
				return enemy.enemyPrefab;
		}

		return null;
	}
}
