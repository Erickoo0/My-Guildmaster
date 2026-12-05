using Pathfinding;
using System;
using UnityEngine;
/// <summary>
/// AI entity kiting state for ranged mobs.
/// Retreats along valid walkable A* paths while facing the target until reaching
/// <see cref="EntityKiteStateBase.preferredDistance"/>, then transitions to an attack or chase state.
/// </summary>
[Serializable]
public class EntityKiteState : EntityKiteStateBase
{
	private Vector3 _currentKiteDestination;

	#region KITE_PATHING

	private void TrySetKiteDestination()
	{
		if (AstarPath.active == null || controller.CurrentTarget == null || controller.AILerp == null)
			return;

		Vector2 currentPosition = controller.transform.position;
		Vector2 targetPosition = controller.CurrentTarget.position;
		Vector2 awayDirection = (currentPosition - targetPosition).normalized;

		// 1. Test straight back and fanned escape angles to avoid backing into dead-end walls
		Vector2[] directions =
		{
			awayDirection, Quaternion.Euler(0f, 0f, 45f)*awayDirection, Quaternion.Euler(0f, 0f, -45f)*awayDirection, Quaternion.Euler(0f, 0f, 90f)*awayDirection, Quaternion.Euler(0f, 0f, -90f)*awayDirection
		};

		// 2. Pick the first walkable candidate with a valid reachable A* path
		foreach (Vector2 direction in directions)
		{
			Vector3 testPosition = currentPosition + (direction*kiteDistance);
			NNInfo nearest = AstarPath.active.GetNearest(testPosition, NNConstraint.Default);

			if (nearest.node == null || !nearest.node.Walkable) continue;

			Vector3 validPosition = (Vector3)nearest.position;
			ABPath path = ABPath.Construct(controller.transform.position, validPosition);
			AstarPath.StartPath(path);
			path.BlockUntilCalculated();

			if (!path.error)
			{
				_currentKiteDestination = validPosition;
				controller.AILerp.destination = _currentKiteDestination;
				controller.AILerp.SearchPath();
				return;
			}
		}

		// 3. Hold current position if completely cornered
		controller.AILerp.destination = controller.transform.position;
	}

	#endregion

	#region STATE_LIFECYCLE

	public override void Enter()
	{
		if (controller.AILerp == null)
		{
			Debug.LogError($"EntityKiteState: AILerp is null on {controller.gameObject.name}!");
			stateMachine.ChangeState(controller.IdleState);
			return;
		}

		controller.AILerp.canMove = true;
		controller.AILerp.canSearch = true;
		_recheckTimer = 0f;
	}

	public override void Update()
	{
		// 1. Return to idle if the target was lost
		if (controller.CurrentTarget == null)
		{
			stateMachine.ChangeState(controller.IdleState);
			return;
		}

		// 2. Yield movement control while knocked back
		if (controller.EntityMover != null && controller.EntityMover.IsKnockedBack)
			return;

		Vector2 currentPosition = controller.transform.position;
		Vector2 targetPosition = controller.CurrentTarget.position;
		float distanceToTarget = Vector2.Distance(currentPosition, targetPosition);

		// 3. Re-engage once the entity has created enough spacing
		if (distanceToTarget >= preferredDistance)
		{
			EntitySkillStateBase selectedAttack = controller.SkillController?.GetRandomSkillState();

			if (selectedAttack != null)
				stateMachine.ChangeState(selectedAttack);
			else
				stateMachine.ChangeState(controller.ChaseState);

			return;
		}

		// 4. Periodically recalculate a walkable retreat destination
		_recheckTimer -= Time.deltaTime;
		if (_recheckTimer <= 0f)
		{
			TrySetKiteDestination();
			_recheckTimer = recheckPathInterval;
		}

		// 5. Animate movement while keeping facing locked onto the target
		Vector2 currentVelocity = controller.AILerp.velocity;
		if (currentVelocity.magnitude > 0.01f)
		{
			Vector2 faceTargetDirection = (targetPosition - currentPosition).normalized;
			controller.EntityAnimator?.FaceDirection(faceTargetDirection);
			controller.EntityAnimator?.SetMoveAnimation(currentVelocity);
		} else
		{
			controller.EntityAnimator?.SetMoveAnimation(Vector2.zero);
		}
	}

	public override void Exit()
	{
		// 1. Stop pathfinding movement cleanly
		if (controller.AILerp != null)
		{
			controller.AILerp.canSearch = false;
			controller.AILerp.canMove = false;
			controller.AILerp.destination = controller.transform.position;
		}

		// 2. Zero out entity movement and walk animations
		controller.EntityMover?.SetMoveDirection(Vector2.zero);
		controller.EntityAnimator?.SetMoveAnimation(Vector2.zero);
	}

	#endregion
}
