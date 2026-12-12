using System;
using UnityEngine;
/// <summary>
/// State representing the player sitting on an <see cref="InteractableSeat"/>.
/// Snaps Position, locks movement, adjusts sprite sorting order, and ignores seat collisions.
/// </summary>
[Serializable]
public class PlayerSitState : State<ControllerPlayer>
{
	private int _originalSortingOrder;
	private InteractableSeat _seat;
	private Vector2 _seatPosition;

	#region STATE_LIFECYCLE

	/// <summary>
	/// Assigns the target seat and world snap Position before entering the sit state.
	/// </summary>
	public void Setup(InteractableSeat seat, Vector2 seatPosition)
	{
		_seat = seat;
		_seatPosition = seatPosition;
	}

	public override void Enter()
	{
		// 1. Snap the player's Position to the seat
		controller.transform.position = _seatPosition;

		// 2. Lock player movement and halt walk animations
		controller.EntityMover?.SetMoveDirection(Vector2.zero);
		controller.EntityAnimator?.SetMoveAnimation(Vector2.zero);
		controller.SetCanMove(false);

		// 3. Apply the seat's sorting order offset
		if (controller.PlayerSpriteRenderer != null && _seat != null)
		{
			_originalSortingOrder = controller.PlayerSpriteRenderer.sortingOrder;
			controller.PlayerSpriteRenderer.sortingOrder += _seat.SortingOrderOffset;
		}

		// 4. Disable collision with the seat colliders
		if (controller.PlayerCollider != null && _seat?.SeatColliders != null)
		{
			foreach (Collider2D seatCollider in _seat.SeatColliders)
			{
				if (seatCollider != null)
					Physics2D.IgnoreCollision(controller.PlayerCollider, seatCollider, true);
			}
		}

		// 5. Play the sitting animation
		controller.EntityAnimator?.SetSitAnimation(true);
	}

	public override void Exit()
	{
		// 1. Unlock player movement
		controller.SetCanMove(true);

		// 2. Re-enable collision with the seat colliders if the seat is still valid
		if (controller.PlayerCollider != null && _seat?.SeatColliders != null)
		{
			foreach (Collider2D seatCollider in _seat.SeatColliders)
			{
				if (seatCollider != null)
					Physics2D.IgnoreCollision(controller.PlayerCollider, seatCollider, false);
			}
		}

		// 3. Restore original sorting order and clear the sitting animation
		if (controller.PlayerSpriteRenderer != null)
			controller.PlayerSpriteRenderer.sortingOrder = _originalSortingOrder;

		controller.EntityAnimator?.SetSitAnimation(false);

		// 4. Release the seat reference
		if (_seat != null)
		{
			_seat.FreeSeat();
			_seat = null;
		}
	}

	#endregion
}
