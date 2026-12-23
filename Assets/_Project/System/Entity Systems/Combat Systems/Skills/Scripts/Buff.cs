using UnityEngine;
/// <summary>
/// Runtime buff attached to a target GameObject, supporting periodic regeneration (Health, Mana),
/// separate Shield barriers (via Health.AddShield / RemoveShield), and deterministic source-tagged
/// EntityStats modifiers (Damage, MoveSpeed, Defense, CritChance, AttackPower, and all 7 Elemental Powers).
///
/// NOTE: Damage & MoveSpeed use additive decimal percents (e.g., 0.25 = +25%, -0.20 = -20%).
/// CritChance uses additive decimal chance (e.g., 0.15 = +15% crit).
/// Defense, AttackPower, and Elemental Powers use additive flat values.
/// </summary>
public class Buff : MonoBehaviour
{
	private const float TickRate = 1f;

	private float _amount;
	private float _amountPerTick;
	private float _durationTimer;
	private EntityStats _entityStats;
	private bool _hasAppliedInstant;
	private Health _health;
	private bool _isInstant;
	private Mana _mana;
	private GameObject _receiver;
	private float _tickTimer;

	public BuffType Type { get; private set; }

	#region UNITY_LIFECYCLE

	private void Update()
	{
		if (PauseManager.IsGamePaused) return;

		_durationTimer -= Time.deltaTime;

		// Process periodic ticks before expiry so the final tick is not skipped
		if (!_isInstant)
		{
			_tickTimer += Time.deltaTime;
			if (_tickTimer >= TickRate)
			{
				ApplyTick();
				_tickTimer -= TickRate;
			}
		}

		if (_durationTimer <= 0f)
			Destroy(gameObject);
	}

	private void OnDestroy() => RevertInstant();

	#endregion

	#region PUBLIC_API

	/// <summary>
	/// Initializes the buff on the receiver, resolves target stat components, and applies instant effects if applicable.
	/// </summary>
	public void Setup(GameObject receiver, BuffType type, float amount, float duration)
	{
		_receiver = receiver;
		Type = type;
		_amount = amount;
		_durationTimer = duration;

		if (_receiver == null)
		{
			Debug.LogWarning($"[Buff] Cannot set up buff '{Type}' on a null receiver.");
			Destroy(gameObject);
			return;
		}

		// 1. Resolve target stat references and determine instant vs. periodic behavior
		ResolveTargetComponents();
		ConfigureBuffBehavior();

		// 2. Initialize tick payout for periodic buffs or apply immediately for instant buffs
		if (_isInstant)
			ApplyInstant();
		else
			RecalculateAmountPerTick();
	}

	/// <summary>
	/// Refreshes the buff duration and upgrades potency if the incoming amount is stronger.
	/// For Shield buffs, recasting an equal or stronger shield replenishes the barrier cleanly.
	/// </summary>
	public void Refresh(float newAmount, float newDuration)
	{
		// 1. Refresh the remaining duration
		_durationTimer = newDuration;

		// 2. Reapply replenished shield or stronger instant modifier potency
		if (_isInstant)
		{
			bool shouldReapply = Type == BuffType.Shield
				? newAmount >= _amount
				: newAmount > _amount;

			if (shouldReapply)
			{
				RevertInstant();
				_amount = newAmount;
				ApplyInstant();
			}
		} else
		{
			if (newAmount > _amount)
				_amount = newAmount;

			RecalculateAmountPerTick();
		}
	}

	#endregion

	#region HELPERS

	private void ResolveTargetComponents()
	{
		if (_receiver.TryGetComponent(out IStatProvider statProvider))
		{
			_health = statProvider.EntityHealth;
			_mana = statProvider.EntityMana;
			_entityStats = statProvider.EntityStats;
		} else
		{
			_health = _receiver.GetComponent<Health>();
			_mana = _receiver.GetComponent<Mana>();
			_entityStats = _receiver.GetComponent<EntityStats>();
		}
	}

