using UnityEngine;
using UnityEngine.InputSystem;
/// <summary>
/// Singleton accessor that exposes the active <see cref="PlayerInput"/> component for syncing Action Maps across systems.
/// </summary>
[RequireComponent(typeof(PlayerInput))]
public class PlayerInputManager : MonoBehaviour
{
	public static PlayerInputManager Instance { get; private set; }

	public PlayerInput PlayerInput { get; private set; }

	private void Awake()
	{
		if (Instance != null && Instance != this)
		{
			Destroy(gameObject);
			return;
		}

		Instance = this;
		PlayerInput = GetComponent<PlayerInput>();
	}
}
