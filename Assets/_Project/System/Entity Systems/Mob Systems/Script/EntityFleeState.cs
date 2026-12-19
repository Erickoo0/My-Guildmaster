using Pathfinding;
using System;
using UnityEngine;
/// <summary>
/// Entity flee state for <see cref="MobType.Passive"/> mobs.
/// Runs away from the attacker using lightweight fanned escape checks until the threat leaves
/// </summary>
[Serializable]
public class EntityFleeState : EntityActionStateBase
{
	// Mob picks a random angle to escape (allows mobs backed against a wall to still run sideways)
	private static readonly float[] EscapeAnglesDeg =
	{
		0f, 45f, -45f, 90f, -90f, 135f, -135f
	};

	[Header("Flee Settings")]
	[SerializeField, Min(1f)] private float _fleeStepDistance = 5f;
	[SerializeField, Min(0.1f)] private float _recheckInterval = 0.4f;
	[SerializeField, Range(1f, 2f)] private float _fleeSpeedMultiplier = 1.25f;
	[SerializeField] private LayerMask _obstacleLayerMask;

	private float _recheckTimer;
	private bool _wasKnockedBack;

	#region HELPERS

	/// <summary>
	/// Evaluates a fan of candidate points around the "straight away from threat" direction.
	/// </summary>
	private void PickFleeDestination(Vector2 currentPosition, Vector2 threatPosition)
	{
		// 1. Compute point directly away from threat
		Vector2 awayDirection = (currentPosition - threatPosition).normalized;
		if (awayDirection == Vector2.zero)
			awayDirection = Vector2.right;

		Vector3 bestCandidate = currentPosition;
		float bestDistance = Vector2.Distance(currentPosition, threatPosition);

		// 2. Test each escape angle to find the farthest clear spot
		foreach (float angleDeg in EscapeAnglesDeg)
		{
			// Rotate the 2D away vector around the Z-axis by angleDeg to sample diagonal/sideways escape routes
			Vector2 candidateDirection = (Quaternion.Euler(0f, 0f, angleDeg)*awayDirection).normalized;
			Vector2 rawPoint = currentPosition + (candidateDirection*_fleeStepDistance);

			// If there is an obstacle in the selected position, reject it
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

			// Keep whichever unobstructed walkable candidate puts the most distance between the mob and the threat
			float candidateDistance = Vector2.Distance(walkablePoint, threatPosition);
			if (candidateDistance > bestDistance)
			{
				bestDistance = candidateDistance;
				bestCandidate = walkablePoint;
			}
		}

		// 3. Set the destination and begin searching for path towards it
		controller.AILerp.destination = bestCandidate;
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

		controller.EntityMover?.SetTemporarySpeedMultiplier(_fleeSpeedMultiplier);
		controller.AILerp.canSearch = true;
		controller.AILerp.canMove = true;
		_recheckTimer = 0f;
		_wasKnockedBack = false;
	}

	public override void Update()
	{
		// 1. Calm down and return to idle once the threat is cleared / out of range
		if (controller.CurrentTarget == null)
		{
			stateMachine.ChangeState(controller.IdleState);
			return;
		}

		// 2. Yield while knocked back and immediately re-pick an escape route on recovery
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

		// 3. Periodically pick an unobstructed walkable point moving away from the threat
		_recheckTimer -= Time.deltaTime;
		if (_recheckTimer <= 0f)
		{
			PickFleeDestination(controller.transform.position, controller.CurrentTarget.position);
			_recheckTimer = _recheckInterval;
		}

		// 4. Animate running away 
		controller.EntityAnimator?.SetMoveAnimation(controller.AILerp.velocity);
	}

	public override void Exit()
	{
		if (controller.AILerp != null)
		{
			controller.AILerp.canSearch = false;
			controller.AILerp.canMove = false;
			controller.AILerp.destination = controller.transform.position;
		}

		controller.EntityMover?.ClearTemporarySpeedMultiplier();
		controller.EntityMover?.SetMoveDirection(Vector2.zero);
		controller.EntityAnimator?.SetMoveAnimation(Vector2.zero);
	}

	#endregion
}
