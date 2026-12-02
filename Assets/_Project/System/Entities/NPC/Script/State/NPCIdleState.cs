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
	private float _idleTime;
	private NPCScheduleController _scheduleController;
	private bool _skipNextIdle = false;
	private float maxIdleTime = 20f;
	private float minIdleTime = 10f;

	/// <summary>
	/// Causes the next idle period to finish immediately (used when passing through transit doorways).
	/// </summary>
	public void SkipNextIdle() => _skipNextIdle = true;

	public override void Enter()
	{
		// 1. Lazily cache the schedule controller reference
		if (_scheduleController == null)
			_scheduleController = controller.GetComponent<NPCScheduleController>();

		// 2. Halt movement and display idle animation
		controller.EntityMover?.SetMoveDirection(Vector2.zero);
		controller.EntityAnimator?.SetMoveAnimation(Vector2.zero);

		// 3. Skip wait after a transit warp, or roll a random idle duration
		if (_skipNextIdle)
		{
			_idleTime = 0f;
			_skipNextIdle = false;
		} else
		{
			_idleTime = Random.Range(minIdleTime, maxIdleTime);
		}
	}

	public override void Update()
	{
		if (_idleTime > 0)
			_idleTime -= Time.deltaTime;
		else if (_scheduleController != null && _scheduleController.CurrentScheduledState != null)
			stateMachine.ChangeState(_scheduleController.CurrentScheduledState);
	}

	public override void PhysicsUpdate() {}

	public override void HandleInput() {}

	public override void Exit()
	{
		controller.EntityMover?.SetMoveDirection(Vector2.zero);
		stateMachine.SetPreviousState(this);
	}
}
