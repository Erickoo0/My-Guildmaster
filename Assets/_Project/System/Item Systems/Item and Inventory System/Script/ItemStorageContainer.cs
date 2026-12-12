using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Random = UnityEngine.Random;

/// <summary>
/// Represents an interactable and optionally destructible world storage container.
/// Holds slot-based items, broadcasts slot updates,
/// and persists opened state and contents to <see cref="ISaveable"/>.
/// </summary>
[RequireComponent(typeof(UniqueIdentifier))]
public class ItemStorageContainer : MonoBehaviour, IInteractable, ISaveable, IItemStorage
{

	[Header("References")]
	[SerializeField] private Sprite _containerOpenedSprite;

	[Header("Interaction Settings")]
	[SerializeField] private bool _interactable = true;

	[Header("Storage Settings")]
	[SerializeField] private List<ItemDrop> _defaultItemsList = new List<ItemDrop>();
	[SerializeField] private int _storageSize = 10;

	[Header("Drop Settings")]
	[SerializeField] private float _spreadRadius = 1.5f;
	private Sprite _containerClosedSprite;
	private bool _hasModifiedState;

	private Health _health;
	private SpriteRenderer _spriteRenderer;
	private ItemInstance[] _storedItemsList;
	private UniqueIdentifier _uniqueID;

	public bool IsOpened { get; private set; }
	public event Action<int> OnSlotUpdated;
	public int StorageCapacity => _storedItemsList != null ? _storedItemsList.Length : Mathf.Max(0, _storageSize);
	public bool CanDropToWorld => false;
	public int LoadPriority => 30;

	/// <summary>
	/// Configurable default item entry for container loot setup in the Inspector.
	/// </summary>
	[Serializable]
	public struct ItemDrop
	{
		public ItemDataSo itemDataSo;
		public int dropAmount;
	}

	#region UNITY_LIFECYCLE

	private void Awake()
	{
		_health = GetComponent<Health>();
		_spriteRenderer = GetComponent<SpriteRenderer>();
		_uniqueID = GetComponent<UniqueIdentifier>();
		if (_spriteRenderer != null)
			_containerClosedSprite = _spriteRenderer.sprite;

		Setup();
	}

	private void OnEnable()
	{
		if (_health != null)
			_health.OnDeath += BreakContainer;
	}

	private void OnDisable()
	{
		if (_health != null)
			_health.OnDeath -= BreakContainer;
	}

	#endregion

	#region INTERACTION

	public bool CanInteract() => _interactable;

	/// <summary>
	/// Opens the container UI when the player interacts with it.
	/// </summary>
	public void Interact(ControllerPlayer controllerPlayer = null)
	{
		if (!CanInteract())
			return;

		if (!IsOpened)
			SetOpenedVisuals(true);

		_hasModifiedState = true;
		EventBus.RequestOpenStorage(this);
	}

	#endregion

	#region IITEM_STORAGE

	/// <summary>
	/// Retrieves the <see cref="ItemInstance"/> at the specified storage slot Index.
	/// </summary>
	public ItemInstance GetItem(int index)
	{
		if (_storedItemsList == null || index < 0 || index >= _storedItemsList.Length)
			return null;

		return _storedItemsList[index];
	}

	/// <summary>
	/// Sets an <see cref="ItemInstance"/> in the specified storage slot.
	/// </summary>
	public void SetItem(int index, ItemInstance item)
	{
		if (_storedItemsList == null || index < 0 || index >= _storedItemsList.Length)
			return;

		_storedItemsList[index] = item;
		_hasModifiedState = true;
		RefreshSlot(index);
	}

	/// <summary>
	/// Swaps the items stored at <paramref name="indexA"/> and <paramref name="indexB"/>.
	/// </summary>
	public void SwapItems(int indexA, int indexB)
	{
		if (_storedItemsList == null)
			return;

		if (indexA < 0 || indexA >= _storedItemsList.Length || indexB < 0 || indexB >= _storedItemsList.Length)
			return;

		(_storedItemsList[indexA], _storedItemsList[indexB]) = (_storedItemsList[indexB], _storedItemsList[indexA]);
		_hasModifiedState = true;
		RefreshSlot(indexA);
		RefreshSlot(indexB);
	}

	/// <summary>
	/// Drops an item from the specified slot into the world when <see cref="CanDropToWorld"/> permits it.
	/// </summary>
	public void DropItems(int index, Vector3 spawnPosition)
	{
		// 1. Validate drop permission, slot Index, and item data
		if (!CanDropToWorld || _storedItemsList == null || index < 0 || index >= _storedItemsList.Length)
			return;

		ItemInstance itemToDrop = _storedItemsList[index];
		if (itemToDrop?.DataSo == null)
			return;

		// 2. Resolve world pickup prefab
		GameObject defaultPrefab = ItemStoragePlayer.Instance != null ? ItemStoragePlayer.Instance.DefaultItemObjectPrefab : null;
		GameObject prefabToSpawn = itemToDrop.DataSo.ItemObject != null ? itemToDrop.DataSo.ItemObject : defaultPrefab;
		if (prefabToSpawn == null)
			return;

		// 3. Instantiate world item, clear slot, and notify listeners
		GameObject droppedItem = Instantiate(prefabToSpawn, spawnPosition, Quaternion.identity);
		if (droppedItem.TryGetComponent(out ItemObject itemObject))
			itemObject.SetItemObject(itemToDrop);

		_storedItemsList[index] = null;
		_hasModifiedState = true;
		RefreshSlot(index);
	}

