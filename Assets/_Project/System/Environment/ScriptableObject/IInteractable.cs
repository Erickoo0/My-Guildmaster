/// <summary>
/// Defines the contract for any world object or entity that the player can interact with.
/// </summary>
public interface IInteractable
{
	bool CanInteract();
	void Interact(ControllerPlayer controllerPlayer);
}
