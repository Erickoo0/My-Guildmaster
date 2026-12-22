using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Serialization;
using UnityEngine.UI;
/// <summary>
/// Central singleton owning the player's Health, Mana, Level, and EntityStats components,
/// synchronizing them on level-up, granting combat EXP, and updating the player stats menu UI.
/// </summary>
public class PlayerStatsManager : MonoBehaviour
{
	[Header("References")]
	[SerializeField] private SpriteRenderer _playerSpriteRenderer;
	[FormerlySerializedAs("playerStatsPanel")]
	[SerializeField] private GameObject _playerStatsPanel;

	[Header("Core Stats UI")]
	[FormerlySerializedAs("playerPortrait")]
	[SerializeField] private Image _playerPortrait;
	[FormerlySerializedAs("playerHpText")]
	[SerializeField] private TextMeshProUGUI _playerHpText;
	[FormerlySerializedAs("playerMpText")]
	[SerializeField] private TextMeshProUGUI _playerMpText;
	[FormerlySerializedAs("playerLvlText")]
	[SerializeField] private TextMeshProUGUI _playerLvlText;
	[FormerlySerializedAs("playerExpText")]
	[SerializeField] private TextMeshProUGUI _playerExpText;

	[Header("Combat & Defense UI")]
	[FormerlySerializedAs("playerAttackText")]
	[SerializeField] private TextMeshProUGUI _playerAttackPowerText;
	[FormerlySerializedAs("playerArmorText")]
	[SerializeField] private TextMeshProUGUI _playerDefenseText;
	[FormerlySerializedAs("playerElementalStatsText")]
	[SerializeField] private TextMeshProUGUI _playerElementalPowersText;

	private GameObject _player;

	public static PlayerStatsManager Instance { get; private set; }

	public Health HealthComponent { get; private set; }
	public Mana ManaComponent { get; private set; }
	public Level LevelComponent { get; private set; }
	public EntityStats EntityStatsComponent { get; private set; }

	#region HELPERS

	private void UpdateStatsMenu()
	{
		// 1. Update core resource and progression labels
		if (_playerHpText != null && HealthComponent != null)
		{
			string shieldSuffix = HealthComponent.ShieldCurrent > 0f ? $" (+{HealthComponent.ShieldCurrent:F0})" : string.Empty;
			_playerHpText.text = $"HP: {HealthComponent.HpCurrent:F0}/{HealthComponent.HpMax:F0}{shieldSuffix}";
		}

		if (_playerMpText != null && ManaComponent != null)
			_playerMpText.text = $"MP: {ManaComponent.MpCurrent:F0}/{ManaComponent.MpMax:F0}";

		if (_playerLvlText != null && LevelComponent != null)
			_playerLvlText.text = $"Lvl: {LevelComponent.LvlCurrent}";

		if (_playerExpText != null && LevelComponent != null)
			_playerExpText.text = $"Exp: {LevelComponent.ExpCurrent}/{LevelComponent.ExpToNextLvl}";

		// 2. Update combat defense (%DR), attack power, crit stats, and elemental powers
		if (EntityStatsComponent == null)
			return;

		if (_playerDefenseText != null)
		{
			float drPercent = ProgressionFormulas.CalculateDamageReductionRatio(EntityStatsComponent.Defense)*100f;
			_playerDefenseText.text = $"Defense: {EntityStatsComponent.Defense:F0} ({drPercent:F0}% DR)";
		}

		if (_playerAttackPowerText != null)
		{
			float critPct = EntityStatsComponent.CritChance*100f;
			float critDmgPct = EntityStatsComponent.CritDamageMultiplier*100f;
			_playerAttackPowerText.text = $"Atk Power: {EntityStatsComponent.AttackPower:F0} | Crit: {critPct:F0}% ({critDmgPct:F0}%)";
		}
		if (_playerElementalPowersText != null)
		{
			_playerElementalPowersText.text =
				$"Physical Power: {EntityStatsComponent.AttackPowerPhysical:F0}\n" +
				$"Fire Power: {EntityStatsComponent.AttackPowerFire:F0}\n" +
				$"Water Power: {EntityStatsComponent.AttackPowerWater:F0}\n" +
				$"Earth Power: {EntityStatsComponent.AttackPowerEarth:F0}\n" +
				$"Air Power: {EntityStatsComponent.AttackPowerAir:F0}\n" +
				$"Light Power: {EntityStatsComponent.AttackPowerLight:F0}\n" +
				$"Dark Power: {EntityStatsComponent.AttackPowerDark:F0}";
		}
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

		// 2. Cache local stat components
		HealthComponent = GetComponent<Health>();
		ManaComponent = GetComponent<Mana>();
		LevelComponent = GetComponent<Level>();
		EntityStatsComponent = GetComponent<EntityStats>();

		// 3. Locate player reference and portrait sprite renderer if not assigned in Inspector
		_player = GameObject.FindGameObjectWithTag("Player");
		if (_playerSpriteRenderer == null && _player != null)
		{
			Transform visualComponent = _player.transform.Find("Visual");
			if (visualComponent != null)
				_playerSpriteRenderer = visualComponent.GetComponent<SpriteRenderer>();
		}

		UpdateStatsMenu();
	}

