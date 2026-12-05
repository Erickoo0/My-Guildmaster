using System.Collections.Generic;
using UnityEngine;
/// <summary>
/// Centralized runtime store for boolean game flags and integer game stats keyed by <see cref="GameFlagSo"/> and <see cref="GameStatSo"/>.
/// </summary>
public class GameFlagManager : MonoBehaviour
{
	[Header("System Stats")]
	[Tooltip("Stat asset mirrored automatically whenever the player's level changes.")]
	[SerializeField] private GameStatSo playerCurrentLevelStat;

	private readonly Dictionary<string, bool> _gameFlags = new Dictionary<string, bool>();
	private readonly Dictionary<string, int> _gameStats = new Dictionary<string, int>();

	public static GameFlagManager Instance { get; private set; }

	/// <summary>
	/// System stat asset updated automatically when player level changes.
	/// </summary>
	public GameStatSo PlayerCurrentLevelStat => playerCurrentLevelStat;

	public IReadOnlyDictionary<string, bool> GameFlags => _gameFlags;
	public IReadOnlyDictionary<string, int> GameStats => _gameStats;

	#region LIFECYCLE

	private void Awake()
	{
		if (Instance != null && Instance != this)
		{
			Debug.LogWarning("[GameFlagManager] Multiple GameFlagManagers detected. Destroying duplicate.");
			Destroy(gameObject);
			return;
		}

		Instance = this;
	}

	private void OnDestroy()
	{
		if (Instance == this)
			Instance = null;
	}

	#endregion

	#region FLAGS

	public IReadOnlyDictionary<string, bool> GetAllGameFlags() => _gameFlags;

	/// <summary>
	/// Updates the specified boolean flag and notifies listeners if its value changed.
	/// </summary>
	public void SetGameFlag(GameFlagSo flag, bool state)
	{
		if (flag == null)
			return;

		// 1. Check whether the flag already exists with the requested value
		string flagID = flag.FlagID;
		bool hasFlag = _gameFlags.TryGetValue(flagID, out bool currentState);

		// 2. Store the new value and broadcast change notification only when modified
		if (!hasFlag || currentState != state)
		{
			_gameFlags[flagID] = state;
			EventBus.NotifyGameFlagChanged(flag, state);
		}
	}

	/// <summary>
	/// Returns the current boolean value of the specified flag, defaulting to false if unset.
	/// </summary>
	public bool GetGameFlag(GameFlagSo flag)
	{
		if (flag == null)
			return false;

		return _gameFlags.TryGetValue(flag.FlagID, out bool flagState) && flagState;
	}

	#endregion

	#region STATS

	public IReadOnlyDictionary<string, int> GetAllGameStats() => _gameStats;

	/// <summary>
	/// Sets the specified integer stat and notifies listeners if its value changed.
	/// </summary>
	public void SetGameStat(GameStatSo gameStat, int value)
	{
		if (gameStat == null)
			return;

		// 1. Compare against the current stored or default value
		string statID = gameStat.StatID;
		bool hasStat = _gameStats.TryGetValue(statID, out int currentValue);
		int effectiveCurrent = hasStat ? currentValue : gameStat.DefaultValue;

		// 2. Store the updated value and broadcast change notification only when modified
		if (!hasStat || effectiveCurrent != value)
		{
			_gameStats[statID] = value;
			EventBus.NotifyGameStatChanged(gameStat, value);
		}
	}

	/// <summary>
	/// Adds <paramref name="delta"/> to the specified integer stat.
	/// </summary>
	public void IncrementGameStat(GameStatSo gameStat, int delta)
	{
		if (gameStat == null)
			return;

		int currentValue = GetGameStat(gameStat);
		SetGameStat(gameStat, currentValue + delta);
	}

	/// <summary>
	/// Returns the current value of the specified stat, or its configured default value if unset.
	/// </summary>
	public int GetGameStat(GameStatSo gameStat)
	{
		if (gameStat == null)
			return 0;

		return _gameStats.TryGetValue(gameStat.StatID, out int statValue)
			? statValue
			: gameStat.DefaultValue;
	}

	#endregion
}
