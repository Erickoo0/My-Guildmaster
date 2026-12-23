using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
/// <summary>
/// Coordinates dungeon lifecycle, endless scaling rounds, HP/MP recovery checkpoints,
/// and total enemies remaining across waves.
/// </summary>
public class DungeonController : MonoBehaviour
{

	[Header("Dungeon Database")]
	[Tooltip("A list of all biomes/dungeons.")]
	[SerializeField] private List<DungeonData> dungeonLibrary;

	private DungeonData _currentDungeon;
	private int _currentRound;
	private DungeonZone _currentZone;
	private DungeonEnemyTracker _dungeonEnemyTracker;
	private DungeonSpawner _dungeonSpawner;
	private bool _isDungeonActive;
	private Coroutine _roundRoutine;

	public static DungeonController Instance { get; private set; }

	/// <summary>
	/// Total enemies remaining in the current round (currently alive plus unspawned waves).
	/// </summary>
	public int TotalEnemiesRemaining =>
		(_dungeonEnemyTracker != null ? _dungeonEnemyTracker.ActiveEnemyCount : 0) +
		(_dungeonSpawner != null ? _dungeonSpawner.PendingSpawnCount : 0);

	public bool IsDungeonActive => _isDungeonActive;
	public int CurrentRound => _currentRound;

	public event Action OnDungeonStarted;
	public event Action OnDungeonEnded;
	public event Action<int> OnRoundStarted;
	public event Action<int> OnEnemiesRemainingChanged;

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void ResetStatics() => Instance = null;

	#region PUBLIC_API

	/// <summary>
	/// Ends the active dungeon immediately when the player faints.
	/// Outputs the dungeon data and round reached, then stops waves, clears enemies, and resets state.
	/// </summary>
	public bool EndRunForFaint(out DungeonData endedDungeon, out int roundReached)
	{
		if (!_isDungeonActive)
		{
			endedDungeon = null;
			roundReached = 0;
			return false;
		}

		endedDungeon = _currentDungeon;
		roundReached = Mathf.Max(1, _currentRound);
		StopAndResetDungeon();
		return true;
	}

	#endregion

	#region UNITY_LIFECYCLE

	private void Awake()
	{
		if (Instance != null && Instance != this)
		{
			Destroy(gameObject);
			return;
		}
		Instance = this;

		_dungeonSpawner = GetComponent<DungeonSpawner>();
		_dungeonEnemyTracker = GetComponent<DungeonEnemyTracker>();
	}

	private void Start()
	{
		// 1. Subscribe to location, enemy tracker, and spawner events
		if (LocationManager.Instance != null)
			LocationManager.Instance.OnLocationChanged += HandleLocationChanged;

		if (_dungeonEnemyTracker != null)
		{
			_dungeonEnemyTracker.OnAllEnemiesCleared += HandleAllEnemiesCleared;
			_dungeonEnemyTracker.OnEnemyCountChanged += HandleTrackerEnemyCountChanged;
		}

		if (_dungeonSpawner != null)
		{
			_dungeonSpawner.OnSpawningCompleted += HandleSpawningCompleted;
			_dungeonSpawner.OnPendingSpawnCountChanged += HandlePendingSpawnCountChanged;
		}

		// 2. Check current location on startup in case Play starts inside a dungeon
		if (LocationManager.Instance != null)
			HandleLocationChanged(LocationManager.Instance.CurrentLocation);
	}

	private void OnDestroy()
	{
		if (LocationManager.Instance != null)
			LocationManager.Instance.OnLocationChanged -= HandleLocationChanged;

		if (_dungeonEnemyTracker != null)
		{
			_dungeonEnemyTracker.OnAllEnemiesCleared -= HandleAllEnemiesCleared;
			_dungeonEnemyTracker.OnEnemyCountChanged -= HandleTrackerEnemyCountChanged;
		}

		if (_dungeonSpawner != null)
		{
			_dungeonSpawner.OnSpawningCompleted -= HandleSpawningCompleted;
			_dungeonSpawner.OnPendingSpawnCountChanged -= HandlePendingSpawnCountChanged;
		}

		if (Instance == this)
			Instance = null;
	}

	#endregion

	#region DUNGEON_FLOW

	private void HandleLocationChanged(GameLocationSo newLocation)
	{
		if (newLocation == null)
		{
			if (_isDungeonActive)
				StopAndResetDungeon();
			return;
		}

		if (dungeonLibrary == null || dungeonLibrary.Count == 0)
			return;

		// 1. Find a dungeon definition matching the new location
		DungeonData foundDungeon = dungeonLibrary.Find(d => d != null && d.DungeonLocation == newLocation);

		// 2. Start the dungeon if its zone is registered, or stop the active dungeon when leaving
		if (foundDungeon != null)
		{
			if (DungeonZone.Registry.TryGetValue(newLocation, out DungeonZone foundZone))
			{
				// Ignore duplicate location notifications for the currently active dungeon
				if (_isDungeonActive && _currentDungeon == foundDungeon && _currentZone == foundZone)
					return;

				// Clean up any previous dungeon before entering a different one
				if (_isDungeonActive)
					StopAndResetDungeon();

				StartDungeon(foundDungeon, foundZone);
			} else
			{
				Debug.LogWarning($"[DungeonController] {newLocation} is configured as a dungeon, but no DungeonZone is registered.");

				if (_isDungeonActive)
					StopAndResetDungeon();
			}
		} else if (_isDungeonActive)
		{
			StopAndResetDungeon();
		}
	}

