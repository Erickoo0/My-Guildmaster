using System;
using UnityEngine;
/// <summary>
/// Manages the global player inventory, including item stacking, swapping, dropping, hotbar selection, and persistence.
/// </summary>
public class ItemStoragePlayer : MonoBehaviour, ISaveable, IItemStorage
{

	[Header("References")]
	public GameObject DefaultItemObjectPrefab;
	public ItemDatabase ItemDatabase;

	[Header("Inventory Settings")]
	[SerializeField] private int _inventorySize = 20;

	private ItemInstance[] _inventoryItemsList;

	public static ItemStoragePlayer Instance { get; private set; }
	public int ActiveSlotIndex { get; private set; }
	public event Action<int> OnSlotUpdated;
	public int StorageCapacity => _inventoryItemsList != null ? _inventoryItemsList.Length : Mathf.Max(1, _inventorySize);
	public bool CanDropToWorld => true;
	public int LoadPriority => 20;
	public event Action<ItemInstance> OnItemAddedToInventory;
	public event Action<int> OnActiveSlotIndexChanged;

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void ResetStatics()
	{
		Instance = null;
	}

	#region HELPERS

	private void SetupInventory()
	{
		_inventorySize = Mathf.Max(1, _inventorySize);
		_inventoryItemsList = new ItemInstance[_inventorySize];
		ActiveSlotIndex = 0;

		OnActiveSlotIndexChanged?.Invoke(ActiveSlotIndex);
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

		if (ItemDatabase != null)
			ItemDatabase.Initialize();

		SetupInventory();
	}

	private void OnDestroy()
	{
		if (Instance == this)
			Instance = null;
	}

	#endregion

	#region IITEM_STORAGE

	/// <summary>
	/// Retrieves the <see cref="ItemInstance"/> at the specified inventory slot Index.
	/// </summary>
	public ItemInstance GetItem(int index)
	{
		if (_inventoryItemsList == null || index < 0 || index >= _inventoryItemsList.Length)
			return null;

		return _inventoryItemsList[index];
	}

	/// <summary>
	/// Assigns an <see cref="ItemInstance"/> to the specified inventory slot.
	/// </summary>
	public void SetItem(int index, ItemInstance item)
	{
		if (_inventoryItemsList == null || index < 0 || index >= _inventoryItemsList.Length)
			return;

		_inventoryItemsList[index] = item;
		OnSlotUpdated?.Invoke(index);
	}

	/// <summary>
	/// Swaps the items stored at <paramref name="indexA"/> and <paramref name="indexB"/>.
	/// </summary>
	public void SwapItems(int indexA, int indexB)
	{
		if (_inventoryItemsList == null)
			return;

		if (indexA < 0 || indexA >= _inventoryItemsList.Length || indexB < 0 || indexB >= _inventoryItemsList.Length)
			return;

		(_inventoryItemsList[indexA], _inventoryItemsList[indexB]) = (_inventoryItemsList[indexB], _inventoryItemsList[indexA]);

		OnSlotUpdated?.Invoke(indexA);
		OnSlotUpdated?.Invoke(indexB);
	}

	/// <summary>
	/// Notifies listeners to refresh the specified inventory slot.
	/// </summary>
	public void RefreshSlot(int index)
	{
		if (_inventoryItemsList == null || index < 0 || index >= _inventoryItemsList.Length)
			return;

		OnSlotUpdated?.Invoke(index);
	}

	/// <summary>
	/// Drops the item from the specified inventory slot into the game world at <paramref name="spawnPosition"/>.
	/// </summary>
	public void DropItems(int index, Vector3 spawnPosition)
	{
		if (_inventoryItemsList == null || index < 0 || index >= _inventoryItemsList.Length)
			return;

		ItemInstance itemToDrop = _inventoryItemsList[index];
		if (itemToDrop?.DataSo == null)
			return;

		// 1. Resolve the world prefab for the item
		GameObject itemPrefab = itemToDrop.DataSo.ItemObject != null ? itemToDrop.DataSo.ItemObject : DefaultItemObjectPrefab;
		if (itemPrefab == null)
		{
			Debug.LogWarning($"[ItemStoragePlayer] Cannot drop '{itemToDrop.DataSo.ItemName}': no ItemObject or DefaultItemObjectPrefab assigned.");
			return;
		}

		// 2. Spawn the world pickup and transfer the item data
		GameObject droppedItem = Instantiate(itemPrefab, spawnPosition, Quaternion.identity);
		if (droppedItem.TryGetComponent(out ItemObject itemObject))
			itemObject.SetItemObject(itemToDrop);

		// 3. Clear the slot and notify UI listeners
		_inventoryItemsList[index] = null;
		OnSlotUpdated?.Invoke(index);
	}

