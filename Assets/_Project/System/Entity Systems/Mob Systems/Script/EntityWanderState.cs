using Pathfinding;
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
	private const int MAX_DESTINATION_ATTEMPTS = 6;
	private const float MIN_WANDER_STEP_DISTANCE = 0.75f;
	private const float POSITION_CHECK_INTERVAL = 0.5f;
	private const float STUCK_DISTANCE_THRESHOLD = 0.1f;

	[Header("Wander Settings")]
	[SerializeField, Min(0.05f)] private float _stuckRepathTime = 1.5f;
	[SerializeField] private LayerMask _obstacleLayerMask;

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
		ResetStuckTracking();
		_wasKnockedBack = false;

		if (!TrySetNewDestination())
			stateMachine.ChangeState(controller.IdleState);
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
			ResetStuckTracking();
			if (controller.AILerp != null)
			{
				controller.AILerp.canSearch = true;
				controller.AILerp.canMove = true;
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

	private bool TrySetNewDestination()
	{
		if (controller.AILerp == null)
			return false;

		Vector2 currentPosition = controller.transform.position;
		float maxAllowedSpawnDistance = controller.WanderRadius + 1f;

		// 1. Try several random candidate points inside WanderRadius and pick the first valid walkable one
		for (int attempt = 0; attempt < MAX_DESTINATION_ATTEMPTS; attempt++)
		{
			Vector2 rawPoint = controller.SpawnPosition + (Random.insideUnitCircle*(controller.WanderRadius));
			Vector2 candidate = rawPoint;

			// 2. Route to nearest A* node
			if (AstarPath.active != null)
			{
				NNInfo nearest = AstarPath.active.GetNearest(rawPoint, NNConstraint.Default);
				if (nearest.node == null || !nearest.node.Walkable)
					continue;

				candidate = (Vector3)nearest.position;
			}

			// 3. Skip points that snapped too far outside wander radius or barely move the mob
			if (Vector2.Distance(candidate, controller.SpawnPosition) > maxAllowedSpawnDistance)
				continue;
			if (Vector2.Distance(candidate, currentPosition) < MIN_WANDER_STEP_DISTANCE)
				continue;

			// 4. Reject points blocked directly by a solid wall
			if (_obstacleLayerMask.value != 0 && Physics2D.Linecast(currentPosition, candidate, _obstacleLayerMask).collider != null)
				continue;

			ApplyDestination(candidate);
			return true;
		}

		// 2. Fallback: return toward nearest walkable node around SpawnPosition if not already there
		Vector2 fallbackPoint = controller.SpawnPosition;
		if (AstarPath.active != null)
		{
			NNInfo spawnNearest = AstarPath.active.GetNearest(controller.SpawnPosition, NNConstraint.Default);
			if (spawnNearest.node != null && spawnNearest.node.Walkable)
				fallbackPoint = (Vector3)spawnNearest.position;
		}

		if (Vector2.Distance(fallbackPoint, currentPosition) >= MIN_WANDER_STEP_DISTANCE)
		{
			ApplyDestination(fallbackPoint);
			return true;
		}

		return false;
	}

	private void ApplyDestination(Vector2 candidate)
	{
		_targetDestination = candidate;
		controller.AILerp.destination = _targetDestination;
		controller.AILerp.SearchPath();
		ResetStuckTracking();
	}

	private void CheckForStuck()
	{
		// 1. Wait while aync A* calculations are pending
		if (controller.AILerp != null && controller.AILerp.pathPending)
			return;

		_positionCheckTimer -= Time.deltaTime;
		if (_positionCheckTimer > 0f)
			return;

		// 1. Accumulate stuck time if the entity moved less than the threshold since the last check
		if (Vector2.Distance(_lastPosition, controller.transform.position) < STUCK_DISTANCE_THRESHOLD)
			_stuckTimer += POSITION_CHECK_INTERVAL;
		else
			_stuckTimer = 0f;

		_lastPosition = controller.transform.position;
		_positionCheckTimer = POSITION_CHECK_INTERVAL;

		// 3. Pick a fresh walkable point
		if (_stuckTimer >= _stuckRepathTime)
		{
			if (!TrySetNewDestination())
				stateMachine.ChangeState(controller.IdleState);
		}
	}

	private void ResetStuckTracking()
	{
		_stuckTimer = 0f;
		_positionCheckTimer = POSITION_CHECK_INTERVAL;
		_lastPosition = controller.transform.position;
	}

	#endregion
}
