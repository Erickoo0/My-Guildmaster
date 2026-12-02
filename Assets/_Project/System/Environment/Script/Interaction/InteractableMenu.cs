using UnityEngine;
/// <summary>
/// Interactable component for props that toggle a global UI menu via <see cref="EventBus"/>.
/// </summary>
public class InteractableMenu : MonoBehaviour, IInteractable
{
	[SerializeField] private bool _isInteractable = true;

	[Header("References")]
	[SerializeField] private MenuType _menu;

	public bool CanInteract() => _isInteractable && _menu != MenuType.None;

	public void Interact(ControllerPlayer controllerPlayer)
	{
		if (!CanInteract()) return;
		EventBus.RequestMenuToggle(_menu);
	}

	/// <summary>
	/// Enables or disables player interaction with this menu prop.
	/// </summary>
	public void SetInteractable(bool value) => _isInteractable = value;
}
