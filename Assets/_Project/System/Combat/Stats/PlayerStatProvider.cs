using UnityEngine;
/// <summary>
/// Exposes the player's centralized stat components from PlayerStatsManager
/// and mirrors player level updates into GameFlagManager.
/// </summary>
public class PlayerStatProvider : MonoBehaviour, IStatProvider
{
	private Level _subscribedLevel;

	private void Start()
	{
		// Retry subscription in Start in case PlayerStatsManager initialized after this object's OnEnable
		TrySubscribeToLevel();
		UpdateGameStat();
	}

	private void OnEnable() => TrySubscribeToLevel();

	private void OnDisable()
	{
		if (_subscribedLevel != null)
		{
			_subscribedLevel.OnLevelUpdated -= UpdateGameStat;
			_subscribedLevel = null;
		}
	}

	public Health EntityHealth => PlayerStatsManager.Instance != null ? PlayerStatsManager.Instance.HealthComponent : null;
	public Mana EntityMana => PlayerStatsManager.Instance != null ? PlayerStatsManager.Instance.ManaComponent : null;
	public Level EntityLevel => PlayerStatsManager.Instance != null ? PlayerStatsManager.Instance.LevelComponent : null;
	public EntityStats EntityStats => PlayerStatsManager.Instance != null ? PlayerStatsManager.Instance.EntityStatsComponent : null;

	private void TrySubscribeToLevel()
	{
		if (_subscribedLevel != null) return;

		Level level = EntityLevel;
		if (level == null) return;

		_subscribedLevel = level;
		_subscribedLevel.OnLevelUpdated += UpdateGameStat;
	}

	private void UpdateGameStat()
	{
		Level level = EntityLevel;
		if (level == null || GameFlagManager.Instance == null) return;

		GameFlagManager.Instance.SetGameStat(GameFlagManager.Instance.PlayerCurrentLevelStat, level.LvlCurrent);
	}
}
