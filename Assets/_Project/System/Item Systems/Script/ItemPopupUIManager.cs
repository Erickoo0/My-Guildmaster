using UnityEngine;
/// <summary>
/// Listens for items added to the player's inventory and spawns <see cref="ItemPopup"/> notifications.
/// </summary>
public class ItemPopupManager : MonoBehaviour
{
	[Header("Visual References")]
	public GameObject itemPopupUI;
	public Transform popupParent;

	private void Start()
	{
		if (ItemStoragePlayer.Instance != null)
			ItemStoragePlayer.Instance.OnItemAddedToInventory += HandleItemAddedToInventory;
	}

	private void OnDestroy()
	{
		if (ItemStoragePlayer.Instance != null)
			ItemStoragePlayer.Instance.OnItemAddedToInventory -= HandleItemAddedToInventory;
	}

	private void HandleItemAddedToInventory(ItemInstance itemInstance)
	{
		if (itemInstance?.DataSo == null || itemPopupUI == null)
			return;

		GameObject newPopup = Instantiate(itemPopupUI, popupParent);
		if (newPopup.TryGetComponent(out ItemPopup popup))
			popup.SetPopUp(itemInstance);
	}
}
