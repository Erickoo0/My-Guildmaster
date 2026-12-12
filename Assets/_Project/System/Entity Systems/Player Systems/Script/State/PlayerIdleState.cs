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
		Vector2 input = controller.MovementInput;

		// 1. Transition to walking when directional input is detected
		if (input != Vector2.zero)
		{
			stateMachine.ChangeState(controller.MoveState);
		} else
		{
			// 2. Keep movement and walk animation halted while idle
			controller.EntityMover?.SetMoveDirection(Vector2.zero);
			controller.EntityAnimator?.SetMoveAnimation(Vector2.zero);
		}
	}
}
