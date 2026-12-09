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

	#region EVENT_HANDLERS

	private void HandleLevelUpdated() => SyncStatsToLevel();

	#endregion

	#region HELPERS

	private void SyncStatsToLevel()
	{
		if (_level == null) return;

		if (_health != null)
			_health.RecalculateMaxHp(_level.LvlCurrent);

		if (_mana != null)
			_mana.RecalculateMaxMp(_level.LvlCurrent);

		if (_entityStats != null)
			_entityStats.RecalculateStats(_level.LvlCurrent);
	}

	#endregion

	#region LIFECYCLE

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
