using UnityEngine;
/// <summary>
/// Contact-based hitbox that calculates impact point and knockback from the hitbox collider center.
/// </summary>
public class HitBoxContact : HitBox
{
	protected override void CalculateImpactPhysics(Collider2D other, out Vector2 knockbackDirection, out Vector2 impactPoint)
	{
		// 1. Resolve the core Position of the attack
		Vector2 entityCenter = EntityCollider != null ? EntityCollider.bounds.center : transform.position;

		// 2. Find the point on the target's collider edge closest to the attack
		impactPoint = other.ClosestPoint(entityCenter);

		// 3. Calculate knockback direction from impact point toward the target center
		Vector2 victimCenter = other.bounds.center;
		Vector2 rawDirection = victimCenter - impactPoint;

		knockbackDirection = rawDirection == Vector2.zero ? Vector2.up : rawDirection.normalized;
	}
}
