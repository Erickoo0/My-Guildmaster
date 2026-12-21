using System;
using UnityEngine;
/// <summary>
/// Base state for AI entity kiting behaviors selected via <c>[SubclassSelector]</c>.
/// Exposes serialized kiting distance thresholds and the trigger check used by chase states.
/// </summary>
[Serializable]
public abstract class EntityKiteStateBase : EntityActionStateBase
{
	[Header("Kite Settings")]
	[SerializeField] protected float _kiteDistance = 5f;
	[SerializeField] protected float _preferredDistance = 5f;
	[SerializeField, Min(0f)] protected float _kiteCooldown = 2.5f;
	[SerializeField] protected float _kittingThreshold = 3f;
	[SerializeField] protected float _recheckPathInterval = 0.4f;
	private float _kiteCooldownReadyTime = float.NegativeInfinity;

	protected float _recheckTimer;

	public bool IsKiteCooldown => PauseManager.GameplayTime < _kiteCooldownReadyTime;

	/// <summary>
	/// Returns true when the target is closer than <see cref="_kittingThreshold"/>, and kite is off cooldown.
	/// </summary>
	public bool CheckShouldKite(float currentDistance) => !IsKiteCooldown && currentDistance < _kittingThreshold;

	protected void TriggerKiteCooldown()
	{
		if (_kiteCooldown > 0f)
			_kiteCooldownReadyTime = PauseManager.GameplayTime + _kiteCooldown;
	}
}
