using System;
using UnityEngine;
/// <summary>
/// Default stationary player state. Stops movement and transitions to <see cref="PlayerMoveState"/>
/// as soon as directional movement input is received.
/// </summary>
[Serializable]
public class PlayerIdleState : State<ControllerPlayer>
{
	public override void Enter()
	{
		controller.EntityMover?.SetMoveDirection(Vector2.zero);
		controller.EntityAnimator?.SetMoveAnimation(Vector2.zero);
	}

	public override void Update()
	{
		// 1. Allow dashing directly out of idle on the same frame movement and dash are pressed
		if (controller.CanStartDash())
		{
			stateMachine.ChangeState(controller.DashState);
			return;
		}

		Vector2 input = controller.MovementInput;

		// 2. Transition to walking when directional input is detected
		if (input != Vector2.zero)
		{
			stateMachine.ChangeState(controller.MoveState);
		} else
		{
			// 3. Keep movement and walk animation halted while idle
			controller.EntityMover?.SetMoveDirection(Vector2.zero);
			controller.EntityAnimator?.SetMoveAnimation(Vector2.zero);
		}
	}
}
