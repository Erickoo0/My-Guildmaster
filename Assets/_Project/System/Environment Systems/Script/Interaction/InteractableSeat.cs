using UnityEngine;
/// <summary>
/// Interactable component representing a sittable prop (chair, bench, stool).
/// Transitions the player into <see cref="PlayerSitState"/> when empty, or back to idle
/// when the seated player interacts again.
/// </summary>
public class InteractableSeat : MonoBehaviour, IInteractable, IInteractionPointProvider
{
	[Header("References")]
	[SerializeField] private Transform _seatPosition;
	public Collider2D[] SeatColliders;

	[Header("Settings")]
	[SerializeField] private bool _isInteractable = true;
	public int SortingOrderOffset = 1;

	private ControllerBase _sittingEntity;

	#region LIFECYCLE

	private void Awake() => SeatColliders = GetComponents<Collider2D>();

	#endregion

	#region PUBLIC_API

	// Remains interactable while occupied so the seated player can press Interact again to stand up
	public bool CanInteract() => _isInteractable;

	/// <summary>
	/// Seats the player if the seat is empty, or stands them back up if they are currently seated.
	/// </summary>
	public void Interact(ControllerPlayer player)
	{
		if (!_isInteractable || player == null) return;

		if (_sittingEntity == null)
		{
			State currentState = player.StateMachine.CurrentState;
			if (currentState != player.IdleState && currentState != player.MoveState)
				return;

			if (player.SitState is PlayerSitState sitState)
			{
				_sittingEntity = player;
				sitState.Setup(this, GetInteractionPoint());
				player.StateMachine.ChangeState(sitState);
			}
		} else if (_sittingEntity == player)
		{
			player.StateMachine.ChangeState(player.IdleState);
		}
	}

	/// <summary>
	/// Returns the world position of the seat anchor, falling back to this object's transform.
	/// </summary>
	public Vector2 GetInteractionPoint() => _seatPosition != null ? _seatPosition.position : transform.position;

	/// <summary>
	/// Clears the occupant reference when the seated entity exits <see cref="PlayerSitState"/>.
	/// </summary>
	public void FreeSeat() => _sittingEntity = null;

	/// <summary>
	/// Enables or disables player interaction with this seat.
	/// </summary>
	public void SetInteractable(bool value) => _isInteractable = value;

	#endregion
}
