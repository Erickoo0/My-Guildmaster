using System.Collections.Generic;
using UnityEngine;
/// <summary>
/// Displays the contents of an opened <see cref="IItemStorage"/> container and syncs slot UI with container updates.
/// </summary>
public class ItemStorageContainerUI : MonoBehaviour
{
	[Header("References")]
	[SerializeField] private GameObject _itemContainerMenu;
	[SerializeField] private GameObject _storageSlotUIPrefab;
	[SerializeField] private Transform _storageSlotContainer;

	private readonly List<IItemSlotUI> _storageSlotList = new List<IItemSlotUI>();
	private IItemStorage _currentContainer;

	#region UNITY_LIFECYCLE

	private void OnEnable()
	{
		EventBus.OnMenuClosed += HandleMenuClosed;
		EventBus.OnStorageOpenRequested += OpenStorage;
	}

	private void OnDisable()
	{
		EventBus.OnMenuClosed -= HandleMenuClosed;
		EventBus.OnStorageOpenRequested -= OpenStorage;

		UnsubscribeCurrentContainer();
	}

	#endregion

	#region PUBLIC_API

	/// <summary>
	/// Binds the container UI to <paramref name="storage"/> and opens the container menu.
	/// </summary>
	public void OpenStorage(IItemStorage storage)
	{
		if (storage == null)
			return;

		// 1. Unsubscribe from any previously opened container before binding the new one
		UnsubscribeCurrentContainer();

		_currentContainer = storage;
		_currentContainer.OnSlotUpdated += RefreshSlot;

		// 2. Rebuild or rebind slots to display the active container's contents
		BuildAndBindSlots();

		// 3. Open the container menu panel
		if (_itemContainerMenu != null && !_itemContainerMenu.activeSelf)
			EventBus.RequestOpenMenu(_itemContainerMenu);
	}

	/// <summary>
	/// Refreshes the visual state of the container UI slot at <paramref name="index"/>.
	/// </summary>
	public void RefreshSlot(int index)
	{
		if (index < 0 || index >= _storageSlotList.Count)
			return;

		_storageSlotList[index].RefreshSlotUI();
	}

	#endregion

	#region EVENT_HANDLERS_AND_HELPERS

	private void HandleMenuClosed(GameObject closedMenu)
	{
		if (closedMenu != _itemContainerMenu)
			return;

		UnsubscribeCurrentContainer();
	}

	private void BuildAndBindSlots()
	{
		if (_currentContainer == null || _storageSlotContainer == null || _storageSlotUIPrefab == null)
			return;

		// 1. Rebuild slot GameObjects only when container capacity changes
		if (_storageSlotList.Count != _currentContainer.StorageCapacity)
		{
			for (int i = _storageSlotContainer.childCount - 1; i >= 0; i--)
				Destroy(_storageSlotContainer.GetChild(i).gameObject);

			_storageSlotList.Clear();

			for (int i = 0; i < _currentContainer.StorageCapacity; i++)
			{
				GameObject slot = Instantiate(_storageSlotUIPrefab, _storageSlotContainer);
				if (slot.TryGetComponent(out ItemSlotUI storageSlotUI))
					_storageSlotList.Add(storageSlotUI);
			}
		}

		// 2. Bind each UI slot to the active container (Setup refreshes slot visuals once)
		int bindCount = Mathf.Min(_storageSlotList.Count, _currentContainer.StorageCapacity);
		for (int i = 0; i < bindCount; i++)
			_storageSlotList[i].Setup(_currentContainer, i);
	}

	private void UnsubscribeCurrentContainer()
	{
		if (_currentContainer != null)
		{
			_currentContainer.OnSlotUpdated -= RefreshSlot;
			_currentContainer = null;
		}
	}

	#endregion
}
