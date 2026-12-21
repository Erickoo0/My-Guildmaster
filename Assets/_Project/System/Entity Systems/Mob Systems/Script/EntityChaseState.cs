using Pathfinding;
using System;
using UnityEngine;
using Random = UnityEngine.Random;
/// <summary>
/// Responsive AI combat pursuit and spacing state.
/// Pursues when outside preferred combat range, immediately repaths after knockback,
/// triggers ready skills, kites if too close, and smoothly strafes/circles at preferred distance
/// while skills are on cooldown.
/// </summary>
[Serializable]
public class EntityChaseState : EntityChaseStateBase
{

	private static readonly float[] ApproachFlankAnglesDeg =
	{
		0f, -35f, 35f, -70f, 70f
	};
	[Header("Combat Spacing Settings")]
	[Tooltip("Min distance this mob prefers to hold while skills are on cooldown. (Melee: ~1.6, Ranged: ~4.5.")]
	[SerializeField, Min(0f)] private float _preferredMinRange = 1.6f;
	[Tooltip("Max distance this mob prefers to hold while skills are on cooldown. (Melee: ~2.6, Ranged: ~7.5.")]
	[SerializeField, Min(0f)] private float _preferredMaxRange = 2.6f;
	[SerializeField, Range(0.2f, 1.2f)] private float _strafeSpeedMultiplier = 0.7f;

	[Header("Responsiveness & Strafing")]
	[Tooltip("How often to refresh pursuit path toward a moving target.")]
	[SerializeField, Min(0.05f)] private float _chaseRepathInterval = 0.2f;
	[Tooltip("Randomized min/max seconds before picking a new strafe destination.")]
	[SerializeField, Min(0.2f)] private float _strafeIntervalMin = 0.45f;
	[SerializeField, Min(0.2f)] private float _strafeIntervalMax = 1.25f;
	[SerializeField, Min(0.5f)] private float _strafeStepDistance = 2.2f;
	[SerializeField] private LayerMask _obstacleLayerMask;

	[Header("Mob Separation")]
	[Tooltip("Radius within which nearby mobs push this mob's pathing waypoint apart to prevent stacking.")]
	[SerializeField, Min(0f)] private float _separationRadius = 1.25f;
	[Tooltip("Distance offset applied from neighbor repulsion during pursuit and strafing.")]
	[SerializeField, Min(0f)] private float _separationStrength = 1.2f;
	[Tooltip("Max flank spread around the target while closing in (auto-clamped inside attack range).")]
	[SerializeField, Min(0f)] private float _approachSpreadRadius = 1.1f;
	private readonly Collider2D[] _separationHits = new Collider2D[8];

	private float _approachAngleOffsetDeg;
	private float _chaseRepathTimer;
	private ContactFilter2D _separationFilter;
	private int _strafeDirectionSign = 1; // Left or Right direction
	private float _strafeTimer;
	private bool _wasKnockedBack;

	#region UNITY_LIFECYCLE

	public override void Setup(ControllerEntity controller, StateMachine stateMachine)
	{
		base.Setup(controller, stateMachine);

		// 1. Configure non-trigger separation filter against sibling mobs on the same physics layer
		_separationFilter = new ContactFilter2D
		{
			useTriggers = false,
			useLayerMask = true,
			layerMask = 1 << controller.gameObject.layer
		};

		// 2. Assign a deterministic flank angle so groups fan out naturally around the player
		int flankSlot = (controller.GetInstanceID() & 0x7FFFFFFF)%ApproachFlankAnglesDeg.Length;
		_approachAngleOffsetDeg = ApproachFlankAnglesDeg[flankSlot];
	}

	public override void Enter()
	{
		if (controller.AILerp == null)
			return;

		// 1. Reset states
		_wasKnockedBack = false;
		_chaseRepathTimer = 0f;
		_strafeTimer = 0f;
		_strafeDirectionSign = Random.value < 0.5f ? -1 : 1;

		// 2. Enable pathfinding searches
		controller.AILerp.canSearch = true;
		controller.AILerp.canMove = true;

		// 3. Request an initial path toward the current target
		if (controller.CurrentTarget != null)
		{
			controller.AILerp.destination = controller.CurrentTarget.position;
			controller.AILerp.SearchPath();
		}
	}

