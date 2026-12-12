using UnityEngine;
using UnityEngine.Events;
/// <summary>
/// Generic interactable component for world props that invokes Inspector-bound <see cref="UnityEvent"/> callbacks.
/// </summary>
public class InteractableProp : MonoBehaviour, IInteractable, IInteractionPointProvider
{
	[Header("References")]
	[Tooltip("Optional. If null, will use the object's transform Position.")]
	[SerializeField] private Transform interactionPoint;

	[Header("Settings")]
	[SerializeField] private bool isInteractable = true;
	[Tooltip("The method to call when the object is interacted with.")]
	[SerializeField] private UnityEvent onInteract;

	public bool CanInteract() => isInteractable;

	/// <summary>
	/// Invokes the configured interaction event when interaction is allowed.
	/// </summary>
	public void Interact(ControllerPlayer controllerPlayer)
	{
		if (!CanInteract()) return;
		onInteract?.Invoke();
	}

	public Vector2 GetInteractionPoint() =>
		interactionPoint != null ? interactionPoint.position : transform.position;

	/// <summary>
	/// Enables or disables player interaction with this prop.
	/// </summary>
	public void SetInteractable(bool value) => isInteractable = value;
}
