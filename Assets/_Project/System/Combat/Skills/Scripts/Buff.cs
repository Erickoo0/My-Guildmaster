using UnityEngine;
/// <summary>
/// Runtime buff attached to a target GameObject, supporting periodic regeneration (Health, Mana)
/// and temporary stat modifiers (Shield, Damage, MoveSpeed).
/// </summary>
public class Buff : MonoBehaviour
{
	private readonly float _tickRate = 1f;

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

	#region LIFECYCLE

	private void Update()
	{
		if (PauseManager.IsGamePaused) return;

		_durationTimer -= Time.deltaTime;

		// Process periodic ticks before expiry so the final tick is not skipped
		if (!_isInstant)
		{
			_tickTimer += Time.deltaTime;
			if (_tickTimer >= _tickRate)
			{
				ApplyTick();
				_tickTimer -= _tickRate;
			}
		}

		if (_durationTimer <= 0f)
			Destroy(gameObject);
	}

	private void OnDestroy() => RevertInstant();

	#endregion

	#region SETUP_AND_REFRESH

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
	/// </summary>
	public void Refresh(float newAmount, float newDuration)
	{
		// 1. Refresh the remaining duration
		_durationTimer = newDuration;

		// 2. Apply stronger potency if applicable
		if (_isInstant)
		{
			if (newAmount > _amount)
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

		case BuffType.Damage:
		case BuffType.MoveSpeed:
			_isInstant = true;
			if (_entityStats == null)
				Debug.LogWarning($"[Buff] Buff '{Type}' could not find EntityStats on '{_receiver.name}'.");
			break;
		}
	}

	private void RecalculateAmountPerTick()
	{
		int totalTicks = Mathf.Max(1, Mathf.CeilToInt(Mathf.Max(_durationTimer, 0f)/_tickRate));
		_amountPerTick = _amount/totalTicks;
	}

	#endregion

	#region EFFECT_EXECUTION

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

		switch (Type)
		{
		case BuffType.Shield:
			if (_health == null) return;
			_health.HpMax += _amount;
			_hasAppliedInstant = true;
			break;

		case BuffType.Damage:
			if (_entityStats == null || _amount <= 0f) return;
			_entityStats.DamageMultiplier *= _amount;
			_hasAppliedInstant = true;
			break;

		case BuffType.MoveSpeed:
			if (_entityStats == null || _amount <= 0f) return;
			_entityStats.MoveSpeedMultiplier *= _amount;
			_hasAppliedInstant = true;
			break;
		}
	}

	private void RevertInstant()
	{
		if (!_hasAppliedInstant) return;

		switch (Type)
		{
		case BuffType.Shield:
			if (_health != null)
			{
				_health.HpMax -= _amount;
				_health.HpCurrent = Mathf.Min(_health.HpCurrent, _health.HpMax);
			}
			break;

		case BuffType.Damage:
			if (_entityStats != null && _amount > 0f)
				_entityStats.DamageMultiplier /= _amount;
			break;

		case BuffType.MoveSpeed:
			if (_entityStats != null && _amount > 0f)
				_entityStats.MoveSpeedMultiplier /= _amount;
			break;
		}

		_hasAppliedInstant = false;
	}

	#endregion
}
