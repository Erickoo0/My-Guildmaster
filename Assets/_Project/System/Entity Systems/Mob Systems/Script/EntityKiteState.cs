using Pathfinding;
using System;
using UnityEngine;
/// <summary>
/// Lightweight AI kiting state for ranged mobs.
/// Retreats along unobstructed walkable A* points,
/// faces the target while backpedaling, and includes a cornered fallback so mobs never
/// get stuck vibrating against arena walls.
/// </summary>
[Serializable]
public class EntityKiteState : EntityKiteStateBase
{
	private static readonly float[] EscapeAnglesDeg =
	{
		0f, 45f, -45f, 90f, -90f, 135f, -135f
	};

	[Header("Kite Settings")]
	[SerializeField, Min(0.5f)] private float _maxKiteDuration = 1.8f;
	[SerializeField] private bool _faceTargetWhileKiting = false;
	[SerializeField] private LayerMask _obstacleLayerMask;

	private Vector3 _currentKiteDestination;
	private float _kiteElapsedTimer;
	private bool _wasKnockedBack;

	#region KITE_PATHING

	/// <summary>
	/// Scores fanned escape angles away from the player using cheap wall linecasts and walkable A* node lookups,
	/// then issues a single asynchronous SearchPath() to the best escape point.
	/// </summary>
	private void TrySetKiteDestination(Vector2 currentPosition, Vector2 targetPosition)
	{
		if (controller.AILerp == null)
			return;

		// 1. Compute unit vector pointing directly away from the player
		Vector2 awayDirection = (currentPosition - targetPosition).normalized;
		if (awayDirection == Vector2.zero) awayDirection = Vector2.right;

		Vector3 bestCandidate = currentPosition;
		float bestScore = float.NegativeInfinity;

		// 2. Evaluate fanned escape directions (0, +/-45, +/-90, +/-135) using cheap linecasts + walkable node snaps
		foreach (float angleDeg in EscapeAnglesDeg)
		{
			// Rotate the away direction around Z by angleDeg to sample diagonal/sideways retreat routes
			Vector2 candidateDir = (Quaternion.Euler(0f, 0f, angleDeg)*awayDirection).normalized;
			Vector2 rawPoint = currentPosition + candidateDir*_kiteDistance;

			// Reject directions blocked immediately by a wall
			if (_obstacleLayerMask.value != 0 && Physics2D.Linecast(currentPosition, rawPoint, _obstacleLayerMask).collider != null)
				continue;

			// Snap rawPoint to the closest walkable A* node
			Vector3 walkablePoint = rawPoint;
			if (AstarPath.active != null)
			{
				NNInfo nearest = AstarPath.active.GetNearest(rawPoint, NNConstraint.Default);
				if (nearest.node == null || !nearest.node.Walkable) continue;
				walkablePoint = (Vector3)nearest.position;
			}

			// Score primarily by distance from the player; straightBonus is a tiny tie-breaker preferring straight back over jittering sideways
			float newDistanceToTarget = Vector2.Distance(walkablePoint, targetPosition);
			float straightBonus = (180f - Mathf.Abs(angleDeg))*0.005f;
			float score = newDistanceToTarget + straightBonus;

			if (score > bestScore)
			{
				bestScore = score;
				bestCandidate = walkablePoint;
			}
		}

		// 3. Request a single asynchronous A* path to the highest-scoring escape point
		_currentKiteDestination = bestCandidate;
		controller.AILerp.destination = _currentKiteDestination;
		controller.AILerp.SearchPath();
	}

	#endregion

	#region UNITY_LIFECYCLE

	public override void Enter()
	{
		if (controller.AILerp == null)
		{
			stateMachine.ChangeState(controller.IdleState);
			return;
		}

		controller.AILerp.canMove = true;
		controller.AILerp.canSearch = true;
		_recheckTimer = 0f;
		_kiteElapsedTimer = 0f;
		_wasKnockedBack = false;
	}

	public override void Update()
	{
		// 1. Return to idle if the target was lost
		if (controller.CurrentTarget == null)
		{
			stateMachine.ChangeState(controller.IdleState);
			return;
		}

		// 2. Yield while knocked back, then immediately pick a fresh retreat point on recovery
		if (controller.EntityMover != null && controller.EntityMover.IsKnockedBack)
		{
			_wasKnockedBack = true;
			return;
		}

		if (_wasKnockedBack)
		{
			_wasKnockedBack = false;
			_recheckTimer = 0f;
			controller.AILerp.canSearch = true;
			controller.AILerp.canMove = true;
		}

		Vector2 currentPosition = controller.transform.position;
		Vector2 targetPosition = controller.CurrentTarget.position;
		Vector2 toTarget = targetPosition - currentPosition;
		float distanceToTarget = toTarget.magnitude;
		Vector2 directionToTarget = distanceToTarget > 0.001f ? toTarget/distanceToTarget : Vector2.right;


		// 3. Re-engage once spacing is restored OR if cornered past max kite duration
		_kiteElapsedTimer += Time.deltaTime;
		if (distanceToTarget >= _preferredDistance || _kiteElapsedTimer >= _maxKiteDuration)
		{
			EntitySkillStateBase selectedAttack = controller.SkillController?.GetRandomSkillState();
			if (selectedAttack != null)
			{
				controller.EntityAnimator?.FaceDirection(directionToTarget);
				stateMachine.ChangeState(selectedAttack);
			} else
			{
				stateMachine.ChangeState(controller.ChaseState);
			}

			return;
		}

		// 4. Periodically recalculate a walkable retreat destination
		_recheckTimer -= Time.deltaTime;
		if (_recheckTimer <= 0f)
		{
			TrySetKiteDestination(currentPosition, targetPosition);
			_recheckTimer = _recheckPathInterval;
		}

		// 5. Animate retreat movement (facing the target if enabled, otherwise running naturally away)
		Vector2 currentVelocity = controller.AILerp.velocity;
		if (currentVelocity.sqrMagnitude > 0.001f)
		{
			Vector2? facingOverride = _faceTargetWhileKiting ? directionToTarget : null;
			controller.EntityAnimator?.SetMoveAnimation(currentVelocity, facingOverride: facingOverride);
		} else if (_faceTargetWhileKiting)
		{
			controller.EntityAnimator?.FaceDirection(directionToTarget);
		} else
		{
			controller.EntityAnimator?.SetMoveAnimation(Vector2.zero);
		}
	}

	public override void Exit()
	{
		// 1. Start kite cooldown
		TriggerKiteCooldown();

		// 2. Stop pathfinding movement cleanly
		if (controller.AILerp != null)
		{
			controller.AILerp.canSearch = false;
			controller.AILerp.canMove = false;
			controller.AILerp.destination = controller.transform.position;
		}

		// 3. Zero out entity movement and walk animations
		controller.EntityMover?.SetMoveDirection(Vector2.zero);
		controller.EntityAnimator?.SetMoveAnimation(Vector2.zero);
	}

	#endregion
}
