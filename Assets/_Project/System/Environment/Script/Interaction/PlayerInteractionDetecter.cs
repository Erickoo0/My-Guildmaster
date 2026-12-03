using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using Object = UnityEngine.Object;

/// <summary>
/// Detects and manages <see cref="IInteractable"/> objects overlapping the player's trigger collider.
/// Selects the closest valid target each frame, toggles the interact prompt icon, and routes
/// player interact input to either the target or the active equipped item.
/// </summary>
public class PlayerInteractionDetecter : MonoBehaviour
{
	[SerializeField] private GameObject interactIcon;

	// Maps each overlapping interactable to the number of its colliders currently inside the trigger
	private readonly Dictionary<IInteractable, int> _interactablesInRange = new Dictionary<IInteractable, int>();
	private readonly List<IInteractable> _invalidBuffer = new List<IInteractable>();

	private ControllerPlayer _controllerPlayer;
	private IInteractable _interactableTarget;

	private void Awake()
	{
		_controllerPlayer = GetComponent<ControllerPlayer>();
	}

	private void Update()
	{
		if (PauseManager.IsGamePaused) return;

		UpdateTarget();
	}

	#region TRIGGER_TRACKING

	private void OnTriggerEnter2D(Collider2D other)
	{
		if (!TryGetInteractable(other, out IInteractable interactable)) return;

		// Increment overlap count for multi-collider interactables, or register the first overlap
		if (_interactablesInRange.TryGetValue(interactable, out int overlapCount))
			_interactablesInRange[interactable] = overlapCount + 1;
		else
			_interactablesInRange.Add(interactable, 1);
	}

	private void OnTriggerExit2D(Collider2D other)
	{
		if (!TryGetInteractable(other, out IInteractable interactable)) return;
		if (!_interactablesInRange.TryGetValue(interactable, out int overlapCount)) return;

		// Only stop tracking once every collider belonging to this interactable has exited
		overlapCount--;
		if (overlapCount <= 0)
			_interactablesInRange.Remove(interactable);
		else
			_interactablesInRange[interactable] = overlapCount;
	}

	/// <summary>
	/// Attempts to resolve an <see cref="IInteractable"/> on the collider, its parents, or its children.
	/// </summary>
	private static bool TryGetInteractable(Collider2D other, out IInteractable interactable)
	{
		if (other.TryGetComponent(out interactable)) return true;

		interactable = other.GetComponentInParent<IInteractable>();
		if (interactable != null) return true;

		interactable = other.GetComponentInChildren<IInteractable>();
		return interactable != null;
	}

	#endregion

	#region TARGET_AND_INTERACTION

	/// <summary>
	/// Handles player interact input, prioritizing the closest valid interactable
	/// and falling back to using the active equipped item when none is in range.
	/// </summary>
	public void OnInteract(InputAction.CallbackContext context)
	{
		if (!context.performed) return;

		// 1. Trigger interaction with the closest valid target if available
		if (_interactableTarget != null && _interactableTarget.CanInteract())
		{
			_interactableTarget.Interact(_controllerPlayer);
		}
		// 2. Fall back to activating the player's currently equipped item
		else if (PlayerEquipmentManager.Instance != null)
		{
			PlayerEquipmentManager.Instance.TryUseActiveItem();
		}
	}

	/// <summary>
	/// Evaluates tracked interactables without heap allocations, prunes destroyed references,
	/// and highlights the closest currently interactable target.
	/// </summary>
	private void UpdateTarget()
	{
		// 1. Early-out when nothing is overlapping the interaction trigger
		if (_interactablesInRange.Count == 0)
		{
			_interactableTarget = null;
			if (interactIcon != null) interactIcon.SetActive(false);
			return;
		}

		// 2. Find the closest valid interactable while collecting any destroyed Unity references
		Vector2 playerPosition = transform.position;
		IInteractable closestTarget = null;
		float closestSqrDistance = float.MaxValue;

		foreach (IInteractable interactable in _interactablesInRange.Keys)
		{
			if (interactable == null || (interactable is Object unityObj && unityObj == null))
			{
				_invalidBuffer.Add(interactable);
				continue;
			}

			if (!interactable.CanInteract()) continue;

			float sqrDistance = (playerPosition - GetInteractablePosition(interactable)).sqrMagnitude;
			if (sqrDistance < closestSqrDistance)
			{
				closestSqrDistance = sqrDistance;
				closestTarget = interactable;
			}
		}

		// 3. Remove any destroyed interactables discovered during the scan
		if (_invalidBuffer.Count > 0)
		{
			for (int i = 0; i < _invalidBuffer.Count; i++)
				_interactablesInRange.Remove(_invalidBuffer[i]);

			_invalidBuffer.Clear();
		}

		// 4. Update active target and prompt icon visibility
		_interactableTarget = closestTarget;
		if (interactIcon != null)
			interactIcon.SetActive(_interactableTarget != null);
	}

	/// <summary>
	/// Resolves the spatial anchor used for proximity sorting, preferring
	/// <see cref="IInteractionPointProvider"/> when implemented.
	/// </summary>
	private static Vector2 GetInteractablePosition(IInteractable interactable)
	{
		if (interactable is IInteractionPointProvider interactionPointProvider)
			return interactionPointProvider.GetInteractionPoint();

		if (interactable is MonoBehaviour interactableBehaviour)
			return interactableBehaviour.transform.position;

		return Vector2.zero;
	}

	#endregion
}
