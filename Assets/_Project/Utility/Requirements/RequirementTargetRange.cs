using System;
using UnityEngine;
/// <summary>
/// Combat requirement that checks whether the context mob's current target is within the configured
/// distance range and (optionally) has an unobstructed line of sight.
/// </summary>
[Serializable]
public class RequirementTargetRange : Requirement
{
	private static int _defaultCollisionsLayerMask = -1;

	public float minimumRange = 0f;
	public float maximumRange = 8f;

	[Tooltip("Enable for ranged and charge skills so mobs path around walls instead of firing into them. Leave off for melee.")]
	public bool requireLineOfSight = false;
	[Tooltip("Optional obstacle layers that block line of sight. Leave as Nothing to auto-use the Collisions layer.")]
	public LayerMask obstacleLayerMask;

	public override bool IsMet(GameObject context = null)
	{
		if (context == null)
			return false;

		// 1. Verify the context represents an entity controller
		if (!context.TryGetComponent(out ControllerEntity mob))
			return false;

		// 2. Ensure the entity currently has an active target
		if (mob.CurrentTarget == null)
			return false;

		// 3. Check whether the target lies within the configured range bounds
		float distanceToTarget = Vector2.Distance(mob.transform.position, mob.CurrentTarget.transform.position);
		if (distanceToTarget < minimumRange || distanceToTarget > maximumRange)
			return false;

		// 4. Verify unobstructed line of sight when enabled for this skill
		if (requireLineOfSight && !HasLineOfSight(mob))
			return false;

		return true;
	}

	/// <summary>
	/// Returns true if no solid obstacle collider lies between the mob and its current target.
	/// </summary>
	public bool HasLineOfSight(ControllerEntity mob)
	{
		if (mob == null || mob.CurrentTarget == null)
			return false;

		// 1. Resolve configured obstacle mask or fall back to the project's Collisions layer
		int resolvedMask = obstacleLayerMask.value != 0 ? obstacleLayerMask.value : GetDefaultCollisionsLayerMask();
		if (resolvedMask == 0)
			return true;

		// 2. Perform a single linecast between the mob and its target
		RaycastHit2D hit = Physics2D.Linecast(mob.transform.position, mob.CurrentTarget.position, resolvedMask);
		return hit.collider == null;
	}

	private static int GetDefaultCollisionsLayerMask()
	{
		if (_defaultCollisionsLayerMask == -1)
		{
			int collisionsLayer = LayerMask.NameToLayer("Collisions");
			_defaultCollisionsLayerMask = collisionsLayer != -1 ? (1 << collisionsLayer) : 0;
		}

		return _defaultCollisionsLayerMask;
	}
}