	private void StartDungeon(DungeonData dungeon, DungeonZone zone)
	{
		// 1. Initialize dungeon state
		_currentDungeon = dungeon;
		_currentZone = zone;
		_currentRound = 1;
		_isDungeonActive = true;

		// 2. Notify listeners that the dungeon has started before dispatching Round 1 state
		OnDungeonStarted?.Invoke();

		// 3. Begin the first round
		BeginCurrentRound();
	}

	private void StopAndResetDungeon()
	{
		// 1. Stop any pending round delay coroutine
		if (_roundRoutine != null)
		{
			StopCoroutine(_roundRoutine);
			_roundRoutine = null;
		}

		// 2. Reset dungeon state
		_isDungeonActive = false;
		_currentRound = 0;
		_currentDungeon = null;
		_currentZone = null;

		// 3. Stop spawning, clear tracked enemies, and notify listeners
		_dungeonSpawner?.StopSpawning();
		_dungeonEnemyTracker?.ClearDungeon();
		OnEnemiesRemainingChanged?.Invoke(0);
		OnDungeonEnded?.Invoke();
	}

	#endregion

	#region ROUND_CONTROL

	private void BeginCurrentRound()
	{
		if (!_isDungeonActive || _currentDungeon == null)
			return;

		// 1. Calculate total enemies for this round and pre-register the pending count
		int totalToSpawn = Mathf.Max(
			1,
			_currentDungeon.BaseEnemyCount + ((_currentRound - 1) * _currentDungeon.EnemiesPerRoundScaling));

		_dungeonSpawner?.PrepareRound(totalToSpawn);

		// 2. Notify HUD listeners of the new round and full enemies-remaining count
		OnRoundStarted?.Invoke(_currentRound);
		NotifyEnemiesRemainingChanged();

		// 3. Start the pause-aware pre-round delay before spawning Wave 1
		if (_roundRoutine != null)
			StopCoroutine(_roundRoutine);

		_roundRoutine = StartCoroutine(BeginRoundRoutine(totalToSpawn));
	}

	private IEnumerator BeginRoundRoutine(int totalToSpawn)
	{
		// 1. Wait for the inter-round delay while respecting game pause
		float delay = _currentDungeon != null ? _currentDungeon.DelayBetweenRounds : 0f;
		float elapsed = 0f;
		while (elapsed < delay)
		{
			if (!PauseManager.IsGamePaused)
				elapsed += Time.deltaTime;
			yield return null;
		}

		_roundRoutine = null;

		// 2. Guard against the dungeon ending during the delay
		if (!_isDungeonActive || _currentDungeon == null || _currentZone == null || _dungeonSpawner == null)
			yield break;

		// 3. Begin spawning waves for the round
		_dungeonSpawner.StartSpawning(_currentDungeon, _currentZone, _currentRound, totalToSpawn);
	}

	private void HandleTrackerEnemyCountChanged(int _) => NotifyEnemiesRemainingChanged();
	private void HandlePendingSpawnCountChanged() => NotifyEnemiesRemainingChanged();

	private void HandleAllEnemiesCleared()
	{
		if (!_isDungeonActive)
			return;

		// Wait until all scheduled waves for this round have finished spawning
		if (_dungeonSpawner != null && _dungeonSpawner.IsSpawning)
			return;

		TryAdvanceRound();
	}

	private void HandleSpawningCompleted(int enemiesSpawned)
	{
		if (!_isDungeonActive)
			return;

		NotifyEnemiesRemainingChanged();

		// Abort the dungeon instead of spinning empty rounds if nothing could spawn
		if (enemiesSpawned <= 0)
		{
			Debug.LogWarning("[DungeonController] Round ended with 0 enemies spawned. Stopping dungeon.");
			StopAndResetDungeon();
			return;
		}

		// Advance immediately if the player already killed every spawned enemy before the final wave ended
		if (_dungeonEnemyTracker == null || _dungeonEnemyTracker.ActiveEnemyCount == 0)
			TryAdvanceRound();
	}

	private void NotifyEnemiesRemainingChanged()
	{
		if (!_isDungeonActive)
			return;

		OnEnemiesRemainingChanged?.Invoke(TotalEnemiesRemaining);
	}

	private void TryAdvanceRound()
	{
		if (!_isDungeonActive)
			return;

		// 1. Restore vitals if the player just cleared a checkpoint floor
		int clearedRound = _currentRound;
		TryApplyCheckpointRecovery(clearedRound);

		// 2. Advance to the next round
		_currentRound++;
		BeginCurrentRound();
	}

	private void TryApplyCheckpointRecovery(int clearedRound)
	{
		if (_currentDungeon == null || _currentDungeon.CheckpointInterval <= 0)
			return;

		// If the cleared round does not cleanly divide by CheckpointInterval do nothing
		if (clearedRound <= 0 || clearedRound % _currentDungeon.CheckpointInterval != 0)
			return;

		// If checkpoint, heal vitals
		PlayerStatsManager.Instance?.RestoreFullVitals(clearShield: true);
		EventBus.RequestAnnouncement(AnnouncementRequest.Toast($"Floor {clearedRound} Cleared!", "HP & MP Restored"));
	}

	#endregion
}
