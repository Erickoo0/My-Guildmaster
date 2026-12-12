using UnityEngine;
/// <summary>
/// Saves and restores the player's world Position, level, experience, HP, MP, and derived combat stats.
/// </summary>
public class PlayerStatsPersistance : MonoBehaviour, ISaveable
{
	private EntityStats _entityStatsComponent;
	private Health _healthComponent;
	private Level _levelComponent;
	private Mana _manaComponent;
	private GameObject _player;

	#region LIFECYCLE

	private void Awake()
	{
		_player = GameObject.FindGameObjectWithTag("Player");
		_healthComponent = GetComponent<Health>();
		_manaComponent = GetComponent<Mana>();
		_levelComponent = GetComponent<Level>();
		_entityStatsComponent = GetComponent<EntityStats>();
	}

	#endregion

	public int LoadPriority => 20;

	#region SAVE_LOAD

	/// <summary>
	/// Captures the player's current position and stat values into <paramref name="saveData"/>.
	/// </summary>
	public void PopulateSaveData(SaveData saveData)
	{
		if (saveData == null)
			return;

		// 1. Save player world position
		saveData.PlayerPosition = _player != null ? _player.transform.position : transform.position;

		// 2. Save current and max health and mana
		if (_healthComponent != null)
		{
			saveData.HpCurrent = _healthComponent.HpCurrent;
			saveData.HpMax = _healthComponent.HpMax;
		}

		if (_manaComponent != null)
		{
			saveData.MpCurrent = _manaComponent.MpCurrent;
			saveData.MpMax = _manaComponent.MpMax;
		}

		// 3. Save current level and experience
		if (_levelComponent != null)
		{
			saveData.LvlCurrent = _levelComponent.LvlCurrent;
			saveData.ExpCurrent = _levelComponent.ExpCurrent;
		}
	}

	/// <summary>
	/// Restores player position, level, derived max stats (without refilling), and exact saved HP/MP silently.
	/// </summary>
	public void LoadFromSaveData(SaveData saveData)
	{
		if (saveData == null) return;

		// 1. Restore the player's world Position and sync this manager immediately
		if (_player != null)
			_player.transform.position = saveData.PlayerPosition;

		transform.position = saveData.PlayerPosition;

		// 2. Restore level and experience first so max HP, max MP, and combat stats use the loaded level
		int loadedLevel = 1;
		if (_levelComponent != null)
		{
			_levelComponent.SetLevelAndExp(saveData.LvlCurrent, saveData.ExpCurrent);
			loadedLevel = _levelComponent.LvlCurrent;

			if (GameFlagManager.Instance != null)
				GameFlagManager.Instance.SetGameStat(GameFlagManager.Instance.PlayerCurrentLevelStat, loadedLevel);
		}

		// 3. Recalculate derived max stats without refilling, then restore saved HP/MP without floating text
		if (_healthComponent != null)
		{
			_healthComponent.RecalculateMaxHp(loadedLevel, refillToMax: false);
			_healthComponent.SetHpSilent(saveData.HpCurrent);
		}

		if (_manaComponent != null)
		{
			_manaComponent.RecalculateMaxMp(loadedLevel, refillToMax: false);
			_manaComponent.SetMpSilent(saveData.MpCurrent);
		}

		if (_entityStatsComponent != null)
			_entityStatsComponent.RecalculateStats(loadedLevel);
	}

	#endregion
}
