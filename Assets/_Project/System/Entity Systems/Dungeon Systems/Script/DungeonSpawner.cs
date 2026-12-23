using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

/// <summary>
/// Handles wave-based enemy spawning for an active dungeon round, assigning each spawned enemy its
/// round-scaled level, disabling per-kill death XP, and syncing its stats immediately on spawn.
/// </summary>
public class DungeonSpawner : MonoBehaviour
{

	[Header("References")]
	[SerializeField] private Transform aggressiveMobSpawnContainer;

	private DungeonEnemyTracker _dungeonEnemyTracker;
	private Coroutine _spawnRoutine;

	/// <summary>
	/// True while a round still has enemies waiting to be spawned.
	/// </summary>
	public bool IsSpawning { get; private set; }

	/// <summary>
	/// Number of enemies still scheduled to spawn in the current round.
	/// </summary>
	public int PendingSpawnCount { get; private set; }

	#region UNITY_LIFECYCLE

	private void Awake() => _dungeonEnemyTracker = GetComponent<DungeonEnemyTracker>();

	#endregion

	/// <summary>
	/// Fired when the round finishes spawning (passes total enemies spawned this round).
	/// </summary>
	public event Action<int> OnSpawningCompleted;

	/// <summary>
	/// Fired when the pending spawn count changes outside of an enemy registration event.
	/// </summary>
	public event Action OnPendingSpawnCountChanged;

	#region SPAWNING

	/// <summary>
	/// Pre-populates pending enemy count before wave spawning begins so HUD counts stay accurate during round delays.
	/// </summary>
	public void PrepareRound(int totalToSpawn)
	{
		StopSpawning();
		PendingSpawnCount = Mathf.Max(0, totalToSpawn);
		IsSpawning = PendingSpawnCount > 0;
		OnPendingSpawnCountChanged?.Invoke();
	}

	/// <summary>
	/// Starts spawning waves for the given dungeon round.
	/// </summary>
	public void StartSpawning(DungeonData currentDungeon, DungeonZone dungeonZone, int currentRound, int totalToSpawn)
	{
		// 1. Stop any in-progress spawn routine
		if (_spawnRoutine != null)
		{
			StopCoroutine(_spawnRoutine);
			_spawnRoutine = null;
		}

		// 2. Validate required dungeon data and spawn points
		if (currentDungeon == null || dungeonZone == null || totalToSpawn <= 0)
		{
			FinishSpawningEarly(0);
			return;
		}

		if (!HasValidSpawnPoint(dungeonZone.enemySpawnPoints))
		{
			Debug.LogError($"[DungeonSpawner] No valid enemy spawn points configured in zone '{dungeonZone.name}'.");
			FinishSpawningEarly(0);
			return;
		}

		// 3. Initialize spawn state and launch the wave routine
		PendingSpawnCount = totalToSpawn;
		IsSpawning = true;
		_spawnRoutine = StartCoroutine(SpawnWaveRoutine(currentDungeon, dungeonZone, currentRound, totalToSpawn));
	}

	/// <summary>
	/// Immediately halts enemy spawning and resets spawn counters.
	/// </summary>
	public void StopSpawning()
	{
		if (_spawnRoutine != null)
		{
			StopCoroutine(_spawnRoutine);
			_spawnRoutine = null;
		}

		IsSpawning = false;
		PendingSpawnCount = 0;
	}

