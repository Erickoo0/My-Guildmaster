using System;
using UnityEngine;
/// <summary>
/// AI entity pursuit state. Pathfinds toward <see cref="ControllerEntity.CurrentTarget"/>,
/// transitioning into an available skill state when RequirementsList are met or into
/// <see cref="EntityKiteStateBase"/> when the target gets too close.
/// </summary>
[Serializable]
public class EntityChaseState : EntityChaseStateBase
{
	#region STATE_LIFECYCLE

	public override void Enter()
	{
		if (controller.AILerp == null) return;

		// 1. Re-enable pathfinding searches
		controller.AILerp.canSearch = true;

		// 2. Request an initial path toward the current target
		if (controller.CurrentTarget != null)
		{
			controller.AILerp.destination = controller.CurrentTarget.position;
			controller.AILerp.SearchPath();
		}
	}

	public override void Update()
	{
		if (controller.AILerp == null) return;

		// 1. Return to idle if the target was lost
		if (controller.CurrentTarget == null)
		{
			stateMachine.ChangeState(controller.IdleState);
			return;
		}

		// 2. Yield movement control while experiencing knockback
		if (controller.EntityMover != null && controller.EntityMover.IsKnockedBack)
			return;

		Vector2 currentPosition = controller.transform.position;
		Vector2 targetPosition = controller.CurrentTarget.position;
		float distanceToTarget = Vector2.Distance(currentPosition, targetPosition);

		// 3. Attempt to select a ready skill whose RequirementsList are satisfied
		EntitySkillStateBase selectedAttack = controller.SkillController?.GetRandomSkillState();

		if (selectedAttack != null)
		{
			// 4a. Halt movement, face the target, and execute the selected skill
			controller.AILerp.canMove = false;
			controller.AILerp.destination = currentPosition;

			Vector2 faceDirection = (targetPosition - currentPosition).normalized;
			controller.EntityAnimator?.FaceDirection(faceDirection);

			stateMachine.ChangeState(selectedAttack);
		} else
		{
			// 4b. Switch to kiting if the target closed inside the kite threshold
			if (controller.KiteState != null && controller.KiteState.CheckShouldKite(distanceToTarget))
			{
				stateMachine.ChangeState(controller.KiteState);
				return;
			}

			// 4c. Otherwise keep chasing the target along the A* path
			controller.AILerp.canMove = true;
			controller.AILerp.destination = targetPosition;
			controller.EntityAnimator?.SetMoveAnimation(controller.AILerp.velocity);
		}
	}

	public override void Exit()
	{
		// 1. Shut down pathfinding movement and search
		if (controller.AILerp != null)
		{
			controller.AILerp.canSearch = false;
			controller.AILerp.canMove = false;
			controller.AILerp.destination = controller.transform.position;
		}

		// 2. Zero out entity movement and walk animations
		controller.EntityMover?.SetMoveDirection(Vector2.zero);
		controller.EntityAnimator?.SetMoveAnimation(Vector2.zero);
	}

	#endregion
}
