using UnityEngine;
/// <summary>
/// Runtime status ailment attached to a target GameObject (e.g., Burn, Chill, Slow, Shock, Freeze).
/// Handles duration tracking, periodic damage ticks, and stat multiplier application/reversion.
/// </summary>
public class Ailment : MonoBehaviour
{
	private readonly float _tickRate = 1f;

	private float _duration;
	private EntityStats _entityStats;
	private bool _hasAppliedInstantEffects;
	private IStatProvider _statProvider;
	private float _tickTimer;

	public AilmentType Type { get; private set; }
	public float Potency { get; private set; }

	#region LIFECYCLE

	private void Update()
	{
		if (PauseManager.IsGamePaused) return;

		_duration -= Time.deltaTime;

		// Process burn ticks before expiry so the final tick is not skipped
		if (Type == AilmentType.Burn)
			ProcessBurnTick();

		if (_duration <= 0f)
			Destroy(gameObject);
	}

	private void OnDestroy() => RevertInstantEffects();

	#endregion

	#region SETUP_AND_REFRESH

	/// <summary>
	/// Initializes the ailment on the target and applies any immediate stat modifiers.
	/// </summary>
	public void Setup(AilmentType type, float potency, float duration, GameObject target, EffectPayload effectPayload)
	{
		Type = type;
		Potency = potency;
		_duration = duration;
		_tickTimer = _tickRate;

		if (target != null)
		{
			_statProvider = target.GetComponent<IStatProvider>();
			_entityStats = _statProvider?.EntityStats;
		}

		ApplyInstantEffects();
	}

	/// <summary>
	/// Refreshes the ailment duration and replaces potency only if the incoming potency is stronger.
	/// </summary>
	public void RefreshAilment(float potency, float duration)
	{
		_duration = duration;

		if (IsStrongerPotency(potency))
		{
			RevertInstantEffects();
			Potency = potency;
			ApplyInstantEffects();
		}
	}

	/// <summary>
	/// Stacks flat Burn potency additively; multiplicative ailments refresh and keep the stronger potency instead.
	/// </summary>
	public void StackPotency(float addedPotency, float duration)
	{
		// Only flat damage-over-time ailments stack additively; multiplier ailments keep the stronger potency
		if (Type != AilmentType.Burn)
		{
			RefreshAilment(addedPotency, duration);
			return;
		}

		_duration += duration*0.25f;
		Potency += addedPotency;
	}

	private bool IsStrongerPotency(float newPotency)
	{
		// Chill and Slow store speed multipliers (< 1), so a lower positive multiplier is a stronger slow
		if (Type == AilmentType.Chill || Type == AilmentType.Slow)
			return newPotency > 0f && (Potency <= 0f || newPotency < Potency);

		return newPotency > Potency;
	}

	#endregion

	#region EFFECT_EXECUTION

	private void ApplyInstantEffects()
	{
		if (_entityStats == null || _hasAppliedInstantEffects) return;

		switch (Type)
		{
		case AilmentType.Freeze:
			// Implement later
			break;
		case AilmentType.Chill:
		case AilmentType.Slow:
			if (Potency <= 0f) return;
			_entityStats.MoveSpeedMultiplier *= Potency;
			_hasAppliedInstantEffects = true;
			break;
		case AilmentType.Shock:
			if (Potency <= 0f) return;
			_entityStats.DamageTakenMultiplier *= Potency;
			_hasAppliedInstantEffects = true;
			break;
		}
	}

	private void RevertInstantEffects()
	{
		if (_entityStats == null || !_hasAppliedInstantEffects) return;

		switch (Type)
		{
		case AilmentType.Freeze:
			// Implement later
			break;
		case AilmentType.Chill:
		case AilmentType.Slow:
			if (Potency > 0f)
				_entityStats.MoveSpeedMultiplier /= Potency;
			break;
		case AilmentType.Shock:
			if (Potency > 0f)
				_entityStats.DamageTakenMultiplier /= Potency;
			break;
		}

		_hasAppliedInstantEffects = false;
	}

	private void ProcessBurnTick()
	{
		_tickTimer -= Time.deltaTime;
		if (_tickTimer > 0f) return;

		_tickTimer += _tickRate;

		if (_statProvider?.EntityHealth != null)
			_statProvider.EntityHealth.HpCurrent -= Potency;
	}

	#endregion
}
