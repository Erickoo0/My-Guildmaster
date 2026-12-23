using System.Collections.Generic;
using UnityEngine;
/// <summary>
/// Centralized runtime store for boolean game flags and integer game stats keyed by <see cref="GameFlagSo"/> and <see cref="GameStatSo"/>.
/// </summary>
public class GameFlagManager : MonoBehaviour, ISaveable
{
	[Header("System Stats")]
	[SerializeField] private GameStatSo playerCurrentLevelStat;

	[Header("Editor Direct Play Defaults")]
	[Tooltip("When pressing Play directly in this scene in the Unity Editor (bypassing Main Menu), automatically set the flags below to true.")]
	[SerializeField] private bool _applyDirectPlayFlagsInEditor = true;
	[SerializeField] private List<GameFlagSo> _directPlayTrueFlags = new List<GameFlagSo>();

	private readonly Dictionary<string, bool> _gameFlags = new Dictionary<string, bool>();
	private readonly Dictionary<string, int> _gameStats = new Dictionary<string, int>();

	public static GameFlagManager Instance { get; private set; }
	public GameStatSo PlayerCurrentLevelStat => playerCurrentLevelStat;
	public IReadOnlyDictionary<string, bool> GameFlags => _gameFlags;
	public IReadOnlyDictionary<string, int> GameStats => _gameStats;
	public int LoadPriority => 0;

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void ResetStatics() => Instance = null;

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

#if UNITY_EDITOR
		ApplyDirectPlayEditorFlags();
#endif
	}

	private void OnDestroy()
	{
		if (Instance == this)
			Instance = null;
	}

#if UNITY_EDITOR
	/// <summary>
	/// Pre-sets configured flags to true when launching this scene directly in the Unity Editor,
	/// skipping scenes loaded via <see cref="SceneTransitionManager"/> (New Game / Load Game).
	/// </summary>
	private void ApplyDirectPlayEditorFlags()
	{
		// 1. Skip if disabled or no direct-play flags are configured
		if (!_applyDirectPlayFlagsInEditor || _directPlayTrueFlags == null || _directPlayTrueFlags.Count == 0)
			return;

		// 2. Skip when arriving through SceneTransitionManager (e.g., Main Menu New Game or Load Game)
		bool isFromSceneTransition = SceneTransitionManager.Instance != null && SceneTransitionManager.Instance.IsTransitioning;
		if (isFromSceneTransition)
			return;

		// 3. Pre-populate configured flags before Start() runs on NPCs and cutscene triggers
		for (int i = 0; i < _directPlayTrueFlags.Count; i++)
		{
			GameFlagSo flag = _directPlayTrueFlags[i];
			if (flag == null || string.IsNullOrEmpty(flag.FlagID))
				continue;

			_gameFlags[flag.FlagID] = true;
		}
	}
#endif

	#endregion

	#region FLAGS

	public IReadOnlyDictionary<string, bool> GetAllGameFlags() => _gameFlags;

	/// <summary>
	/// Updates the specified boolean flag and notifies listeners if its Value changed.
	/// </summary>
	public void SetGameFlag(GameFlagSo flag, bool state)
	{
		if (flag == null)
			return;

		// 1. Check whether the flag already exists with the requested Value
		string flagID = flag.FlagID;
		bool hasFlag = _gameFlags.TryGetValue(flagID, out bool currentState);

		// 2. Store the new Value and broadcast change notification only when modified
		if (!hasFlag || currentState != state)
		{
			_gameFlags[flagID] = state;
			EventBus.NotifyGameFlagChanged(flag, state);
		}
	}

	/// <summary>
	/// Returns the current boolean Value of the specified flag, defaulting to false if unset.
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
	/// Sets the specified integer stat and notifies listeners if its Value changed.
	/// </summary>
	public void SetGameStat(GameStatSo gameStat, int value)
	{
		if (gameStat == null)
			return;

		// 1. Compare against the current stored or default Value
		string statID = gameStat.StatID;
		bool hasStat = _gameStats.TryGetValue(statID, out int currentValue);
		int effectiveCurrent = hasStat ? currentValue : gameStat.DefaultValue;

		// 2. Store the updated Value and broadcast change notification only when modified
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
	/// Returns the current Value of the specified stat, or its configured default Value if unset.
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

	#region SAVE_LOAD

	/// <summary>
	/// Serializes all boolean flags and integer stats into <paramref name="saveData"/>.
	/// </summary>
	public void PopulateSaveData(SaveData saveData)
	{
		if (saveData == null)
			return;

		// 1. Reset saved data output lists to avoid duplicate entries
		saveData.SavedFlagsList.Clear();
		saveData.SavedStatsList.Clear();

		// 2. Serialize all GameFlags
		foreach (KeyValuePair<string, bool> flag in _gameFlags)
		{
			if (string.IsNullOrEmpty(flag.Key))
				continue;

			saveData.SavedFlagsList.Add(new SavedFlag
			{
				FlagID = flag.Key,
				Value = flag.Value
			});
		}

		// 3. Serialize all GameStats
		foreach (KeyValuePair<string, int> stat in _gameStats)
		{
			if (string.IsNullOrEmpty(stat.Key))
				continue;

			saveData.SavedStatsList.Add(new SavedStat
			{
				StatID = stat.Key,
				Value = stat.Value
			});
		}
	}

	/// <summary>
	/// Restores all boolean flags and integer stats from <paramref name="saveData"/>.
	/// </summary>
	public void LoadFromSaveData(SaveData saveData)
	{
		if (saveData == null)
			return;

		// 1. Clear current runtime dictionaries before applying saved values
		_gameFlags.Clear();
		_gameStats.Clear();

		// 2. Restore GameFlags
		if (saveData.SavedFlagsList != null)
		{
			foreach (SavedFlag savedFlag in saveData.SavedFlagsList)
			{
				if (!string.IsNullOrEmpty(savedFlag.FlagID))
					_gameFlags[savedFlag.FlagID] = savedFlag.Value;
			}
		}

		// 3. Restore GameStats
		if (saveData.SavedStatsList != null)
		{
			foreach (SavedStat savedStat in saveData.SavedStatsList)
			{
				if (!string.IsNullOrEmpty(savedStat.StatID))
					_gameStats[savedStat.StatID] = savedStat.Value;
			}
		}
	}

	#endregion
}
