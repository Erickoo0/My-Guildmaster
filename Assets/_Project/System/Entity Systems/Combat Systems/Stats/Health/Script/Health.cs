using System;
using UnityEngine;
/// <summary>
/// Tracks an entity's current and maximum HP, floating combat text notifications, and death handling.
/// </summary>
public class Health : MonoBehaviour
{

	[Header("References")]
	[Tooltip("The actual object the health component belongs to")]
	[SerializeField] private GameObject entityRoot;

	[Header("HP Scaling Settings")]
	[SerializeField, Min(1f)] private float _hpLvl1 = 200f;
	[SerializeField, Min(1f)] private float _hpLvl100 = 5000f;

	[Header("Behavior Settings")]
	[SerializeField] private bool destroyOnDeath = true;

	[Header("Audio Settings")]
	[SerializeField] private SoundCueSo _deathSfx;
	[SerializeField] private bool _useDefaultDeathSfx = true;

	[HideInInspector] public float HpMax;
	private EntityStats _entityStats;
	private float _hpCurrent;
	private bool _isDead;
	private int _lastCalculatedLevel = 1;
	private float _shieldCurrent;

	public float ShieldCurrent => _shieldCurrent;
	public bool IsDead => _isDead;
	public float HpCurrent
	{
		get => _hpCurrent;
		set
		{
			// 1. Clamp the new HP and reset death state if restored above zero
			float hpPrevious = _hpCurrent;
			_hpCurrent = Mathf.Clamp(value, 0f, HpMax);

			if (_hpCurrent > 0f)
				_isDead = false;

			// 2. Emit floating combat text and notify listeners when HP changes
			if (!Mathf.Approximately(_hpCurrent, hpPrevious))
			{
				int differenceRounded = Mathf.RoundToInt(_hpCurrent - hpPrevious);
				if (differenceRounded != 0)
					EventBus.RequestFloatingText(differenceRounded, transform.position);

				OnHpUpdated?.Invoke();
			}

			// 3. Trigger death once when HP reaches zero
			if (_hpCurrent <= 0f && !_isDead)
				SetDead();
		}
	}

	public event Action OnHpUpdated;
	public event Action OnShieldUpdated;
	public event Action OnDeath;

	#region UNITY_LIFECYCLE

	private void Awake()
	{
		if (entityRoot == null)
			entityRoot = gameObject;

		_entityStats = GetComponent<EntityStats>();

		// Assign directly so spawning an entity does not emit floating heal text
		float hpMultiplier = _entityStats != null ? _entityStats.HpMultiplier : 1f;
		HpMax = Mathf.Max(1f, _hpLvl1 * hpMultiplier);
		_hpCurrent = HpMax;
		_shieldCurrent = 0f;
		_isDead = false;
	}

	private void OnEnable()
	{
		if (_entityStats != null)
			_entityStats.OnStatsRecalculated += HandleStatsRecalculated;
	}

	private void OnDisable()
	{
		if (_entityStats != null)
			_entityStats.OnStatsRecalculated -= HandleStatsRecalculated;
	}

	#endregion

	#region PUBLIC_API

	/// <summary>
	/// Routes incoming combat damage through <see cref="ShieldCurrent"/> first. Then drains <see cref="HpCurrent"/>
	/// with any overflow damage while still displaying accurate floating damage text (with optional crit styling).
	/// </summary>
	public void ApplyDamage(float damage, bool isCrit = false)
	{
		if (damage <= 0f || _isDead)
			return;

		// 1. Apply damage to shield
		float remainingDamage = damage;
		if (_shieldCurrent > 0f)
		{
			float absorbed = Mathf.Min(_shieldCurrent, remainingDamage);
			_shieldCurrent -= absorbed;
			remainingDamage -= absorbed;
			OnShieldUpdated?.Invoke();
		}

		// 2. If the shield absorbed the entire hit, emit floating damage and refresh UI
		if (remainingDamage <= 0f)
		{
			int absorbedRounded = Mathf.RoundToInt(damage);
			if (absorbedRounded > 0)
				EventBus.RequestFloatingText(-absorbedRounded, transform.position, isCrit);

			OnHpUpdated?.Invoke();
			return;
		}

		// 3. Apply remaining damage directly to _hpCurrent so the full hit emits once with accurate crit styling
		float hpPrevious = _hpCurrent;
		_hpCurrent = Mathf.Clamp(_hpCurrent - remainingDamage, 0f, HpMax);

		int totalRounded = Mathf.RoundToInt(damage);
		if (totalRounded > 0)
			EventBus.RequestFloatingText(-totalRounded, transform.position, isCrit);

		if (!Mathf.Approximately(_hpCurrent, hpPrevious))
			OnHpUpdated?.Invoke();

		if (_hpCurrent <= 0f && !_isDead)
			SetDead();
	}