	public override void Update()
	{
		if (controller.AILerp == null)
			return;

		// 1. Return to idle if the target was lost
		if (controller.CurrentTarget == null)
		{
			stateMachine.ChangeState(controller.IdleState);
			return;
		}

		// 2. Yield movement while knocked back, then immediately force a fresh path the frame knockback ends
		if (controller.EntityMover != null && controller.EntityMover.IsKnockedBack)
		{
			_wasKnockedBack = true;
			return;
		}

		if (_wasKnockedBack)
		{
			_wasKnockedBack = false;
			_chaseRepathTimer = 0f;
			_strafeTimer = 0f;
			controller.AILerp.canSearch = true;
			controller.AILerp.canMove = true;
		}

		Vector2 currentPosition = controller.transform.position;
		Vector2 targetPosition = controller.CurrentTarget.position;
		Vector2 toTarget = targetPosition - currentPosition;
		float distanceToTarget = toTarget.magnitude;
		Vector2 directionToTarget = distanceToTarget > 0.001f ? toTarget/distanceToTarget : Vector2.right;

		// 3. Switch to kitting if the target closed inside the ranged kite threshold and kite is off cooldown
		if (controller.KiteState != null && controller.KiteState.CheckShouldKite(distanceToTarget))
		{
			stateMachine.ChangeState(controller.KiteState);
			return;
		}

		// 4. Attempt to select a ready skill whose RequirementsList are satisfied
		EntitySkillStateBase selectedAttack = controller.SkillController?.GetRandomSkillState();
		if (selectedAttack != null)
		{
			// 3a. Halt movement, face the target, and execute the selected skill
			controller.AILerp.canMove = false;
			controller.EntityAnimator?.FaceDirection(directionToTarget);
			stateMachine.ChangeState(selectedAttack);
			return;
		}

		// 5. Close directly into a ready skill's range when one is off cooldown, otherwise hold preferred spacing
		float desiredMinRange = _preferredMinRange;
		float desiredMaxRange = _preferredMaxRange;
		bool requiresLineOfSightPursuit = false;

		if (controller.SkillController != null
			&& controller.SkillController.TryGetClosestReadySkillRange(
				distanceToTarget,
				out float skillMinRange,
				out float skillMaxRange,
				out bool blockedByLineOfSight))
		{
			desiredMinRange = Mathf.Min(skillMinRange, skillMaxRange);
			desiredMaxRange = Mathf.Max(skillMinRange, skillMaxRange);
			requiresLineOfSightPursuit = blockedByLineOfSight;
		}

		// 6. Pursue directly when blocked by line of sight or beyond desiredMaxRange; otherwise strafe cleanly
		if (requiresLineOfSightPursuit || distanceToTarget > desiredMaxRange)
			UpdatePursuit(currentPosition, targetPosition, directionToTarget, distanceToTarget, desiredMaxRange, requiresLineOfSightPursuit);
		else
			UpdateCombatStrafe(currentPosition, targetPosition, directionToTarget, distanceToTarget, desiredMinRange, desiredMaxRange);
	}

	public override void Exit()
	{
		// 1. Shut down pathfinding movement and search
		if (controller.AILerp != null)
		{
			controller.AILerp.canSearch = false;
			controller.AILerp.canMove = false;
			controller.AILerp.destination = controller.transform.position;
		}

		// 2. Zero out entity movement and walk animations
		controller.EntityMover?.ClearTemporarySpeedMultiplier();
		controller.EntityMover?.SetMoveDirection(Vector2.zero);
		controller.EntityAnimator?.SetMoveAnimation(Vector2.zero);
	}

	#endregion

	#region MOVEMENT_MODES

	/// <summary>
	/// Full-speed pursuit towards target with soft neighbor separation and flank fanning so mobs avoid stacking.
	/// </summary>
	private void UpdatePursuit(
		Vector2 currentPosition,
		Vector2 targetPosition,
		Vector2 directionToTarget,
		float distanceToTarget,
		float desiredMaxRange,
		bool requiresLineOfSightPursuit
	)
	{
		// 1. Restore full chase speed and enable A* movement
		controller.EntityMover?.ClearTemporarySpeedMultiplier();
		controller.AILerp.canMove = true;

		// 2. Refresh A* path at a responsive cadence with separated/flanked destination
		_chaseRepathTimer -= Time.deltaTime;
		if (_chaseRepathTimer <= 0f)
		{
			Vector2 pursuitDestination = requiresLineOfSightPursuit
				? targetPosition
				: ComputeSeparatedPursuitDestination(currentPosition, targetPosition, directionToTarget, distanceToTarget, desiredMaxRange);

			controller.AILerp.destination = pursuitDestination;
			controller.AILerp.SearchPath();
			_chaseRepathTimer = _chaseRepathInterval;
		}

		// 3. Drive walk animation from AILerp velocity
		controller.EntityAnimator?.SetMoveAnimation(controller.AILerp.velocity);
	}