	#endregion

	#region INVENTORY_OPERATIONS

	/// <summary>
	/// Returns true if the inventory has enough stackable and/or empty slot space to hold <paramref name="amount"/> of <paramref name="dataSo"/>.
	/// </summary>
	public bool CanAddItems(ItemDataSo dataSo, int amount = 1)
	{
		if (dataSo == null || amount <= 0 || _inventoryItemsList == null)
			return false;

		int remaining = amount;
		int maxStack = dataSo.IsStackable ? Mathf.Max(1, dataSo.MaxStackSize) : 1;

		// 1. Count available space in existing matching stacks
		if (dataSo.IsStackable)
		{
			for (int i = 0; i < _inventoryItemsList.Length && remaining > 0; i++)
			{
				ItemInstance slot = _inventoryItemsList[i];
				if (slot == null || slot.DataSo != dataSo)
					continue;

				int spaceLeft = maxStack - slot.stackSize;
				if (spaceLeft > 0)
					remaining -= spaceLeft;
			}
		}

		// 2. Count available capacity across empty slots
		for (int i = 0; i < _inventoryItemsList.Length && remaining > 0; i++)
		{
			if (_inventoryItemsList[i] == null)
				remaining -= maxStack;
		}

		return remaining <= 0;
	}

	/// <summary>
	/// Adds as much of <paramref name="item"/> as fits into matching stacks and empty slots.
	/// Returns true if the entire stack was added; if only partially added, <paramref name="item"/> retains the remaining count.
	/// </summary>
	public bool AddItems(ItemInstance item)
	{
		if (item?.DataSo == null || item.stackSize <= 0 || _inventoryItemsList == null)
			return false;

		int remaining = item.stackSize;
		int totalAdded = 0;
		int maxStack = item.DataSo.IsStackable ? Mathf.Max(1, item.DataSo.MaxStackSize) : 1;

		// 1. Fill existing matching stacks first when the item is stackable
		if (item.DataSo.IsStackable)
		{
			for (int i = 0; i < _inventoryItemsList.Length && remaining > 0; i++)
			{
				ItemInstance slot = _inventoryItemsList[i];
				if (slot == null || slot.DataSo != item.DataSo)
					continue;

				int spaceLeft = maxStack - slot.stackSize;
				if (spaceLeft <= 0)
					continue;

				int amountToAdd = Mathf.Min(remaining, spaceLeft);
				slot.stackSize += amountToAdd;
				remaining -= amountToAdd;
				totalAdded += amountToAdd;

				OnSlotUpdated?.Invoke(i);
			}
		}

		// 2. Place any remaining items into empty slots, splitting stacks that exceed MaxStackSize
		for (int i = 0; i < _inventoryItemsList.Length && remaining > 0; i++)
		{
			if (_inventoryItemsList[i] != null)
				continue;

			int amountToPlace = Mathf.Min(remaining, maxStack);
			_inventoryItemsList[i] = new ItemInstance(item.DataSo, amountToPlace);
			remaining -= amountToPlace;
			totalAdded += amountToPlace;

			OnSlotUpdated?.Invoke(i);
		}

		// 3. Emit pickup popup and quest objective updates for the total amount actually added
		if (totalAdded > 0)
		{
			OnItemAddedToInventory?.Invoke(new ItemInstance(item.DataSo, totalAdded));
			EventBus.RequestUpdateQuestObjective(item.DataSo.ItemID, totalAdded);
		}

		if (remaining <= 0)
			return true;

		// Keep the uncollected remainder on the caller's instance so world pickups don't lose items
		item.stackSize = remaining;
		Debug.Log("[ItemStoragePlayer] Inventory is full.");
		return false;
	}