	private IEnumerator SpawnWaveRoutine(DungeonData currentDungeon, DungeonZone dungeonZone, int currentRound, int totalToSpawn)
	{
		int enemiesSpawned = 0;
		int waveSize = Mathf.Max(1, currentDungeon.EnemiesPerWave);

		// 1. Spawn enemies in waves until the round target is reached
		while (enemiesSpawned < totalToSpawn)
		{
			// Wait if the game is paused before spawning the next wave
			while (PauseManager.IsGamePaused)
				yield return null;

			int enemiesInWave = Mathf.Min(waveSize, totalToSpawn - enemiesSpawned);

			for (int i = 0; i < enemiesInWave; i++)
			{
				GameObject enemyPrefab = currentDungeon.SelectRandomEligibleEnemy(currentRound);
				if (enemyPrefab == null)
				{
					Debug.LogWarning($"[DungeonSpawner] No eligible enemy prefab found for '{currentDungeon.name}' on Round {currentRound}. Stopping spawn.");
					FinishSpawningEarly(enemiesSpawned);
					yield break;
				}

				Transform spawnPoint = GetRandomValidSpawnPoint(dungeonZone.enemySpawnPoints);
				if (spawnPoint == null)
				{
					Debug.LogError($"[DungeonSpawner] No valid spawn point available in zone '{dungeonZone.name}'. Stopping spawn.");
					FinishSpawningEarly(enemiesSpawned);
					yield break;
				}

				// Instantiate the enemy and configure its round-scaled level & stats immediately
				GameObject enemy = Instantiate(enemyPrefab, spawnPoint.position, Quaternion.identity, aggressiveMobSpawnContainer);
				ConfigureSpawnedEnemy(enemy, currentDungeon, currentRound);

				// Decrement pending count before registering so Alive + Pending never spikes by +1
				PendingSpawnCount = Mathf.Max(0, PendingSpawnCount - 1);
				enemiesSpawned++;

				if (_dungeonEnemyTracker != null)
					_dungeonEnemyTracker.RegisterEnemy(enemy);
				else
					OnPendingSpawnCountChanged?.Invoke();
			}

			// 2. Wait for the wave delay while respecting game pause
			if (enemiesSpawned < totalToSpawn && currentDungeon.DelayBetweenWaves > 0f)
			{
				float elapsed = 0f;
				while (elapsed < currentDungeon.DelayBetweenWaves)
				{
					if (!PauseManager.IsGamePaused)
						elapsed += Time.deltaTime;
					yield return null;
				}
			}
		}

		// 3. Finalize spawning state and notify listeners
		PendingSpawnCount = 0;
		IsSpawning = false;
		_spawnRoutine = null;
		OnSpawningCompleted?.Invoke(enemiesSpawned);
	}

	private static void ConfigureSpawnedEnemy(GameObject enemy, DungeonData currentDungeon, int currentRound)
	{
		if (enemy == null || currentDungeon == null)
			return;

		// 1. Apply the round-scaled combat level and turn off per-kill death XP
		int enemyLevel = currentDungeon.GetEnemyLevelForRound(currentRound);
		if (enemy.TryGetComponent(out Level level))
		{
			level.SetEnemyLevel(enemyLevel);
			level.GrantExpOnDeath = false;
		}


		// 2. Recalculate EntityStats, Max HP, and Max MP based off level.
		if (enemy.TryGetComponent(out EntityStatProvider statProvider))
			statProvider.SyncStatsToLevel(refillToMax: true);
	}

	private void FinishSpawningEarly(int enemiesSpawned)
	{
		PendingSpawnCount = 0;
		IsSpawning = false;
		_spawnRoutine = null;
		OnPendingSpawnCountChanged?.Invoke();
		OnSpawningCompleted?.Invoke(enemiesSpawned);
	}

	private static bool HasValidSpawnPoint(List<Transform> spawnPoints)
	{
		if (spawnPoints == null || spawnPoints.Count == 0)
			return false;

		for (int i = 0; i < spawnPoints.Count; i++)
		{
			if (spawnPoints[i] != null)
				return true;
		}

		return false;
	}

	private static Transform GetRandomValidSpawnPoint(List<Transform> spawnPoints)
	{
		if (spawnPoints == null || spawnPoints.Count == 0)
			return null;

		// Try a random pick first for the common case where all entries are valid
		Transform candidate = spawnPoints[Random.Range(0, spawnPoints.Count)];
		if (candidate != null)
			return candidate;

		// Fall back to scanning for any valid transform if some entries were destroyed
		for (int i = 0; i < spawnPoints.Count; i++)
		{
			if (spawnPoints[i] != null)
				return spawnPoints[i];
		}

		return null;
	}

	#endregion
}