	/// <summary>
	/// Strafes around the target while skills are on cooldown, playing run animation while facing the player.
	/// </summary>
	private void UpdateCombatStrafe(Vector2 currentPosition, Vector2 targetPosition, Vector2 directionToTarget, float distanceToTarget, float desiredMinRange, float desiredMaxRange)
	{
		// 1. Apply subtle strafing speed multiplier
		controller.EntityMover?.SetTemporarySpeedMultiplier(_strafeSpeedMultiplier);
		controller.AILerp.canMove = true;

		// 2. Periodically choose a walkable waypoint around the target
		_strafeTimer -= Time.deltaTime;
		if (_strafeTimer <= 0f || (!controller.AILerp.pathPending && controller.AILerp.reachedEndOfPath))
		{
			PickNextStrafeDestination(currentPosition, directionToTarget, distanceToTarget, desiredMinRange, desiredMaxRange);
			_strafeTimer = Random.Range(_strafeIntervalMin, _strafeIntervalMax);
		}

		// 3. Animate movement while facing the player
		controller.EntityAnimator?.SetMoveAnimation(controller.AILerp.velocity, facingOverride: directionToTarget);
	}

	/// <summary>
	/// Chooses the next lateral strafe waypoint around the target.
	/// Computes a small radialBias to gently nudge the mob outward if inside _preferredMinRange or inward
	/// if near _preferredMaxRange, and flips strafe direction automatically if the chosen side hits a wall.
	/// </summary>
	private void PickNextStrafeDestination(Vector2 currentPosition, Vector2 directionToTarget, float distanceToTarget, float desiredMinRange, float desiredMaxRange)
	{
		// 1. Occasionally flip strafe direction so circling feels organic rather than mechanical
		if (Random.value < 0.3f)
			_strafeDirectionSign *= -1;

		// 2. Compute radial bias so mobs gently maintain spacing inside [preferredMinRange, preferredMaxRange]
		float radialBias = 0f;
		if (distanceToTarget < desiredMinRange)
			radialBias = -0.6f; // Step slightly outward so melee mobs don't pile on top of the player
		else if (distanceToTarget > (desiredMinRange + desiredMaxRange)*0.5f)
			radialBias = 0.25f;

		// 3. Try preferred strafe side first, then opposite side if blocked by a wall
		if (TrySetWalkableStrafePoint(currentPosition, directionToTarget, _strafeDirectionSign, radialBias))
			return;

		_strafeDirectionSign *= -1;
		if (TrySetWalkableStrafePoint(currentPosition, directionToTarget, _strafeDirectionSign, radialBias))
			return;

		// 4. Hold position briefly if boxed in on both sides
		controller.AILerp.destination = currentPosition;
	}

	/// <summary>
	/// Computes a candidate point perpendicular to the target (rotated 90 degrees left or right)
	/// blended with radialBias, rejects it if blocked by a wall or unwalkable A* node, and requests an async path.
	/// </summary>
	private bool TrySetWalkableStrafePoint(Vector2 currentPosition, Vector2 directionToTarget, int sideSign, float radialBias)
	{
		// Swapping (x, y) to (-y, x) rotates a 2D vector 90 degrees perpendicular to the target; sideSign (+/-1) chooses left vs right
		Vector2 tangent = new Vector2(-directionToTarget.y, directionToTarget.x)*sideSign;
		Vector2 separationNudge = ComputeNeighborSeparationVector(currentPosition)*0.75f;
		// Blend perpendicular circling with radial spacing and neighbor separation
		Vector2 strafeDir = (tangent + directionToTarget*radialBias + separationNudge).normalized;
		Vector2 candidate = currentPosition + strafeDir*_strafeStepDistance;

		// 1. Reject destinations behind solid walls
		if (_obstacleLayerMask.value != 0 && Physics2D.Linecast(currentPosition, candidate, _obstacleLayerMask).collider != null)
			return false;

		// 2. Snap to nearest walkable A* node (NNConstraint.Default filters to walkable nodes in A* v4) without blocking the main thread
		if (AstarPath.active != null)
		{
			NNInfo nearest = AstarPath.active.GetNearest(candidate, NNConstraint.Default);
			if (nearest.node == null || !nearest.node.Walkable)
				return false;

			candidate = (Vector3)nearest.position;
		}

		controller.AILerp.destination = candidate;
		controller.AILerp.SearchPath();
		return true;
	}

