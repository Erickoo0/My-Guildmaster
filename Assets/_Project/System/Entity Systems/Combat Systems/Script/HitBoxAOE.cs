using System.Collections.Generic;
using UnityEngine;
/// <summary>
/// Area-of-effect hitbox supporting both instantaneous frame-0 bursts and optional lingering zones.
/// Pushes targets radially outward from the effect origin.
/// </summary>
public class HitBoxAOE : HitBox
{
	private readonly List<Collider2D> _overlapResults = new List<Collider2D>();
	private float _disableTimer;
	private bool _hasDisableTimer;

	#region LIFECYCLE

	private void Update()
	{
		if (PauseManager.IsGamePaused || !_hasDisableTimer) return;

		_disableTimer -= Time.deltaTime;
		if (_disableTimer <= 0f)
		{
			_hasDisableTimer = false;
			EnableHitBox = false;
		}
	}

	#endregion

	#region PROTECTED_OVERRIDES

	protected override void CalculateImpactPhysics(Collider2D other, out Vector2 knockbackDirection, out Vector2 impactPoint)
	{
		// Push outward from the AOE center, falling back to up if positions coincide
		Vector2 rawDirection = (Vector2)(other.transform.position - transform.position);
		knockbackDirection = rawDirection == Vector2.zero ? Vector2.up : rawDirection.normalized;

		// Impact point is where the AOE touches the target's collider
		impactPoint = other.ClosestPoint(transform.position);
	}

	#endregion

	#region HELPERS

	private void QueryOverlappingTargets(ContactFilter2D contactFilter, List<Collider2D> results)
	{
		Vector3 lossyScale = transform.lossyScale;

		if (EntityCollider is CircleCollider2D circle)
		{
			Vector2 center = transform.TransformPoint(circle.offset);
			float radius = circle.radius*Mathf.Max(Mathf.Abs(lossyScale.x), Mathf.Abs(lossyScale.y));
			Physics2D.OverlapCircle(center, radius, contactFilter, results);
			return;
		}

		if (EntityCollider is BoxCollider2D box)
		{
			Vector2 center = transform.TransformPoint(box.offset);
			Vector2 size = new Vector2(box.size.x*Mathf.Abs(lossyScale.x), box.size.y*Mathf.Abs(lossyScale.y));
			Physics2D.OverlapBox(center, size, transform.eulerAngles.z, contactFilter, results);
			return;
		}

		// Fallback for PolygonCollider2D / CapsuleCollider2D shapes
		bool isPreviouslyEnabled = EntityCollider.enabled;
		EntityCollider.enabled = true;
		Physics2D.SyncTransforms();
		EntityCollider.Overlap(contactFilter, results);
		EntityCollider.enabled = isPreviouslyEnabled;
	}

	#endregion

	#region PUBLIC_API

	/// <summary>
	/// Queries all overlapping targets in the AOE collider immediately on the current frame.
	/// When disableAfterHit is true, the collider stays disabled so the explosion never lingers while VFX play out.
	/// </summary>
	public void TriggerInstantHit(bool disableAfterHit = true)
	{
		if (EntityCollider == null)
			EntityCollider = GetComponent<Collider2D>();

		if (EntityCollider == null) return;

		// 1. Configure layer and trigger filters matching HitBox trigger detection
		ContactFilter2D contactFilter = new ContactFilter2D
		{
			useLayerMask = true,
			layerMask = VictimLayer,
			useTriggers = false
		};

		// 2. Query overlapping targets directly in world space so newly spawned/scaled explosions need no physics delay
		_overlapResults.Clear();
		QueryOverlappingTargets(contactFilter, _overlapResults);

		// 3. Process every valid target inside the AOE immediately
		foreach (Collider2D targetCollider in _overlapResults)
			ProcessTarget(targetCollider);

		// 4. Disable the collider immediately for one-shot explosions
		if (disableAfterHit)
			EnableHitBox = false;
	}

	/// <summary>
	/// Schedules this AOE hitbox to disable after the given duration without cutting off child VFX.
	/// </summary>
	public void DisableAfter(float duration)
	{
		if (duration <= 0f)
		{
			_hasDisableTimer = false;
			EnableHitBox = false;
			return;
		}

		_disableTimer = duration;
		_hasDisableTimer = true;
	}

	#endregion
}