	/// <summary>
	/// Notifies listeners to refresh the slot at <paramref name="index"/>.
	/// </summary>
	public void RefreshSlot(int index) => OnSlotUpdated?.Invoke(index);

	#endregion

	#region SAVE_LOAD

	/// <summary>
	/// Stores the container's opened state and slot contents in <paramref name="saveData"/> if modified.
	/// </summary>
	public void PopulateSaveData(SaveData saveData)
	{
		if (saveData == null)
			return;

		// 1. Skip untouched containers so designer edits to default prefabs do not get overwritten
		if (!IsOpened && !_hasModifiedState)
			return;

		string id = GetID();
		if (string.IsNullOrEmpty(id))
			return;

		// 2. Serialize all non-empty slots in this container
		List<SavedSlot> serializedSlots = new List<SavedSlot>();
		if (_storedItemsList != null)
		{
			for (int i = 0; i < _storedItemsList.Length; i++)
			{
				ItemInstance item = _storedItemsList[i];
				if (item == null || item.DataSo == null || item.stackSize <= 0 || string.IsNullOrEmpty(item.DataSo.ItemID))
					continue;

				serializedSlots.Add(new SavedSlot
				{
					Index = i,
					ItemID = item.DataSo.ItemID,
					ItemStackSize = item.stackSize
				});
			}
		}

		// 3. Append this container's snapshot to save data
		saveData.SavedContainersList.Add(new SavedContainer
		{
			ContainerID = id,
			IsOpened = IsOpened,
			StoredItems = serializedSlots
		});
	}

	/// <summary>
	/// Restores the container's broken state, opened visuals, and stored slot contents from <paramref name="saveData"/>.
	/// </summary>
	public void LoadFromSaveData(SaveData saveData)
	{
		if (saveData == null)
			return;

		string id = GetID();
		if (string.IsNullOrEmpty(id))
			return;

		// 1. If this destructible container was previously broken, remove it silently
		if (saveData.BrokenContainersIDList != null && saveData.BrokenContainersIDList.Contains(id))
		{
			Destroy(gameObject);
			return;
		}

		// 2. Look up saved state for this container ID, resetting to defaults if untouched
		int savedIndex = saveData.SavedContainersList != null
			? saveData.SavedContainersList.FindIndex(c => c.ContainerID == id)
			: -1;
		if (savedIndex < 0)
		{
			ResetToDefaultState();
			return;
		}

		SavedContainer savedContainer = saveData.SavedContainersList[savedIndex];

		// 3. Apply saved opened state and clear default items before restoring saved slots
		_hasModifiedState = true;
		SetOpenedVisuals(savedContainer.IsOpened);
		ClearStoredItems();

		if (savedContainer.StoredItems == null || savedContainer.StoredItems.Count == 0)
			return;

		// 4. Reconstruct each saved ItemInstance
		ItemDatabase itemDatabase = ItemStoragePlayer.Instance != null ? ItemStoragePlayer.Instance.ItemDatabase : null;
		if (itemDatabase == null)
		{
			Debug.LogWarning("[ItemStorageContainer] Cannot restore container items: ItemDatabase not available.");
			return;
		}

		foreach (SavedSlot savedSlot in savedContainer.StoredItems)
		{
			if (savedSlot.Index < 0 || savedSlot.Index >= _storedItemsList.Length)
				continue;

			if (string.IsNullOrEmpty(savedSlot.ItemID) || savedSlot.ItemStackSize <= 0)
				continue;

			ItemDataSo itemData = itemDatabase.GetItem(savedSlot.ItemID);
			if (itemData == null)
				continue;

			int clampedStackSize = Mathf.Clamp(savedSlot.ItemStackSize, 1, Mathf.Max(1, itemData.MaxStackSize));
			_storedItemsList[savedSlot.Index] = new ItemInstance(itemData, clampedStackSize);
			RefreshSlot(savedSlot.Index);
		}
	}

	#endregion

	#region DESTRUCTION_AND_LOOT

