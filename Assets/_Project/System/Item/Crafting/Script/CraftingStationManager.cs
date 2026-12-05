using UnityEngine;
/// <summary>
/// Handles crafting of crafting recipes and delivering crafted items to the player.
/// </summary>
public class CraftingStationManager : MonoBehaviour
{
	public static CraftingStationManager Instance { get; private set; }

	#region PUBLIC_API

	/// <summary>
	/// Checks whether the player's inventory contains enough ingredients for the given recipe.
	/// </summary>
	public bool HasResources(ItemPropertyCraftingRecipe recipe)
	{
		// 1. Loop through all required resources in the recipe
		foreach (ItemPropertyCraftingRecipe.ResourceRequirement requiredResource in recipe.RequiredResourcesList)
		{
			int totalFound = 0;

			// 2. Count matching items across all player inventory slots
			for (int i = 0; i < ItemStoragePlayer.Instance.StorageCapacity; i++)
			{
				ItemInstance item = ItemStoragePlayer.Instance.GetItem(i);
				if (item != null && item.DataSo == requiredResource.ItemDataSo)
					totalFound += item.stackSize;
			}

			// 3. Fail early if any required ingredient is short
			if (totalFound < requiredResource.Amount)
				return false;
		}

		return true;
	}

	#endregion

	#region EVENT_HANDLERS

	private void HandleCraftItemRequest(ItemDataSo itemToCraft)
	{
		// 1. Verify the item defines a crafting recipe property
		if (!itemToCraft.TryGetProperty(out ItemPropertyCraftingRecipe recipe))
		{
			Debug.LogWarning($"CraftingStationManager: No Crafting Recipe found for {itemToCraft.ItemName}. Cannot craft.");
			return;
		}

		// 2. Verify required ingredients exist in player inventory
		if (!HasResources(recipe))
		{
			Debug.Log($"CraftingStationManager: Not enough resources to craft {itemToCraft.ItemName}.");
			return;
		}

		// 3. Consume ingredients and deliver the crafted item
		ConsumeResources(recipe);
		GiveCraftedItem(itemToCraft);
		Debug.Log($"CraftingStationManager: Crafted {itemToCraft.ItemName}!");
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

	private void OnEnable() => EventBus.OnCraftItemRequested += HandleCraftItemRequest;

	private void OnDisable() => EventBus.OnCraftItemRequested -= HandleCraftItemRequest;

	#endregion

	#region CRAFTING_HELPERS

	private void ConsumeResources(ItemPropertyCraftingRecipe recipe)
	{
		// 1. Loop through each required ingredient
		foreach (ItemPropertyCraftingRecipe.ResourceRequirement requiredResource in recipe.RequiredResourcesList)
		{
			int amountLeftToConsume = requiredResource.Amount;

			// 2. Drain matching stacks across player inventory slots until requirement is met
			for (int i = 0; i < ItemStoragePlayer.Instance.StorageCapacity; i++)
			{
				ItemInstance item = ItemStoragePlayer.Instance.GetItem(i);
				if (item == null || item.DataSo != requiredResource.ItemDataSo)
					continue;

				if (item.stackSize > amountLeftToConsume)
				{
					item.stackSize -= amountLeftToConsume;
					amountLeftToConsume = 0;
					ItemStoragePlayer.Instance.SetItem(i, item);
					break;
				} else
				{
					amountLeftToConsume -= item.stackSize;
					ItemStoragePlayer.Instance.SetItem(i, null);
				}

				if (amountLeftToConsume <= 0)
					break;
			}
		}
	}

	private static void GiveCraftedItem(ItemDataSo itemToCraft)
	{
		// 1. Create the crafted item instance and attempt to add it to player inventory
		ItemInstance craftedItem = new ItemInstance(itemToCraft, 1);
		bool isAdded = ItemStoragePlayer.Instance.AddItems(craftedItem);

		if (isAdded)
			return;

		// 2. Resolve drop position near the player when inventory is full
		Debug.Log($"CraftingStationManager: Inventory is full. Dropping crafted item {craftedItem.DataSo.ItemName}.");
		GameObject player = GameObject.FindGameObjectWithTag("Player");
		Vector3 dropPosition = player != null ? player.transform.position : Vector3.zero;

		// 3. Instantiate world item and bind the crafted instance data
		GameObject itemToSpawn = itemToCraft.ItemObject != null
			? itemToCraft.ItemObject
			: ItemStoragePlayer.Instance.DefaultItemObjectPrefab;
		GameObject droppedItem = Instantiate(itemToSpawn, dropPosition, Quaternion.identity);

		if (droppedItem.TryGetComponent(out ItemObject itemObject))
			itemObject.SetItemObject(craftedItem, dropPosition);
	}

	#endregion
}
