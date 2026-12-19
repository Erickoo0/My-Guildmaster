using System;
using UnityEngine;
using Random = UnityEngine.Random;

/// <summary>
/// AI entity idle state. Halts movement for a short random pause, then transitions to
/// <see cref="EntityWanderStateBase"/> unless a target triggers engagement (Chase or Flee).
/// </summary>
[Serializable]
public class EntityIdleState : EntityIdleStateBase
{
	private float _idleTime;

	#region UNITY_LIFECYCLE

	public override void Enter()
	{
		// 1. Stop entity movement, walk animation, and residual physics velocity
		controller.EntityMover?.SetMoveDirection(Vector2.zero);
		controller.EntityAnimator?.SetMoveAnimation(Vector2.zero);
		if (controller.Rigidbody2D != null)
			controller.Rigidbody2D.linearVelocity = Vector2.zero;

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
		// 1. Engage immediately (Chase for Neutral/Aggressive, Flee for Passive) if a target is present
		if (controller.CurrentTarget != null)
		{
			State<ControllerEntity> engageState = controller.GetEngageState();
			if (engageState != null && engageState != this)
			{
				stateMachine.ChangeState(engageState);
				return;
			}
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
