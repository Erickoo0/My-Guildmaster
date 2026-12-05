using UnityEngine;
using UnityEngine.InputSystem;
/// <summary>
/// Maps numeric hotbar key presses (1–9, 0) to player inventory hotbar slot indices (0–9).
/// </summary>
public class HotbarManager : MonoBehaviour
{
	private const int HotbarSlotCount = 10;

	public static HotbarManager Instance { get; private set; }

	private void Awake()
	{
		if (Instance != null && Instance != this)
		{
			Debug.LogWarning("[HotbarManager] Multiple HotbarManager instances detected. Destroying duplicate.");
			Destroy(gameObject);
			return;
		}

		Instance = this;
	}

	private void OnDestroy()
	{
		if (Instance == this)
			Instance = null;
	}

	/// <summary>
	/// Handles numeric key input and selects the corresponding hotbar slot in <see cref="ItemStoragePlayer"/>.
	/// </summary>
	public void OnSelectSlot(InputAction.CallbackContext context)
	{
		if (!context.performed || ItemStoragePlayer.Instance == null || context.control == null)
			return;

		// 1. Extract the trailing digit from the bound control name (e.g. "1"-"9", "0")
		string keyName = context.control.name;
		if (string.IsNullOrEmpty(keyName))
			return;

		char lastChar = keyName[keyName.Length - 1];
		if (!char.IsDigit(lastChar))
			return;

		// 2. Convert key digit to a 0-based hotbar index, mapping '0' to slot 10 (index 9)
		int keyNumber = lastChar - '0';
		if (keyNumber == 0)
			keyNumber = HotbarSlotCount;

		int targetIndex = keyNumber - 1;

		// 3. Apply the slot selection if within both hotbar and inventory bounds
		if (targetIndex >= 0 && targetIndex < HotbarSlotCount && targetIndex < ItemStoragePlayer.Instance.StorageCapacity)
			ItemStoragePlayer.Instance.ChangeActiveSlot(targetIndex);
	}
}
