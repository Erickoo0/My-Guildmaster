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
	[SerializeField] protected float kittingThreshold = 3f;
	[SerializeField] protected float preferredDistance = 5f;
	[SerializeField] protected float recheckPathInterval = 0.4f;
	[SerializeField] protected float kiteDistance = 5f;

	protected float _recheckTimer;

	/// <summary>
	/// Returns true when the target is closer than <see cref="kittingThreshold"/> and the entity should retreat.
	/// </summary>
	public bool CheckShouldKite(float currentDistance) => currentDistance < kittingThreshold;
}