	/// <summary>
	/// Called when the container's health reaches zero, spilling all contained items into the world.
	/// </summary>
	public void BreakContainer()
	{
		// 1. Record broken ID before Health destroys this GameObject so the crate stays broken on reload
		string id = GetID();
		if (SaveManager.Instance != null && !string.IsNullOrEmpty(id))
			SaveManager.Instance.RecordBrokenContainer(id);

		// 2. Update visuals and drop all remaining items
		if (!IsOpened)
			SetOpenedVisuals(true);

		_hasModifiedState = true;
		DropAllItems();
	}

	/// <summary>
	/// Calculates a landing world Position around the container for a dropped item at <paramref name="angleDegrees"/>.
	/// </summary>
	public Vector3 CalculateDropPosition(float angleDegrees)
	{
		// 1. Convert angle to a 2D direction vector
		float angleRad = angleDegrees*Mathf.Deg2Rad;
		Vector2 direction = new Vector2(Mathf.Cos(angleRad), Mathf.Sin(angleRad));

		// 2. Use square-root distribution so drops spread uniformly across the circle area
		float randomValue = Mathf.Sqrt(Random.value);
		float distance = Mathf.Lerp(0.5f, _spreadRadius, randomValue);

		// 3. Offset Y slightly downward to align visually in 2D top-down perspective
		return transform.position + new Vector3(direction.x*distance, (direction.y*distance) - 0.5f, 0f);
	}

	#endregion

	#region PRIVATE_HELPERS

	private void Setup()
	{
		int defaultCount = _defaultItemsList != null ? _defaultItemsList.Count : 0;
		int slotCount = Mathf.Max(defaultCount, Mathf.Max(0, _storageSize));

		_storedItemsList = new ItemInstance[slotCount];

		if (_defaultItemsList == null)
			return;

		for (int i = 0; i < _defaultItemsList.Count; i++)
		{
			if (_defaultItemsList[i].itemDataSo == null || _defaultItemsList[i].dropAmount <= 0)
				continue;

			_storedItemsList[i] = new ItemInstance(_defaultItemsList[i].itemDataSo, _defaultItemsList[i].dropAmount);
		}
	}

	private void ResetToDefaultState()
	{
		_hasModifiedState = false;
		SetOpenedVisuals(false);
		Setup();

		for (int i = 0; i < _storedItemsList.Length; i++)
			RefreshSlot(i);
	}

	private void SetOpenedVisuals(bool opened)
	{
		IsOpened = opened;

		if (_spriteRenderer == null)
			_spriteRenderer = GetComponent<SpriteRenderer>();

		if (_spriteRenderer == null)
			return;

		if (opened && _containerOpenedSprite != null)
			_spriteRenderer.sprite = _containerOpenedSprite;
		else if (!opened && _containerClosedSprite != null)
			_spriteRenderer.sprite = _containerClosedSprite;
	}

	private void ClearStoredItems()
	{
		if (_storedItemsList == null)
			return;

		for (int i = 0; i < _storedItemsList.Length; i++)
		{
			_storedItemsList[i] = null;
			RefreshSlot(i);
		}
	}

	private void DropAllItems()
	{
		if (_storedItemsList == null)
			return;

		// 1. Collect all valid item stacks currently in the container
		List<ItemInstance> validDrops = _storedItemsList.Where(d => d?.DataSo != null && d.stackSize > 0).ToList();
		if (validDrops.Count == 0)
			return;

		// 2. Distribute drops evenly around a circle with small randomized jitter
		float angleStep = 360f/validDrops.Count;
		float currentAngle = Random.Range(0f, 360f);

		foreach (ItemInstance drop in validDrops)
		{
			float angleOffset = Random.Range(-angleStep*0.4f, angleStep*0.4f);
			SpawnItem(drop, currentAngle + angleOffset);
			currentAngle += angleStep;
		}

		// 3. Clear all container slots and notify listeners
		ClearStoredItems();
	}

	private void SpawnItem(ItemInstance drop, float angle)
	{
		if (drop?.DataSo == null)
			return;

		// 1. Resolve the item prefab or fallback to the player storage default pickup prefab
		GameObject defaultPrefab = ItemStoragePlayer.Instance != null ? ItemStoragePlayer.Instance.DefaultItemObjectPrefab : null;
		GameObject prefabToSpawn = drop.DataSo.ItemObject != null ? drop.DataSo.ItemObject : defaultPrefab;
		if (prefabToSpawn == null)
			return;

		// 2. Spawn the pickup and launch it toward the calculated landing Position
		Vector3 targetPosition = CalculateDropPosition(angle);
		GameObject droppedItem = Instantiate(prefabToSpawn, transform.position, Quaternion.identity);

		if (droppedItem.TryGetComponent(out ItemObject itemObject))
		{
			ItemInstance instance = new ItemInstance(drop.DataSo, drop.stackSize);
			itemObject.SetItemObject(instance, targetPosition);
		}
	}

	private string GetID()
	{
		if (_uniqueID == null)
			_uniqueID = GetComponent<UniqueIdentifier>();

		return _uniqueID != null ? _uniqueID.ID : string.Empty;
	}

	#endregion
}
