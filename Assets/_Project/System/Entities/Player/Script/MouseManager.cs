using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using Image = UnityEngine.UI.Image;

/// <summary>
/// Centralized manager that handles UI drag-and-drop and unified hover tooltips
/// for inventory slots, crafting resources, and skill tree nodes.
/// </summary>
public class MouseManager : MonoBehaviour
{
	[Header("Drag and Drop References")]
	[SerializeField] private GameObject ghostPanel;
	[SerializeField] private TMP_Text ghostName;
	[SerializeField] private TMP_Text ghostStack;

	[Header("Tooltip References")]
	[SerializeField] private GameObject tooltipPanel;
	[SerializeField] private TMP_Text tooltipName;
	[SerializeField] private TMP_Text tooltipDescription;
	[SerializeField] private Vector2 tooltipOffset = new Vector2(100f, 50f);

	private readonly List<RaycastResult> _raycastResults = new List<RaycastResult>();
	private Vector2 _currentMousePosition;

	// Raycast & cached UI references
	private PointerEventData _eventData;
	private Image _ghostImage;
	private CraftingResourceSlotUI _hoveredCraftingResourceSlot;
	private SkillNodeUI _hoveredSkillNode;
	private IItemSlotUI _hoveredSlotUI;
	private IItemSlotUI _sourceSlotUI;

	public static MouseManager Instance { get; private set; }

	private void Awake()
	{
		// 1. Enforce singleton instance
		if (Instance != null && Instance != this)
		{
			Debug.LogWarning("Multiple MouseManagers detected. Destroying duplicate.");
			Destroy(gameObject);
			return;
		}
		Instance = this;

		// 2. Cache raycast event data and ghost icon Image component
		if (EventSystem.current != null)
			_eventData = new PointerEventData(EventSystem.current);

		if (ghostPanel != null)
			_ghostImage = ghostPanel.GetComponent<Image>();

		// 3. Start with both ghost icon and tooltip hidden
		ToggleGhost(false);
		ToggleTooltip(false);
	}

	private void Update()
	{
		if (Pointer.current == null) return;
		_currentMousePosition = Pointer.current.position.ReadValue();

		// 1. Perform a UI raycast to find hovered targets
		ScanForMouseTargets();

		// 2. Update tooltip visibility and content based on hovered target
		HandleTooltip();

		// 3. Process drag-and-drop pointer transitions
		if (Pointer.current.press.wasPressedThisFrame) StartDrag();
		if (Pointer.current.press.isPressed) WhileDragging();
		if (Pointer.current.press.wasReleasedThisFrame) EndDrag();
	}

	#region HOVER_AND_TOOLTIPS

	/// <summary>
	/// Raycasts the UI canvas at the current cursor position to detect hovered slots, skill nodes, or resources.
	/// </summary>
	private void ScanForMouseTargets()
	{
		// 1. Clear previous frame's hover targets
		_hoveredSlotUI = null;
		_hoveredSkillNode = null;
		_hoveredCraftingResourceSlot = null;

		if (EventSystem.current == null) return;
		if (_eventData == null) _eventData = new PointerEventData(EventSystem.current);

		// 2. Perform UI raycast at the current pointer screen position
		_eventData.position = _currentMousePosition;
		_raycastResults.Clear();
		EventSystem.current.RaycastAll(_eventData, _raycastResults);

		// 3. Resolve the first matching UI target in raycast order
		foreach (RaycastResult result in _raycastResults)
		{
			if (_hoveredSlotUI == null)
				_hoveredSlotUI = result.gameObject.GetComponentInParent<IItemSlotUI>();

			if (_hoveredSkillNode == null)
				_hoveredSkillNode = result.gameObject.GetComponentInParent<SkillNodeUI>();

			if (_hoveredCraftingResourceSlot == null)
				_hoveredCraftingResourceSlot = result.gameObject.GetComponentInParent<CraftingResourceSlotUI>();

			if (_hoveredSlotUI != null || _hoveredSkillNode != null || _hoveredCraftingResourceSlot != null)
				break;
		}
	}

	private void HandleTooltip()
	{
		// Hide the tooltip while dragging an item
		if (_sourceSlotUI != null)
		{
			ToggleTooltip(false);
			return;
		}

		// 1. Display tooltip for a hovered inventory slot
		if (_hoveredSlotUI?.itemInstance?.DataSo != null)
		{
			DisplayTooltip(_hoveredSlotUI.itemInstance.DataSo.ItemName, _hoveredSlotUI.itemInstance.DataSo.ItemDescription);
			return;
		}

		// 2. Display tooltip for a hovered skill tree node
		if (_hoveredSkillNode != null)
		{
			DisplayTooltip(_hoveredSkillNode.TooltipTitle, _hoveredSkillNode.TooltipDescription);
			return;
		}

		// 3. Display tooltip for a hovered crafting resource slot
		if (_hoveredCraftingResourceSlot?.ResourceData != null)
		{
			DisplayTooltip(_hoveredCraftingResourceSlot.ResourceData.ItemName, _hoveredCraftingResourceSlot.ResourceData.ItemDescription);
			return;
		}

		ToggleTooltip(false);
	}

