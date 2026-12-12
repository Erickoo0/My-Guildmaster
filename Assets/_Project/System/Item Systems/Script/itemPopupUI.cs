using TMPro;
using UnityEngine;
using UnityEngine.UI;
/// <summary>
/// Displays a temporary UI toast notification for a newly acquired item.
/// </summary>
public class ItemPopup : MonoBehaviour
{
	[Header("References")]
	public Image itemIconDisplay;
	public TextMeshProUGUI itemName;
	public TextMeshProUGUI itemStackSize;

	[Header("Settings")]
	[SerializeField] private float lifetime = 3f;

	[Header("Runtime Data")]
	public ItemInstance itemInstance;

	private void Update()
	{
		if (itemIconDisplay == null || itemInstance?.DataSo == null || !itemInstance.DataSo.IsAnimated)
			return;

		itemIconDisplay.sprite = GlobalHelper.GetAnimatedSprite(itemInstance.DataSo);
	}

	/// <summary>
	/// Populates the popup UI from <paramref name="newItem"/> and schedules its destruction.
	/// </summary>
	public void SetPopUp(ItemInstance newItem)
	{
		if (newItem?.DataSo == null)
		{
			Destroy(gameObject);
			return;
		}

		// 1. Store item reference and populate visible UI elements
		itemInstance = newItem;

		if (itemName != null)
			itemName.text = itemInstance.DataSo.ItemName;

		if (itemIconDisplay != null)
			itemIconDisplay.sprite = itemInstance.DataSo.PrimaryIcon;

		if (itemStackSize != null)
			itemStackSize.text = itemInstance.stackSize.ToString();

		// 2. Automatically destroy the notification after its lifetime expires
		Destroy(gameObject, lifetime);
	}
}
