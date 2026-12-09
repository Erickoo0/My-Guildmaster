using System;
using UnityEngine;
/// <summary>
/// High-speed player dash state. Temporarily boosts movement speed for a fixed number of
/// physics ticks while spawning periodic sprite afterimages.
/// </summary>
[Serializable]
public class PlayerDashState : State<ControllerPlayer>
{
	private const float DashSpeedMultiplier = 5f;
	private const float AfterImageStartingAlpha = 0.7f;
	private const float AfterImageInterval = 0.04f;

	private float _afterImageTimer;
	private float _dashTime;
	private float _defaultMoveSpeed;

	#region PRIVATE_HELPERS

	private void SpawnAfterImage()
	{
		SpriteRenderer spriteRenderer = controller.PlayerSpriteRenderer;
		if (spriteRenderer == null || AfterImageManager.Instance == null) return;

		AfterImageManager.Instance.SpawnAfterImage(
			spriteRenderer.sprite,
			controller.transform.position,
			Color.mediumPurple,
			AfterImageStartingAlpha);
	}

	#endregion

	#region STATE_LIFECYCLE

	public override void Enter()
	{
		// 1. Consume the buffered dash input and initialize the tick-based dash duration
		controller.DashInput = false;
		_dashTime = controller.DefaultDashTime;
		_afterImageTimer = 0f;

		// 2. Cache the base move speed and apply the dash speed boost
		_defaultMoveSpeed = controller.EntityMover.moveSpeed;
		controller.EntityMover.moveSpeed *= DashSpeedMultiplier;
	}

	public override void Update()
	{
		// 1. Continue steering and animating along the player's current movement input
		Vector2 input = controller.MovementInput;
		controller.EntityMover?.SetMoveDirection(input);
		controller.EntityAnimator?.SetMoveAnimation(input);

		// 2. Spawn afterimages at regular time intervals during the dash
		if (_afterImageTimer <= 0f)
		{
			SpawnAfterImage();
			_afterImageTimer = AfterImageInterval;
		}

		_afterImageTimer -= Time.deltaTime;
	}

	public override void PhysicsUpdate()
	{
		// Dash duration is counted down by 1 per FixedUpdate physics tick
		if (_dashTime > 0f)
			_dashTime--;
		else
			stateMachine.ChangeState(controller.IdleState);
	}

	public override void Exit()
	{
		controller.EntityMover.moveSpeed = _defaultMoveSpeed;
		controller.DashInput = false;
	}

	#endregion
}