	private void OnEnable()
	{
		if (Instance != this) return;

		if (HealthComponent != null)
		{
			HealthComponent.OnHpUpdated += HandleStatsChanged;
			HealthComponent.OnShieldUpdated += HandleStatsChanged;
		}

		if (ManaComponent != null)
			ManaComponent.OnMpUpdated += HandleStatsChanged;

		if (LevelComponent != null)
		{
			LevelComponent.OnLevelUpdated += HandleLevelUp;
			LevelComponent.OnLevelUpdated += HandleStatsChanged;
			LevelComponent.OnExperienceGained += HandleStatsChanged;
		}

		if (EntityStatsComponent != null)
			EntityStatsComponent.OnStatsRecalculated += HandleStatsChanged;

		EventBus.OnEntityDeathRequested += HandleEntityDeath;
	}

	private void Start()
	{
		SyncStatsToLevel(refillToMax: true);
		UpdateStatsMenu();
	}

	private void LateUpdate()
	{
		if (_player != null)
			transform.position = _player.transform.position;
	}

	private void OnDisable()
	{
		if (HealthComponent != null)
		{
			HealthComponent.OnHpUpdated -= HandleStatsChanged;
			HealthComponent.OnShieldUpdated -= HandleStatsChanged;
		}

		if (ManaComponent != null)
			ManaComponent.OnMpUpdated -= HandleStatsChanged;

		if (LevelComponent != null)
		{
			LevelComponent.OnLevelUpdated -= HandleLevelUp;
			LevelComponent.OnLevelUpdated -= HandleStatsChanged;
			LevelComponent.OnExperienceGained -= HandleStatsChanged;
		}

		if (EntityStatsComponent != null)
			EntityStatsComponent.OnStatsRecalculated -= HandleStatsChanged;

		EventBus.OnEntityDeathRequested -= HandleEntityDeath;
	}

	private void OnDestroy()
	{
		if (Instance == this)
			Instance = null;
	}

	#endregion

	#region PUBLIC_API

	/// <summary>
	/// Recalculates EntityStats and then MaxHp and MaxMp.
	/// </summary>
	public void SyncStatsToLevel(bool refillToMax = true)
	{
		if (LevelComponent == null)
			return;

		int currentLvl = LevelComponent.LvlCurrent;

		if (EntityStatsComponent != null)
			EntityStatsComponent.RecalculateStats(currentLvl);

		if (HealthComponent != null)
			HealthComponent.RecalculateMaxHp(currentLvl, refillToMax);

		if (ManaComponent != null)
			ManaComponent.RecalculateMaxMp(currentLvl, refillToMax);
	}

	/// <summary>
	/// Fully restores player's vitals.
	/// </summary>
	public void RestoreFullVitals(bool clearShield = true)
	{
		if (HealthComponent != null)
		{
			if (clearShield)
				HealthComponent.ClearShield();

			HealthComponent.RestoreFull(silent: true);
		}

		ManaComponent?.RestoreFull();
	}

	/// <summary>
	/// Opens or closes the player stats menu panel in response to input.
	/// </summary>
	public void ToggleMenu(InputAction.CallbackContext context)
	{
		if (!context.performed || _playerStatsPanel == null) return;

		if (!_playerStatsPanel.activeSelf)
			EventBus.RequestOpenMenu(_playerStatsPanel);
		else
			EventBus.RequestCloseMenu(_playerStatsPanel);

		if (_playerPortrait != null && _playerSpriteRenderer != null)
			_playerPortrait.sprite = _playerSpriteRenderer.sprite;
	}

	#endregion

	#region EVENT_HANDLERS

	private void HandleLevelUp()
	{
		SyncStatsToLevel(refillToMax: true);

		if (LevelComponent != null)
			EventBus.RequestAnnouncement(AnnouncementRequest.Toast("Level Up!", $"Reached Level {LevelComponent.LvlCurrent}"));
	}

	private void HandleStatsChanged() => UpdateStatsMenu();

	private void HandleEntityDeath(GameObject entity)
	{
		if (entity == null || entity == _player || entity == gameObject || LevelComponent == null)
			return;

		// 1. Tower enemies do not award EXP per kill. Dungeon Xp is bundled into DungeonRewards
		if (DungeonController.Instance != null && DungeonController.Instance.IsDungeonActive)
			return;

		// 2. Award the defeated entity's EXP yield to the player when enabled on that entity
		if (entity.TryGetComponent(out Level entityLevelComponent) && entityLevelComponent.GrantExpOnDeath && entityLevelComponent.ExpYield > 0)
			LevelComponent.AddExperience(entityLevelComponent.ExpYield);
	}

	#endregion
}
