using System;
using UnityEngine;
using Random = UnityEngine.Random;

/// <summary>
/// AI entity idle state. Halts movement for a short random pause, then transitions to
/// <see cref="EntityWanderStateBase"/> unless a target triggers <see cref="EntityChaseStateBase"/>.
/// </summary>
[Serializable]
public class EntityIdleState : EntityIdleStateBase
{
	private float _idleTime;

	#region STATE_LIFECYCLE

	public override void Enter()
	{
		// 1. Stop entity movement, walk animation, and residual physics velocity
		controller.EntityMover?.SetMoveDirection(Vector2.zero);
		controller.EntityAnimator?.SetMoveAnimation(Vector2.zero);
		if (controller._rigidBody2D != null)
			controller._rigidBody2D.linearVelocity = Vector2.zero;

		// 2. Pause AILerp pathfinding while idle
		if (controller.AILerp != null)
		{
			controller.AILerp.canSearch = false;
			controller.AILerp.canMove = false;
		}

		// 3. Pick a short randomized idle duration before wandering again
		_idleTime = Random.Range(0.5f, 1.5f);
	}

	public override void Update()
	{
		// 1. Chase immediately if a target is present
		if (controller.CurrentTarget != null && controller.ChaseState != null)
		{
			stateMachine.ChangeState(controller.ChaseState);
			return;
		}

		// 2. Wait out the idle timer, then transition to wandering
		if (_idleTime > 0f)
			_idleTime -= Time.deltaTime;
		else if (controller.WanderState != null)
			stateMachine.ChangeState(controller.WanderState);
	}

	public override void Exit()
	{
		controller.EntityMover?.SetMoveDirection(Vector2.zero);
	}

	#endregion
}
