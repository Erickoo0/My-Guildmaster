using System;
using UnityEngine;
/// <summary>
/// Combat requirement that checks whether the context mob's current target is within the configured distance range.
/// </summary>
[Serializable]
public class RequirementTargetRange : Requirement
{
	public float minimumRange = 0f;
	public float maximumRange = 8f;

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
		return distanceToTarget >= minimumRange && distanceToTarget <= maximumRange;
	}
}
