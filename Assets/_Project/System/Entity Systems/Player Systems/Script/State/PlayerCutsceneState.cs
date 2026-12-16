using System;
using UnityEngine;
/// <summary>
/// Player state active during cutscenes.
/// Suspends normal PlayerIdleState / PlayerMoveState transitions so <see cref="CutsceneManager"/> steps
/// (e.g., CutsceneStepMovePlayer) can drive <see cref="EntityMover"/> and <see cref="EntityAnimator"/>.
/// </summary>
[Serializable]
public class PlayerCutsceneState : State<ControllerPlayer>
{
	public override void Enter()
	{
		controller.EntityMover?.SetMoveDirection(Vector2.zero);
		controller.EntityAnimator?.SetMoveAnimation(Vector2.zero);
	}

	public override void Exit()
	{
		controller.EntityMover?.SetMoveDirection(Vector2.zero);
		controller.EntityAnimator?.SetMoveAnimation(Vector2.zero);
	}
}
