using TMPro;
using UnityEngine;
using UnityEngine.UI;
/// <summary>
/// Manages shop UI population and item purchases using <see cref="GoldManager"/> and <see cref="ItemStoragePlayer"/>.
/// </summary>
public class ShopManager : MonoBehaviour
{
	[Header("References")]
	[SerializeField] private GameObject shopMainPanel;
	[SerializeField] private GameObject shopItemPanel;
	[SerializeField] private GameObject shopItemPrefab;

	public static ShopManager Instance { get; private set; }

	#region PUBLIC_API

	/// <summary>
	/// Populates the shop menu with <paramref name="shopList"/> and requests the UI manager to open it.
	/// </summary>
	public void SetupShop(ItemDataSo[] shopList)
	{
		if (shopList == null || shopList.Length == 0)
			return;

		CreateShopItems(shopList);

		if (shopMainPanel != null)
			EventBus.RequestOpenMenu(shopMainPanel);
	}

	#endregion

	#region UNITY_LIFECYCLE

	private void Awake()
	{
		if (Instance != null && Instance != this)
		{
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

	#endregion

	#region SHOP_HELPERS

	private void CreateShopItems(ItemDataSo[] shopList)
	{
		if (shopItemPanel == null || shopItemPrefab == null)
			return;

		// 1. Clear previously spawned shop entry buttons
		for (int i = shopItemPanel.transform.childCount - 1; i >= 0; i--)
			Destroy(shopItemPanel.transform.GetChild(i).gameObject);

		// 2. Spawn and bind a UI entry for each valid shop item
		foreach (ItemDataSo shopItemData in shopList)
		{
			if (shopItemData == null)
				continue;

			GameObject shopItem = Instantiate(shopItemPrefab, shopItemPanel.transform);

			Transform iconTransform = shopItem.transform.Find("Item Icon");
			if (iconTransform != null && iconTransform.TryGetComponent(out Image iconComponent))
				iconComponent.sprite = shopItemData.PrimaryIcon;

			Transform nameTransform = shopItem.transform.Find("Item Name");
			if (nameTransform != null && nameTransform.TryGetComponent(out TextMeshProUGUI nameComponent))
				nameComponent.text = shopItemData.ItemName;

			if (shopItem.TryGetComponent(out Button buttonComponent))
			{
				ItemDataSo itemToBuy = shopItemData;
				buttonComponent.onClick.AddListener(() => TryPurchaseItem(itemToBuy));
			}
		}
	}

	private void TryPurchaseItem(ItemDataSo itemData)
	{
		if (itemData == null || ItemStoragePlayer.Instance == null || GoldManager.Instance == null)
			return;

		// 1. Verify the player can afford the item's Value
		int cost = itemData.ItemValue;
		if (!GoldManager.Instance.CanAfford(cost))
			return;

		// 2. Verify inventory capacity before mutating gold or inventory state
		if (!ItemStoragePlayer.Instance.CanAddItems(itemData, 1))
			return;

		// 3. Add the item to inventory and deduct gold only if the add succeeds
		ItemInstance newPurchase = new ItemInstance(itemData, 1);
		if (ItemStoragePlayer.Instance.AddItems(newPurchase))
			GoldManager.Instance.TrySpendGold(cost);
	}

	#endregion
}