	private void ConfigureBuffBehavior()
	{
		switch (Type)
		{
		case BuffType.Health:
			_isInstant = false;
			if (_health == null)
				Debug.LogWarning($"[Buff] Tried to heal, but '{_receiver.name}' has no Health component.");
			break;

		case BuffType.Mana:
			_isInstant = false;
			if (_mana == null)
				Debug.LogWarning($"[Buff] Tried to restore MP, but '{_receiver.name}' has no Mana component.");
			break;

		case BuffType.Shield:
			_isInstant = true;
			if (_health == null)
				Debug.LogWarning($"[Buff] Tried to apply Shield, but '{_receiver.name}' has no Health component.");
			break;

		default:
			_isInstant = true;
			if (_entityStats == null)
				Debug.LogWarning($"[Buff] Buff '{Type}' could not find EntityStats on '{_receiver.name}'.");
			break;
		}
	}

	private void RecalculateAmountPerTick()
	{
		int totalTicks = Mathf.Max(1, Mathf.CeilToInt(Mathf.Max(_durationTimer, 0f)/TickRate));
		_amountPerTick = _amount/totalTicks;
	}

	private void ApplyTick()
	{
		switch (Type)
		{
		case BuffType.Health:
			if (_health != null) _health.HpHealInstant(_amountPerTick);
			break;
		case BuffType.Mana:
			if (_mana != null) _mana.MpHealInstant(_amountPerTick);
			break;
		}
	}

	private void ApplyInstant()
	{
		if (_hasAppliedInstant) return;

		// 1. Handle temporary absorb Shield on Health without mutating HpMax
		if (Type == BuffType.Shield)
		{
			if (_health == null || _amount <= 0f) return;
			_health.AddShield(_amount);
			_hasAppliedInstant = true;
			return;
		}

		// 2. Register source-tagged StatModifier on EntityStats for all combat & elemental buffs
		if (_entityStats == null || Mathf.Approximately(_amount, 0f))
			return;

		if (TryGetStatModifierMapping(Type, out EntityStatType statType, out StatModifierMode mode))
		{
			_entityStats.AddStatModifier(new StatModifier(statType, _amount, mode, this));
			_hasAppliedInstant = true;
		}
	}

	private void RevertInstant()
	{
		if (!_hasAppliedInstant) return;

		if (Type == BuffType.Shield)
		{
			if (_health != null)
				_health.RemoveShield(_amount);
		} else if (_entityStats != null)
		{
			_entityStats.RemoveStatModifierBySource(this);
		}

		_hasAppliedInstant = false;
	}

	private static bool TryGetStatModifierMapping(BuffType type, out EntityStatType statType, out StatModifierMode mode)
	{
		switch (type)
		{
		case BuffType.Damage:
			statType = EntityStatType.DamageDealt;
			mode = StatModifierMode.Percent;
			return true;

		case BuffType.MoveSpeed:
			statType = EntityStatType.MoveSpeed;
			mode = StatModifierMode.Percent;
			return true;

		case BuffType.Defense:
			statType = EntityStatType.Defense;
			mode = StatModifierMode.Flat;
			return true;

		case BuffType.CritChance:
			statType = EntityStatType.CritChance;
			mode = StatModifierMode.Flat;
			return true;

		case BuffType.AttackPower:
			statType = EntityStatType.AttackPower;
			mode = StatModifierMode.Flat;
			return true;

		case BuffType.PhysicalPower:
			statType = EntityStatType.PhysicalPower;
			mode = StatModifierMode.Flat;
			return true;

		case BuffType.FirePower:
			statType = EntityStatType.FirePower;
			mode = StatModifierMode.Flat;
			return true;

		case BuffType.WaterPower:
			statType = EntityStatType.WaterPower;
			mode = StatModifierMode.Flat;
			return true;

		case BuffType.EarthPower:
			statType = EntityStatType.EarthPower;
			mode = StatModifierMode.Flat;
			return true;

		case BuffType.AirPower:
			statType = EntityStatType.AirPower;
			mode = StatModifierMode.Flat;
			return true;

		case BuffType.LightPower:
			statType = EntityStatType.LightPower;
			mode = StatModifierMode.Flat;
			return true;

		case BuffType.DarkPower:
			statType = EntityStatType.DarkPower;
			mode = StatModifierMode.Flat;
			return true;

		default:
			statType = default;
			mode = default;
			return false;
		}
	}

	#endregion
}
