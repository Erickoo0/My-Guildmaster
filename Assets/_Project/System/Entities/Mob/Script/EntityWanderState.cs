using System;
using UnityEngine;
using Random = UnityEngine.Random;

/// <summary>
/// AI entity wandering state. Picks random points within <see cref="ControllerEntity.WanderRadius"/>
/// around the entity's spawn anchor, includes anti-stuck recovery, and transitions to chase when
/// a target is spotted.
/// </summary>
[Serializable]
public class EntityWanderState : EntityWanderStateBase
{
	private readonly float _positionCheckInterval = 0.5f;
	private readonly float _stuckThreshold = 0.1f;
	private readonly float _stuckTimerMax = 5f;
	private Vector2 _lastPosition;
	private float _positionCheckTimer;

	[Header("Anti-Stuck Variables")]
	private float _stuckTimer;
	private Vector2 _targetDestination;

	#region STATE_LIFECYCLE

	public override void Enter()
	{
		// 1. Enable A* pathfinding movement and searches
		if (controller.AILerp != null)
		{
			controller.AILerp.canSearch = true;
			controller.AILerp.canMove = true;
		}

		// 2. Reset anti-stuck tracking timers and pick an initial destination
		_stuckTimer = 0f;
		_positionCheckTimer = _positionCheckInterval;
		_lastPosition = controller.transform.position;

		SetNewDestination();
	}

	public override void Update()
	{
		// 1. Switch to chase immediately if a target is acquired
		if (controller.CurrentTarget != null && controller.ChaseState != null)
		{
			stateMachine.ChangeState(controller.ChaseState);
			return;
		}

		// 2. Yield movement control while knocked back
		if (controller.EntityMover != null && controller.EntityMover.IsKnockedBack)
			return;

		// 3. Pause in idle once the current wander destination is reached
		if (controller.AILerp != null && !controller.AILerp.pathPending && controller.AILerp.reachedEndOfPath)
		{
			stateMachine.ChangeState(controller.IdleState);
			return;
		}

		// 4. Drive walk animation from AILerp velocity
		if (controller.EntityAnimator != null && controller.AILerp != null)
			controller.EntityAnimator.SetMoveAnimation(controller.AILerp.velocity);

		// 5. Repath if the entity stops making forward progress
		CheckForStuck();
	}

	public override void Exit()
	{
		// 1. Shut down pathfinding search and movement
		if (controller.AILerp != null)
		{
			controller.AILerp.canSearch = false;
			controller.AILerp.canMove = false;
			controller.AILerp.destination = controller.transform.position;
		}

		// 2. Zero out rigidbody velocity, movement direction, and walk animation
		if (controller._rigidBody2D != null)
			controller._rigidBody2D.linearVelocity = Vector2.zero;

		controller.EntityMover?.SetMoveDirection(Vector2.zero);
		controller.EntityAnimator?.SetMoveAnimation(Vector2.zero);
	}

	#endregion

	#region WANDER_PATHING

	private void SetNewDestination()
	{
		if (controller.AILerp == null) return;

		_targetDestination = controller.SpawnPosition + (Random.insideUnitCircle*controller.WanderRadius);
		controller.AILerp.destination = _targetDestination;
		controller.AILerp.SearchPath();
	}

	private void CheckForStuck()
	{
		_positionCheckTimer -= Time.deltaTime;
		if (_positionCheckTimer > 0f) return;

		// 1. Accumulate stuck time if the entity moved less than the threshold since the last check
		if (Vector2.Distance(_lastPosition, controller.transform.position) < _stuckThreshold)
			_stuckTimer += _positionCheckInterval;
		else
			_stuckTimer = 0f;

		// 2. Pick a fresh wander point if stuck for longer than the maximum tolerance
		if (_stuckTimer > _stuckTimerMax)
		{
			Debug.Log($"[{controller.gameObject.name}] stuck while wandering! Resetting path.");
			_stuckTimer = 0f;
			SetNewDestination();
		}

		_lastPosition = controller.transform.position;
		_positionCheckTimer = _positionCheckInterval;
	}

	#endregion
}
