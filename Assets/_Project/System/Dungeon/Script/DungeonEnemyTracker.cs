using System;
using System.Collections.Generic;
using UnityEngine;
/// <summary>
/// Tracks active enemies spawned in the current dungeon round and reports count changes and clears.
/// </summary>
public class DungeonEnemyTracker : MonoBehaviour
{

	private readonly HashSet<GameObject> _currentEnemies = new HashSet<GameObject>();

	/// <summary>
	/// Number of currently alive, tracked dungeon enemies.
	/// </summary>
	public int ActiveEnemyCount => _currentEnemies.Count;

	private void OnEnable() => EventBus.OnEntityDeathRequested += HandleEntityDeath;
	private void OnDisable() => EventBus.OnEntityDeathRequested -= HandleEntityDeath;
	public event Action OnAllEnemiesCleared;
	public event Action<int> OnEnemyCountChanged;

	/// <summary>
	/// Registers a newly spawned dungeon enemy for tracking.
	/// </summary>
	public void RegisterEnemy(GameObject enemy)
	{
		if (enemy == null) return;
		if (!_currentEnemies.Add(enemy)) return;

		OnEnemyCountChanged?.Invoke(_currentEnemies.Count);
	}

	private void HandleEntityDeath(GameObject entity)
	{
		// 1. Remove the dying enemy if it belongs to this dungeon and prune any destroyed references
		bool wasTracked = entity != null && _currentEnemies.Remove(entity);
		int prunedCount = _currentEnemies.RemoveWhere(e => e == null);

		if (!wasTracked && prunedCount == 0)
			return;

		// 2. Notify listeners of the updated active enemy count
		OnEnemyCountChanged?.Invoke(_currentEnemies.Count);

		// 3. Signal when no tracked enemies remain alive
		if (_currentEnemies.Count == 0)
			OnAllEnemiesCleared?.Invoke();
	}

	/// <summary>
	/// Destroys all currently tracked enemies and resets tracking state.
	/// </summary>
	public void ClearDungeon()
	{
		// 1. Destroy every still-valid tracked enemy
		foreach (GameObject enemy in _currentEnemies)
		{
			if (enemy != null)
				Destroy(enemy);
		}

		// 2. Clear tracking state and notify listeners
		_currentEnemies.Clear();
		OnEnemyCountChanged?.Invoke(0);
	}
}
