using UnityEngine;
/// <summary>
/// Manages the held visual representation and activation of the player's currently selected hotbar item.
/// Attached directly to the player GameObject.
/// </summary>
public class PlayerEquipmentManager : MonoBehaviour
{
	[Header("References")]
	[SerializeField] private Transform parentTransform;

	private GameObject _currentActiveItem;
	private int _currentActiveSlotIndex;

	public static PlayerEquipmentManager Instance { get; private set; }

	#region ITEM_USAGE

	/// <summary>
	/// Attempts to use the item in the player's currently selected hotbar slot, consuming it only if <see cref="ItemDataSo.IsConsumable"/> is true.
	/// </summary>
	public void TryUseActiveItem()
	{
		if (_currentActiveSlotIndex < 0 || ItemStoragePlayer.Instance == null)
			return;

		// 1. Retrieve the currently selected item
		ItemInstance activeItem = ItemStoragePlayer.Instance.GetItem(_currentActiveSlotIndex);
		if (activeItem?.DataSo == null)
			return;

		// 2. Ensure the item supports direct usage
		if (!activeItem.DataSo.IsUsable)
			return;

		// 3. Execute the item's effects on the player and consume it if flagged as consumable
		bool isUsed = activeItem.DataSo.Use(activeItem, gameObject);
		if (isUsed && activeItem.DataSo.IsConsumable)
			ItemStoragePlayer.Instance.RemoveItems(_currentActiveSlotIndex);
	}

	#endregion

	#region UNITY_LIFECYCLE

	private void Awake()
	{
		if (Instance != null && Instance != this)
		{
			Debug.LogWarning("[PlayerEquipmentManager] Multiple PlayerEquipmentManager instances detected. Destroying duplicate.");
			Destroy(gameObject);
			return;
		}

		Instance = this;
	}

	private void Start()
	{
		if (ItemStoragePlayer.Instance == null)
			return;

		// 1. Subscribe to player hotbar selection and slot mutation events
		ItemStoragePlayer.Instance.OnActiveSlotIndexChanged += HandleActiveSlotIndexChanged;
		ItemStoragePlayer.Instance.OnSlotUpdated += HandleSlotUpdated;

		// 2. Sync the initial held visual for the starting slot
		SetActiveSlotIndex(_currentActiveSlotIndex);
	}

	private void OnDestroy()
	{
		if (Instance == this)
			Instance = null;

		if (ItemStoragePlayer.Instance != null)
		{
			ItemStoragePlayer.Instance.OnActiveSlotIndexChanged -= HandleActiveSlotIndexChanged;
			ItemStoragePlayer.Instance.OnSlotUpdated -= HandleSlotUpdated;
		}
	}

	#endregion

	#region EVENT_HANDLERS_AND_HELPERS

	private void HandleActiveSlotIndexChanged(int index) => SetActiveSlotIndex(index);

	private void HandleSlotUpdated(int index)
	{
		if (index != _currentActiveSlotIndex || ItemStoragePlayer.Instance == null)
			return;

		ItemInstance item = ItemStoragePlayer.Instance.GetItem(_currentActiveSlotIndex);
		SetActiveItem(item);
	}

	private void SetActiveSlotIndex(int index)
	{
		if (index < 0 || ItemStoragePlayer.Instance == null)
			return;

		if (parentTransform != null)
			parentTransform.gameObject.SetActive(true);

		_currentActiveSlotIndex = index;
		ItemInstance item = ItemStoragePlayer.Instance.GetItem(_currentActiveSlotIndex);
		SetActiveItem(item);
	}

	private void SetActiveItem(ItemInstance itemInSlot)
	{
		// 1. Destroy any previously held item visual
		if (_currentActiveItem != null)
		{
			Destroy(_currentActiveItem);
			_currentActiveItem = null;
		}

		if (itemInSlot?.DataSo == null || itemInSlot.DataSo.ItemObject == null || parentTransform == null)
			return;

		// 2. Spawn and align the new held item under the equipment parent
		_currentActiveItem = Instantiate(itemInSlot.DataSo.ItemObject, parentTransform);
		_currentActiveItem.transform.localPosition = Vector3.zero;
		_currentActiveItem.transform.localRotation = Quaternion.identity;

		// 3. Configure the held visual without enabling world pickup triggers
		if (_currentActiveItem.TryGetComponent(out ItemObject itemObjectScript))
			itemObjectScript.SetItemObject(itemInSlot, null, false);
	}

	#endregion
}