	/// <summary>
	/// Recalculates max HP from entity's level using <see cref="ProgressionFormulas"/>, its <see cref="EntityArchetype"/>,
	/// and any active <see cref="EntityStatType.MaxHp"/> modifiers on <see cref="EntityStats"/>.
	/// </summary>
	public void RecalculateMaxHp(int currentLevel, bool refillToMax = true)
	{
		_lastCalculatedLevel = Mathf.Max(1, currentLevel);

		// 1. Evaluate level base Hp scaled by EntityStats.HpMultiplier
		float hpMultiplier = _entityStats != null ? _entityStats.HpMultiplier : 1f;
		float levelBaseMaxHp = ProgressionFormulas.CalculateScaledStat(_hpLvl1, _hpLvl100, _lastCalculatedLevel) * hpMultiplier;

		// 2. Apply any Flat/Percent MaxHp modifiers
		float modifiedMaxHp = _entityStats != null ? _entityStats.EvaluateModifiedStat(EntityStatType.MaxHp, levelBaseMaxHp) : levelBaseMaxHp;

		// 3. Update Hp values and revive state if restored above zero
		HpMax = Mathf.Max(1f, Mathf.Round(modifiedMaxHp));
		_hpCurrent = refillToMax ? HpMax : Mathf.Clamp(_hpCurrent, 0f, HpMax);
		if (_hpCurrent > 0f)
			_isDead = false;

		OnHpUpdated?.Invoke();
	}

	/// <summary>
	/// Restores HP to 100% max (used by 5-floor dungeon checkpoints and respawn).
	/// </summary>
	public void RestoreFull(bool silent = false)
	{
		if (silent)
		{
			SetHpSilent(HpMax);
			return;
		}

		HpCurrent = HpMax;
	}

	/// <summary>
	/// Sets current HP directly without emitting floating combat text (used for save/load and initialization).
	/// </summary>
	public void SetHpSilent(float hpAmount)
	{
		_hpCurrent = Mathf.Clamp(hpAmount, 0f, HpMax);
		_isDead = _hpCurrent <= 0f;
		OnHpUpdated?.Invoke();
	}

	/// <summary>
	/// Heals the entity immediately by the given amount, triggering floating text and UI updates.
	/// </summary>
	public void HpHealInstant(float hpHealAmount)
	{
		HpCurrent += hpHealAmount;
	}

	/// <summary>
	/// Adds temporary shield.
	/// </summary>
	public void AddShield(float amount)
	{
		if (amount <= 0f || _isDead)
			return;

		_shieldCurrent += amount;
		OnShieldUpdated?.Invoke();
		OnHpUpdated?.Invoke();
	}

	/// <summary>
	/// Removes temporary shield.
	/// </summary>
	public void RemoveShield(float amount)
	{
		if (amount <= 0f || _shieldCurrent <= 0f)
			return;

		_shieldCurrent = Mathf.Max(0f, _shieldCurrent - amount);
		OnShieldUpdated?.Invoke();
		OnHpUpdated?.Invoke();
	}

	public void ClearShield()
	{
		if (_shieldCurrent <= 0f)
			return;

		_shieldCurrent = 0f;
		OnShieldUpdated?.Invoke();
		OnHpUpdated?.Invoke();
	}

	#endregion

	#region HELPERS

	private void HandleStatsRecalculated()
	{
		// Keep current HP clamped cleanly if MaxHp gear/buffs were added or removed
		RecalculateMaxHp(_lastCalculatedLevel, refillToMax: false);
	}

	private void SetDead()
	{
		_isDead = true;
		_shieldCurrent = 0f;
		OnShieldUpdated?.Invoke();
		OnDeath?.Invoke();
		EventBus.RequestEntityDeathUpdate(entityRoot);

		if (AudioManager.Instance != null)
		{
			SoundCueSo cueToPlay = _deathSfx != null
				? _deathSfx
				: (_useDefaultDeathSfx ? AudioManager.Instance.DefaultDeathSfx : null);
			AudioManager.Instance.PlaySfx(cueToPlay);
		}

		if (destroyOnDeath)
			Destroy(entityRoot);
	}

	#endregion
}
