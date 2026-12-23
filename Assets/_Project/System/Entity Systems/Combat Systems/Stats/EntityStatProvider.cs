using UnityEngine;
/// <summary>
/// Exposes local stat components on a non-player entity and keeps them synchronized with its Level component.
/// </summary>
public class EntityStatProvider : MonoBehaviour, IStatProvider
{
	private EntityStats _entityStats;
	private Health _health;
	private Level _level;
	private Mana _mana;

	public Health EntityHealth => _health;
	public Mana EntityMana => _mana;
	public Level EntityLevel => _level;
	public EntityStats EntityStats => _entityStats;

	#region PUBLIC_API

	public void SyncStatsToLevel(bool refillToMax = true)
	{
		if (_level == null)
			return;

		int currentLevel = _level.LvlCurrent;

		// 1. Recalculate EntityStats first so Health and Mana read current MaxHp/MaxMp modifiers
		if (_entityStats != null)
			_entityStats.RecalculateStats(currentLevel);

		if (_health != null)
			_health.RecalculateMaxHp(currentLevel, refillToMax);

		if (_mana != null)
			_mana.RecalculateMaxMp(currentLevel, refillToMax);
	}

	#endregion

	#region EVENT_HANDLERS

	private void HandleLevelUpdated() => SyncStatsToLevel(refillToMax: true);

	#endregion

	#region UNITY_LIFECYCLE

	private void Awake()
	{
		_health = GetComponent<Health>();
		_mana = GetComponent<Mana>();
		_level = GetComponent<Level>();
		_entityStats = GetComponent<EntityStats>();
	}

	private void OnEnable()
	{
		if (_level != null)
			_level.OnLevelUpdated += HandleLevelUpdated;
	}

	private void Start() => SyncStatsToLevel();

	private void OnDisable()
	{
		if (_level != null)
			_level.OnLevelUpdated -= HandleLevelUpdated;
	}

	#endregion
}