	private Vector2 ComputeSeparatedPursuitDestination(
		Vector2 currentPosition,
		Vector2 targetPosition,
		Vector2 directionToTarget,
		float distanceToTarget,
		float desiredMaxRange
	)
	{
		// 1. Compute neighbor repulsion so nearby mobs split lanes while approaching
		Vector2 separationOffset = ComputeNeighborSeparationVector(currentPosition)*_separationStrength;

		// 2. Add a subtle flank offset around the target when closing in, clamped inside attack range
		Vector2 flankOffset = Vector2.zero;
		if (distanceToTarget <= 4.5f && _approachSpreadRadius > 0f && Mathf.Abs(_approachAngleOffsetDeg) > 0.1f)
		{
			float clampedSpread = desiredMaxRange > 0f
				? Mathf.Min(_approachSpreadRadius, desiredMaxRange*0.65f)
				: _approachSpreadRadius;

			// Rotate the vector pointing from target back toward this mob so mobs fan out on their approach side
			Vector2 approachSide = (Quaternion.Euler(0f, 0f, _approachAngleOffsetDeg)*(-directionToTarget)).normalized;
			flankOffset = approachSide*clampedSpread;
		}

		Vector2 candidate = targetPosition + flankOffset + separationOffset;
		if ((candidate - targetPosition).sqrMagnitude < 0.001f)
			return targetPosition;

		// 3. Snap offset destination to a walkable A* node and reject if behind a wall from the target
		if (AstarPath.active != null)
		{
			NNInfo nearest = AstarPath.active.GetNearest(candidate, NNConstraint.Default);
			if (nearest.node == null || !nearest.node.Walkable)
				return targetPosition;

			candidate = (Vector3)nearest.position;
		}

		if (_obstacleLayerMask.value != 0
			&& Physics2D.Linecast(targetPosition, candidate, _obstacleLayerMask).collider != null)
			return targetPosition;

		return candidate;
	}

	private Vector2 ComputeNeighborSeparationVector(Vector2 currentPosition)
	{
		if (_separationRadius <= 0f || _separationStrength <= 0f)
			return Vector2.zero;

		// 1. Query nearby non-trigger sibling mobs within _separationRadius
		int hitCount = Physics2D.OverlapCircle(currentPosition, _separationRadius, _separationFilter, _separationHits);
		if (hitCount == 0)
			return Vector2.zero;

		Vector2 totalRepulsion = Vector2.zero;
		Transform selfRoot = controller.transform.root;

		// 2. Accumulate inverse-distance repulsion away from each nearby neighbor
		for (int i = 0; i < hitCount; i++)
		{
			Collider2D neighbor = _separationHits[i];
			if (neighbor == null || neighbor.transform.root == selfRoot)
				continue;

			Vector2 away = currentPosition - (Vector2)neighbor.transform.position;
			float dist = away.magnitude;

			if (dist < 0.001f)
			{
				// Break exact-overlap ties deterministically so stacked mobs still separate cleanly
				float tieAngle = ((controller.GetInstanceID() & 0x7FFFFFFF)%8)*45f*Mathf.Deg2Rad;
				totalRepulsion += new Vector2(Mathf.Cos(tieAngle), Mathf.Sin(tieAngle));
			} else if (dist < _separationRadius)
			{
				float weight = 1f - (dist/_separationRadius);
				totalRepulsion += (away/dist)*weight;
			}
		}

		return totalRepulsion.sqrMagnitude > 1f ? totalRepulsion.normalized : totalRepulsion;
	}

	#endregion
}
