using System;
using UnityEngine;
/// <summary>
/// Player dash state. Locks direction, duration, and controls I-Frames, collision pass-through, cooldown tracking, and vfx.
/// </summary>
[Serializable]
public class PlayerDashState : State<ControllerPlayer>
{
	private const float AfterImageStartingAlpha = 0.7f;
	private const float AfterImageInterval = 0.04f;

	private float _afterImageTimer;
	private Vector2 _dashDirection;
	private float _dashTimer;
	private bool _hasModifiedExcludeLayers;
	private LayerMask _originalExcludeLayers; // Cached original layers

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

	#region UNITY_LIFECYCLE

	public override void Enter()
	{
		// 1. Lock dash direction to the currently held movement input
		Vector2 input = controller.MovementInput;
		if (input == Vector2.zero)
		{
			controller.ConsumeDashBuffer();
			stateMachine.ChangeState(controller.IdleState);
			return;
		}

		_dashDirection = input.normalized;
		_dashTimer = controller.DashDuration;
		_afterImageTimer = 0f;
		_hasModifiedExcludeLayers = false;

		// 2. Consume dash buffer and start dash cooldown
		controller.ConsumeDashBuffer();
		controller.TriggerDashCooldown();

		// 3. Enable dash I-Frames on the player's HurtBox
		controller.HurtBox?.SetDashInvulnerable(true);

		// 4. Exclude enemy collisions during dash so the player can pass-through
		if (controller.PlayerCollider != null && controller.DashPassthroughLayers.value != 0)
		{
			_originalExcludeLayers = controller.PlayerCollider.excludeLayers;
			controller.PlayerCollider.excludeLayers |= controller.DashPassthroughLayers;
			_hasModifiedExcludeLayers = true;
		}

		// 5. Hand movement control to EntityMover's dash override and face the dash direction
		controller.EntityMover?.StartDash(_dashDirection, controller.DashSpeed);
		controller.EntityAnimator?.SetMoveAnimation(_dashDirection);
	}

	public override void Update()
	{
		// 1. Spawn afterimages at regular time intervals during the dash
		if (_afterImageTimer <= 0f)
		{
			SpawnAfterImage();
			_afterImageTimer = AfterImageInterval;
		}

		_afterImageTimer -= Time.deltaTime;

		// 2. Count down dash duration
		_dashTimer -= Time.deltaTime;
		if (_dashTimer <= 0f)
		{
			State<ControllerPlayer> nextState = controller.MovementInput != Vector2.zero ? controller.MoveState : controller.IdleState;
			stateMachine.ChangeState(nextState);
		}
	}

	public override void Exit()
	{
		// 1. Stop dash movement override
		controller.EntityMover?.StopDash();

		// 2. Disable Dash I-Frames
		controller.HurtBox?.SetDashInvulnerable(false);

		// 3. Restore original exclusion layers
		if (_hasModifiedExcludeLayers && controller.PlayerCollider != null)
		{
			controller.PlayerCollider.excludeLayers = _originalExcludeLayers;
			_hasModifiedExcludeLayers = false;
		}
	}

	#endregion
}
