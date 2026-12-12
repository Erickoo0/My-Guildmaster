using System;
using UnityEngine;
using Random = UnityEngine.Random;

/// <summary>
/// Pauses an NPC in place for a short randomized duration after reaching a POI
/// before returning them to their active scheduled state.
/// </summary>
[Serializable]
public class NPCIdleState : BaseNPCIdleState
{
	private const float MinIdleTime = 10f;
	private const float MaxIdleTime = 20f;
	private float _idleTime;

	private NPCScheduleController _scheduleController;
	private bool _shouldSkipNextIdle = false;

	#region STATE_LIFECYCLE

	/// <summary>
	/// Causes the next idle period to finish immediately (used when passing through transit doorways).
	/// </summary>
	public void SkipNextIdle() => _shouldSkipNextIdle = true;

	/// <summary>
	/// Halts NPC movement and schedules a randomized idle duration unless skipped.
	/// </summary>
	public override void Enter()
	{
		// 1. Lazily cache the schedule controller reference
		if (_scheduleController == null)
			_scheduleController = controller.GetComponent<NPCScheduleController>();

		// 2. Halt movement and display idle animation
		controller.EntityMover?.SetMoveDirection(Vector2.zero);
		controller.EntityAnimator?.SetMoveAnimation(Vector2.zero);

		// 3. Skip wait after a transit warp, or roll a random idle duration
		if (_shouldSkipNextIdle)
		{
			_idleTime = 0f;
			_shouldSkipNextIdle = false;
		} else
		{
			_idleTime = Random.Range(MinIdleTime, MaxIdleTime);
		}
	}

	/// <summary>
	/// Counts down the idle timer and returns the NPC to their scheduled state once elapsed.
	/// </summary>
	public override void Update()
	{
		if (_idleTime > 0f)
			_idleTime -= Time.deltaTime;
		else if (_scheduleController != null && _scheduleController.CurrentScheduledState != null)
			stateMachine.ChangeState(_scheduleController.CurrentScheduledState);
	}

	/// <summary>
	/// Clears movement input and records this state as the previous state.
	/// </summary>
	public override void Exit()
	{
		controller.EntityMover?.SetMoveDirection(Vector2.zero);
		stateMachine.SetPreviousState(this);
	}

	#endregion
}