	/// <summary>
	/// Removes one item from the stack at <paramref name="index"/>, clearing the slot when empty.
	/// </summary>
	public void RemoveItems(int index)
	{
		if (_inventoryItemsList == null || index < 0 || index >= _inventoryItemsList.Length)
			return;

		ItemInstance item = _inventoryItemsList[index];
		if (item == null)
			return;

		item.stackSize--;
		if (item.stackSize <= 0)
			_inventoryItemsList[index] = null;

		OnSlotUpdated?.Invoke(index);
	}

	/// <summary>
	/// Updates the active hotbar slot Index and notifies listeners.
	/// </summary>
	public void ChangeActiveSlot(int index)
	{
		if (_inventoryItemsList == null || index < 0 || index >= _inventoryItemsList.Length)
			return;

		ActiveSlotIndex = index;
		OnActiveSlotIndexChanged?.Invoke(index);
	}

	/// <summary>
	/// Returns the total stacked quantity of <paramref name="itemData"/> currently held across all inventory slots.
	/// </summary>
	public int GetItemCount(ItemDataSo itemData)
	{
		if (_inventoryItemsList == null || itemData == null)
			return 0;

		int totalCount = 0;
		for (int i = 0; i < _inventoryItemsList.Length; i++)
		{
			ItemInstance slot = _inventoryItemsList[i];
			if (slot != null && slot.DataSo == itemData && slot.stackSize > 0)
				totalCount += slot.stackSize;
		}

		return totalCount;
	}

	#endregion

	#region SAVE_LOAD

	/// <summary>
	/// Serializes all occupied inventory slots into <paramref name="saveData"/>.
	/// </summary>
	public void PopulateSaveData(SaveData saveData)
	{
		if (saveData == null || _inventoryItemsList == null)
			return;

		// 1. Serialize all occupied slots with valid item data
		saveData.SavedSlotList.Clear();
		for (int i = 0; i < _inventoryItemsList.Length; i++)
		{
			ItemInstance slot = _inventoryItemsList[i];
			if (slot?.DataSo != null && slot.stackSize > 0)
			{
				saveData.SavedSlotList.Add(new SavedSlot
				{
					Index = i,
					ItemID = slot.DataSo.ItemID,
					ItemStackSize = slot.stackSize
				});
			}
		}

		// 2. Store the active hotbar slot index
		saveData.PlayerActiveSlotIndex = ActiveSlotIndex;
	}

	/// <summary>
	/// Rebuilds inventory slots from <paramref name="saveData"/> and notifies UI listeners.
	/// </summary>
	public void LoadFromSaveData(SaveData saveData)
	{
		if (saveData == null)
			return;

		// 1. Reset current inventory slots
		SetupInventory();

		// 2. Rebuild ItemInstances from saved slot entries
		if (saveData.SavedSlotList != null && ItemDatabase != null)
		{
			foreach (SavedSlot savedSlot in saveData.SavedSlotList)
			{
				if (savedSlot.Index < 0 || savedSlot.Index >= _inventoryItemsList.Length || savedSlot.ItemStackSize <= 0)
					continue;

				ItemDataSo itemDataSo = ItemDatabase.GetItem(savedSlot.ItemID);
				if (itemDataSo == null)
				{
					Debug.LogWarning($"[ItemStoragePlayer] Could not find item with ID '{savedSlot.ItemID}' in database.");
					continue;
				}

				_inventoryItemsList[savedSlot.Index] = new ItemInstance(itemDataSo, savedSlot.ItemStackSize);
			}
		}

		// 3. Notify UI listeners to refresh all slots
		for (int i = 0; i < _inventoryItemsList.Length; i++)
			OnSlotUpdated?.Invoke(i);

		// 4. Restore active slot Index
		int clampedSlotIndex = Mathf.Clamp(saveData.PlayerActiveSlotIndex, 0, _inventoryItemsList.Length - 1);
		ChangeActiveSlot(clampedSlotIndex);
	}

	#endregion
}
