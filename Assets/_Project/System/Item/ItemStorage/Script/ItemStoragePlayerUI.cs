using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
/// <summary>
/// Manages the visual representation of the player's hotbar and inventory slots.
/// Spawns <see cref="ItemSlotUI"/> elements and refreshes individual slots on data changes.
/// </summary>
public class ItemStoragePlayerUI : MonoBehaviour
{
	[SerializeField] private GameObject _storageSlotUIPrefab;
	[SerializeField] private GameObject _inventoryMenuPanel;
	[SerializeField] private GameObject _inventorySlotContainer;
	[SerializeField] private Image _inventoryPortrait;
	[SerializeField] private GameObject _hotbarSlotContainer;
	[SerializeField] private int _hotbarSize = 10;

	[Header("Selection Frame Settings")]
	[SerializeField] private RectTransform _slotSelectionFrame;
	[SerializeField] private float _lerpSpeed = 15f;

	private readonly List<IItemSlotUI> _storageSlotsList = new List<IItemSlotUI>();
	private bool _hasSelectionTarget;

	private SpriteRenderer _playerSpriteRenderer;
	private Vector3 _targetPosition;

	#region LIFECYCLE

	private void Start()
	{
		if (ItemStoragePlayer.Instance == null)
			return;

		// 1. Spawn hotbar and main inventory slots
		SetupUI();

		// 2. Cache the player's sprite renderer for the inventory portrait
		GameObject player = GameObject.FindGameObjectWithTag("Player");
		if (player != null)
		{
			Transform visualComponent = player.transform.Find("Visual");
			if (visualComponent != null)
				_playerSpriteRenderer = visualComponent.GetComponent<SpriteRenderer>();
		}

		// 3. Subscribe to inventory slot and hotbar selection events
		ItemStoragePlayer.Instance.OnSlotUpdated += RefreshSlotUI;
		ItemStoragePlayer.Instance.OnActiveSlotIndexChanged += MoveSelectionFrame;

		// 4. Sync initial slot visuals with existing or loaded inventory data
		for (int i = 0; i < ItemStoragePlayer.Instance.StorageCapacity; i++)
			RefreshSlotUI(i);

		// 5. Force layout rebuild so the selection frame snaps to the active hotbar slot immediately
		if (_hotbarSlotContainer != null && _hotbarSlotContainer.TryGetComponent(out RectTransform hotbarRect))
			LayoutRebuilder.ForceRebuildLayoutImmediate(hotbarRect);

		MoveSelectionFrame(ItemStoragePlayer.Instance.ActiveSlotIndex);
		if (_slotSelectionFrame != null)
		{
			if (_hasSelectionTarget)
				_slotSelectionFrame.position = _targetPosition;

			_slotSelectionFrame.gameObject.SetActive(true);
		}
	}

	private void Update()
	{
		if (_slotSelectionFrame != null && _hasSelectionTarget)
		{
			_slotSelectionFrame.position = Vector3.Lerp(
				_slotSelectionFrame.position,
				_targetPosition,
				Time.deltaTime*_lerpSpeed);
		}

		// Only mirror the player sprite while the inventory panel is visible
		if (_inventoryMenuPanel != null && _inventoryMenuPanel.activeInHierarchy
			&& _inventoryPortrait != null && _playerSpriteRenderer != null)
		{
			_inventoryPortrait.sprite = _playerSpriteRenderer.sprite;
		}
	}

	private void OnDestroy()
	{
		if (ItemStoragePlayer.Instance != null)
		{
			ItemStoragePlayer.Instance.OnSlotUpdated -= RefreshSlotUI;
			ItemStoragePlayer.Instance.OnActiveSlotIndexChanged -= MoveSelectionFrame;
		}
	}

	#endregion

	#region UI_SETUP

	/// <summary>
	/// Opens or closes the player inventory menu in response to input.
	/// </summary>
	public void ToggleMenu(InputAction.CallbackContext context)
	{
		if (!context.performed || _inventoryMenuPanel == null)
			return;

		if (!_inventoryMenuPanel.activeSelf)
			EventBus.RequestOpenMenu(_inventoryMenuPanel);
		else
			EventBus.RequestCloseMenu(_inventoryMenuPanel);
	}

	private void SetupUI()
	{
		if (ItemStoragePlayer.Instance == null || _storageSlotUIPrefab == null)
			return;

		int totalSlots = ItemStoragePlayer.Instance.StorageCapacity;
		for (int i = 0; i < totalSlots; i++)
		{
			GameObject targetParent = i < _hotbarSize ? _hotbarSlotContainer : _inventorySlotContainer;
			if (targetParent == null)
				continue;

			GameObject slot = Instantiate(_storageSlotUIPrefab, targetParent.transform);
			if (slot.TryGetComponent(out ItemSlotUI storageSlot))
			{
				storageSlot.Setup(ItemStoragePlayer.Instance, i);
				_storageSlotsList.Add(storageSlot);
			}
		}
	}

	#endregion

	#region UI_UPDATES

	private void RefreshSlotUI(int index)
	{
		if (index >= 0 && index < _storageSlotsList.Count)
			_storageSlotsList[index].RefreshSlotUI();
	}

	/// <summary>
	/// Updates the target position of the hotbar selection frame to match the specified slot index.
	/// </summary>
	public void MoveSelectionFrame(int index)
	{
		if (index < 0 || index >= _storageSlotsList.Count)
			return;

		if (_storageSlotsList[index] is ItemSlotUI slotBase)
		{
			_targetPosition = slotBase.transform.position;
			_hasSelectionTarget = true;
		}
	}

	#endregion
}
