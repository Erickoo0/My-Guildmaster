using System;
using UnityEngine;
/// <summary>
/// Standard player locomotion state. Drives movement and walk animation from player input,
/// returning to idle when input stops or transitioning to dash when requested/buffered.
/// </summary>
[Serializable]
public class PlayerMoveState : State<ControllerPlayer>
{
	public override void Update()
	{
		Vector2 input = controller.MovementInput;

		// 1. Return to idle if the player stops providing directional input
		if (input == Vector2.zero)
		{
			stateMachine.ChangeState(controller.IdleState);
			return;
		}

		// 2. Transition into a dash if dash input is buffered and off cooldown
		if (controller.CanStartDash())
		{
			stateMachine.ChangeState(controller.DashState);
			return;
		}

		// 3. Apply movement direction and update walk animation
		controller.EntityMover?.SetMoveDirection(input);
		controller.EntityAnimator?.SetMoveAnimation(input);
	}
}
