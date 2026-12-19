using System;
using UnityEngine;
using Random = UnityEngine.Random;

/// <summary>
/// AI entity wandering state. Picks random points within <see cref="ControllerEntity.WanderRadius"/>
/// around the entity's spawn anchor, includes anti-stuck recovery, and transitions to chase or Flee when
/// a target is acquired.
/// </summary>
[Serializable]
public class EntityWanderState : EntityWanderStateBase
{
	private const float POSITION_CHECK_INTERVAL = 0.5f;
	private const float STUCK_THRESHOLD = 0.1f;
	private const float STUCK_TIMER_MAX = 5f;

	private Vector2 _lastPosition;
	private float _positionCheckTimer;
	private float _stuckTimer;
	private Vector2 _targetDestination;
	private bool _wasKnockedBack;

	#region UNITY_LIFECYCLE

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
		_positionCheckTimer = POSITION_CHECK_INTERVAL;
		_lastPosition = controller.transform.position;
		_wasKnockedBack = false;

		SetNewDestination();
	}

	public override void Update()
	{
		// 1. Engage immediately if a target is acquired
		if (controller.CurrentTarget != null)
		{
			State<ControllerEntity> engageState = controller.GetEngageState();
			if (engageState != null && engageState != this)
			{
				stateMachine.ChangeState(engageState);
				return;
			}
		}

		// 2. Yield movement control while knocked back and immediately repath once knockback finishes
		if (controller.EntityMover != null && controller.EntityMover.IsKnockedBack)
		{
			_wasKnockedBack = true;
			return;
		}

		if (_wasKnockedBack)
		{
			_wasKnockedBack = false;
			if (controller.AILerp != null)
			{
				controller.AILerp.destination = _targetDestination;
				controller.AILerp.SearchPath();
			}
		}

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
		if (controller.Rigidbody2D != null)
			controller.Rigidbody2D.linearVelocity = Vector2.zero;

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
		if (Vector2.Distance(_lastPosition, controller.transform.position) < STUCK_THRESHOLD)
			_stuckTimer += POSITION_CHECK_INTERVAL;
		else
			_stuckTimer = 0f;

		// 2. Pick a fresh wander point if stuck for longer than the maximum tolerance
		if (_stuckTimer > STUCK_TIMER_MAX)
		{
			Debug.Log($"[{controller.gameObject.name}] stuck while wandering! Resetting path.");
			_stuckTimer = 0f;
			SetNewDestination();
		}

		_lastPosition = controller.transform.position;
		_positionCheckTimer = POSITION_CHECK_INTERVAL;
	}

	#endregion
}
