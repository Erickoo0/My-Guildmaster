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

	private float _chaseRepathTimer;
	private int _strafeDirectionSign = 1; // Left or Right direction
	private float _strafeTimer;
	private bool _wasKnockedBack;

	#region UNITY_LIFECYCLE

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

		// 3. Attempt to select a ready skill whose RequirementsList are satisfied
		EntitySkillStateBase selectedAttack = controller.SkillController?.GetRandomSkillState();
		if (selectedAttack != null)
		{
			// 3a. Halt movement, face the target, and execute the selected skill
			controller.AILerp.canMove = false;
			controller.EntityAnimator?.FaceDirection(directionToTarget);
			stateMachine.ChangeState(selectedAttack);
			return;
		}

		// 4. Switch to kiting if the target closed inside the ranged kite threshold
		if (controller.KiteState != null && controller.KiteState.CheckShouldKite(distanceToTarget))
		{
			stateMachine.ChangeState(controller.KiteState);
			return;
		}

		// 5. Pursue directly if beyond preferredMaxRange; otherwise strafe/circle cleanly while on cooldown
		if (distanceToTarget > _preferredMaxRange)
			UpdatePursuit(targetPosition);
		else
			UpdateCombatStrafe(currentPosition, targetPosition, directionToTarget, distanceToTarget);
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
	/// Direct full-speed pursuit towards target
	/// </summary>
	private void UpdatePursuit(Vector2 targetPosition)
	{
		// 1. Restore full chase speed and enable A* movement
		controller.EntityMover?.ClearTemporarySpeedMultiplier();
		controller.AILerp.canMove = true;
		controller.AILerp.destination = targetPosition;

		// 2. Refresh A* path at a responsive cadence rather than waiting for slow autoRepath intervals
		_chaseRepathTimer -= Time.deltaTime;
		if (_chaseRepathTimer <= 0f)
		{
			controller.AILerp.SearchPath();
			_chaseRepathTimer = _chaseRepathInterval;
		}

		// 3. Drive walk animation from AILerp velocity
		controller.EntityAnimator?.SetMoveAnimation(controller.AILerp.velocity);
	}

	/// <summary>
	/// Strafes around the target while skills are on cooldown, playing run animation while facing the player.
	/// </summary>
	private void UpdateCombatStrafe(Vector2 currentPosition, Vector2 targetPosition, Vector2 directionToTarget, float distanceToTarget)
	{
		// 1. Apply subtle strafing speed multiplier
		controller.EntityMover?.SetTemporarySpeedMultiplier(_strafeSpeedMultiplier);
		controller.AILerp.canMove = true;

		// 2. Periodically choose a walkable waypoint around the target
		_strafeTimer -= Time.deltaTime;
		if (_strafeTimer <= 0f || (!controller.AILerp.pathPending && controller.AILerp.reachedEndOfPath))
		{
			PickNextStrafeDestination(currentPosition, directionToTarget, distanceToTarget);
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
	private void PickNextStrafeDestination(Vector2 currentPosition, Vector2 directionToTarget, float distanceToTarget)
	{
		// 1. Occasionally flip strafe direction so circling feels organic rather than mechanical
		if (Random.value < 0.3f)
			_strafeDirectionSign *= -1;

		// 2. Compute radial bias so mobs gently maintain spacing inside [preferredMinRange, preferredMaxRange]
		float radialBias = 0f;
		if (distanceToTarget < _preferredMinRange)
			radialBias = -0.6f; // Step slightly outward so melee mobs don't pile on top of the player
		else if (distanceToTarget > (_preferredMinRange + _preferredMaxRange)*0.5f)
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
		// Blend perpendicular circling with slight inward (+radialBias) or outward (-radialBias) spacing adjustment
		Vector2 strafeDir = (tangent + directionToTarget*radialBias).normalized;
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

	#endregion
}