	/// <summary>
	/// Formats and positions the tooltip panel above all sibling UI elements.
	/// </summary>
	private void DisplayTooltip(string title, string description, Vector2? overridePosition = null)
	{
		tooltipName.text = title;
		tooltipDescription.text = description;

		tooltipPanel.transform.position = overridePosition ?? (_currentMousePosition + tooltipOffset);
		tooltipPanel.transform.SetAsLastSibling();
		ToggleTooltip(true);
	}

	private void ToggleTooltip(bool toggle)
	{
		if (tooltipPanel != null) tooltipPanel.SetActive(toggle);
		if (tooltipName != null) tooltipName.enabled = toggle;
		if (tooltipDescription != null) tooltipDescription.enabled = toggle;
	}

	#endregion

	#region DRAG_AND_DROP

	private void StartDrag()
	{
		// Only begin a drag if hovering a populated item slot
		if (_hoveredSlotUI?.itemInstance?.DataSo == null)
		{
			_sourceSlotUI = null;
			return;
		}

		// 1. Capture the source slot and populate the floating ghost preview
		_sourceSlotUI = _hoveredSlotUI;
		ghostName.text = _sourceSlotUI.itemInstance.DataSo.ItemName;
		ghostStack.text = _sourceSlotUI.itemInstance.stackSize.ToString();
		ghostPanel.transform.position = _currentMousePosition;

		// 2. Show the ghost preview on top and hide the source slot visuals
		ToggleGhost(true);
		ghostPanel.transform.SetAsLastSibling();
	}

	private void WhileDragging()
	{
		if (_sourceSlotUI == null) return;

		// 1. Follow the pointer position
		ghostPanel.transform.position = _currentMousePosition;

		// 2. Update the ghost sprite (supports animated item icons)
		ItemDataSo itemData = _sourceSlotUI.itemInstance?.DataSo;
		if (_ghostImage == null || itemData?.ItemIcon == null) return;

		_ghostImage.sprite = GlobalHelper.GetAnimatedSprite(itemData);
	}

	private void EndDrag()
	{
		if (_sourceSlotUI == null) return;

		IItemSlotUI targetSlotUI = _hoveredSlotUI;

		// 1. Swap or transfer items when dropped onto a different slot
		if (targetSlotUI != null && targetSlotUI != _sourceSlotUI && _sourceSlotUI.ItemStorage != null && targetSlotUI.ItemStorage != null)
		{
			if (_sourceSlotUI.ItemStorage == targetSlotUI.ItemStorage)
			{
				_sourceSlotUI.ItemStorage.SwapItems(_sourceSlotUI.SlotIndex, targetSlotUI.SlotIndex);
			} else
			{
				ItemInstance sourceItem = _sourceSlotUI.ItemStorage.GetItem(_sourceSlotUI.SlotIndex);
				ItemInstance targetItem = targetSlotUI.ItemStorage.GetItem(targetSlotUI.SlotIndex);

				_sourceSlotUI.ItemStorage.SetItem(_sourceSlotUI.SlotIndex, targetItem);
				targetSlotUI.ItemStorage.SetItem(targetSlotUI.SlotIndex, sourceItem);
			}
		}

		// 2. Drop the item into the world when released outside any slot
		if (targetSlotUI == null && _sourceSlotUI.ItemStorage != null && _sourceSlotUI.ItemStorage.CanDropToWorld)
		{
			Camera mainCam = Camera.main;
			if (mainCam != null)
			{
				Vector3 mouseWorldPosition = mainCam.ScreenToWorldPoint(_currentMousePosition);
				mouseWorldPosition.z = 0f;
				_sourceSlotUI.ItemStorage.DropItems(_sourceSlotUI.SlotIndex, mouseWorldPosition);
			}
		}

		// 3. Hide the ghost preview and clear the drag source
		ToggleGhost(false);
		_sourceSlotUI = null;
	}

	private void ToggleGhost(bool toggle)
	{
		if (ghostPanel != null) ghostPanel.SetActive(toggle);
		if (_ghostImage != null) _ghostImage.enabled = toggle;
		if (ghostName != null) ghostName.enabled = toggle;
		if (ghostStack != null) ghostStack.enabled = toggle;

		_sourceSlotUI?.SetDraggingState(toggle);
	}

	#endregion
}
