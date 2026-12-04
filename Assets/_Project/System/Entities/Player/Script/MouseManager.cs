using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using Image = UnityEngine.UI.Image;

/// <summary>
/// Centralized manager that handles UI drag-and-drop and unified resolution-independent hover tooltips
/// for any UI element implementing <see cref="ITooltipTarget"/>.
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

	[Tooltip("Resolution-independent gap (in Canvas reference units) between the cursor and the nearest tooltip edge.")]
	[SerializeField] private Vector2 _tooltipCursorGap = new Vector2(24f, 16f);

	[Tooltip("Minimum margin (in Canvas reference units) kept between the tooltip and the screen edges.")]
	[SerializeField] private float _tooltipScreenPadding = 12f;

	private readonly List<RaycastResult> _raycastResults = new List<RaycastResult>();
	private Vector2 _currentMousePosition;

	// Raycast & cached UI references
	private PointerEventData _eventData;
	private Image _ghostImage;
	private IItemSlotUI _hoveredSlotUI;
	private ITooltipTarget _hoveredTooltipTarget;
	private IItemSlotUI _sourceSlotUI;
	private Canvas _tooltipCanvas;
	private RectTransform _tooltipParentRect;
	private RectTransform _tooltipRect;

	public static MouseManager Instance { get; private set; }

	#region LIFECYCLE

	private void Awake()
	{
		// 1. Enforce singleton instance
		if (Instance != null && Instance != this)
		{
			Debug.LogWarning("[MouseManager] Multiple MouseManagers detected. Destroying duplicate.");
			Destroy(gameObject);
			return;
		}
		Instance = this;

		// 2. Cache raycast event data, ghost icon, and tooltip Canvas/RectTransform references
		if (EventSystem.current != null)
			_eventData = new PointerEventData(EventSystem.current);

		if (ghostPanel != null)
			_ghostImage = ghostPanel.GetComponent<Image>();

		CacheTooltipTransforms();

		// 3. Start with both ghost icon and tooltip hidden
		ToggleGhost(false);
		ToggleTooltip(false);
	}

	private void Update()
	{
		if (Pointer.current == null)
			return;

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

	private void OnDestroy()
	{
		if (Instance == this)
			Instance = null;
	}

	private void CacheTooltipTransforms()
	{
		if (tooltipPanel == null)
			return;

		_tooltipRect = tooltipPanel.GetComponent<RectTransform>();
		if (_tooltipRect != null)
			_tooltipParentRect = _tooltipRect.parent as RectTransform;

		Canvas parentCanvas = tooltipPanel.GetComponentInParent<Canvas>();
		_tooltipCanvas = parentCanvas != null ? parentCanvas.rootCanvas : null;
	}

	#endregion

	#region HOVER_AND_TOOLTIPS

	/// <summary>
	/// Raycasts the UI canvas at the current cursor position to detect hovered slots and tooltip targets.
	/// </summary>
	private void ScanForMouseTargets()
	{
		// 1. Clear previous frame's hover targets
		_hoveredSlotUI = null;
		_hoveredTooltipTarget = null;

		if (EventSystem.current == null)
			return;

		_eventData ??= new PointerEventData(EventSystem.current);

		// 2. Perform UI raycast at the current pointer screen position
		_eventData.position = _currentMousePosition;
		_raycastResults.Clear();
		EventSystem.current.RaycastAll(_eventData, _raycastResults);

		// 3. Resolve the topmost matching item slot and/or tooltip target in raycast order
		foreach (RaycastResult result in _raycastResults)
		{
			if (result.gameObject == null)
				continue;

			if (_hoveredSlotUI == null)
				_hoveredSlotUI = result.gameObject.GetComponentInParent<IItemSlotUI>();

			if (_hoveredTooltipTarget == null)
				_hoveredTooltipTarget = result.gameObject.GetComponentInParent<ITooltipTarget>();

			if (_hoveredSlotUI != null || _hoveredTooltipTarget != null)
				break;
		}
	}

	private void HandleTooltip()
	{
		// Hide the tooltip while dragging an item or when nothing valid is hovered
		if (_sourceSlotUI != null || _hoveredTooltipTarget == null || !_hoveredTooltipTarget.HasTooltipData)
		{
			ToggleTooltip(false);
			return;
		}

		DisplayTooltip(_hoveredTooltipTarget.TooltipTitle, _hoveredTooltipTarget.TooltipDescription);
	}

	/// <summary>
	/// Formats and positions the tooltip panel above all sibling UI elements.
	/// </summary>
	private void DisplayTooltip(string title, string description, Vector2? overrideScreenPosition = null)
	{
		if (tooltipPanel == null)
			return;

		if (tooltipName != null)
			tooltipName.text = title;

		if (tooltipDescription != null)
			tooltipDescription.text = description;

		ToggleTooltip(true);
		PositionTooltip(overrideScreenPosition);
		tooltipPanel.transform.SetAsLastSibling();
	}

	private void PositionTooltip(Vector2? overrideScreenPosition = null)
	{
		if (_tooltipRect == null || _tooltipParentRect == null)
			CacheTooltipTransforms();

		if (_tooltipRect == null || _tooltipParentRect == null)
			return;

		Vector2 targetScreenPosition = overrideScreenPosition ?? _currentMousePosition;
		Camera uiCamera = _tooltipCanvas != null && _tooltipCanvas.renderMode != RenderMode.ScreenSpaceOverlay
			? _tooltipCanvas.worldCamera
			: null;

		// 1. Convert raw screen pixels into the parent RectTransform's resolution-independent Canvas space
		if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
			_tooltipParentRect,
			targetScreenPosition,
			uiCamera,
			out Vector2 localCursorPos))
		{
			return;
		}

		if (overrideScreenPosition.HasValue)
		{
			_tooltipRect.localPosition = new Vector3(localCursorPos.x, localCursorPos.y, _tooltipRect.localPosition.z);
			return;
		}

		// 2. Compute the tooltip's visual extents from its pivot in Canvas reference units
		Vector3 localScale = _tooltipRect.localScale;
		float width = _tooltipRect.rect.width*Mathf.Abs(localScale.x);
		float height = _tooltipRect.rect.height*Mathf.Abs(localScale.y);

		float leftExtent = width*_tooltipRect.pivot.x;
		float rightExtent = width*(1f - _tooltipRect.pivot.x);
		float bottomExtent = height*_tooltipRect.pivot.y;
		float topExtent = height*(1f - _tooltipRect.pivot.y);

		// 3. Position the tooltip's nearest corner at a consistent Canvas-space gap from the cursor
		float targetX = localCursorPos.x + _tooltipCursorGap.x + leftExtent;
		float targetY = localCursorPos.y - _tooltipCursorGap.y - topExtent;

		// 4. Flip across the cursor when near screen edges so the tooltip stays fully visible
		Rect parentBounds = _tooltipParentRect.rect;
		if (targetX + rightExtent > parentBounds.xMax - _tooltipScreenPadding)
			targetX = localCursorPos.x - _tooltipCursorGap.x - rightExtent;

		if (targetY - bottomExtent < parentBounds.yMin + _tooltipScreenPadding)
			targetY = localCursorPos.y + _tooltipCursorGap.y + bottomExtent;

		// 5. Clamp strictly inside the Canvas bounds as a final safety net
		float minX = parentBounds.xMin + leftExtent + _tooltipScreenPadding;
		float maxX = parentBounds.xMax - rightExtent - _tooltipScreenPadding;
		float minY = parentBounds.yMin + bottomExtent + _tooltipScreenPadding;
		float maxY = parentBounds.yMax - topExtent - _tooltipScreenPadding;

		targetX = minX <= maxX ? Mathf.Clamp(targetX, minX, maxX) : parentBounds.center.x;
		targetY = minY <= maxY ? Mathf.Clamp(targetY, minY, maxY) : parentBounds.center.y;

		_tooltipRect.localPosition = new Vector3(targetX, targetY, _tooltipRect.localPosition.z);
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

		if (ghostName != null)
			ghostName.text = _sourceSlotUI.itemInstance.DataSo.ItemName;

		if (ghostStack != null)
			ghostStack.text = _sourceSlotUI.itemInstance.stackSize.ToString();

		if (ghostPanel != null)
		{
			ghostPanel.transform.position = _currentMousePosition;
			ghostPanel.transform.SetAsLastSibling();
		}

		// 2. Show the ghost preview on top and hide the source slot visuals
		ToggleGhost(true);
	}

	private void WhileDragging()
	{
		if (_sourceSlotUI == null)
			return;

		// 1. Follow the pointer position
		if (ghostPanel != null)
			ghostPanel.transform.position = _currentMousePosition;

		// 2. Update the ghost sprite (supports animated item icons)
		ItemDataSo itemData = _sourceSlotUI.itemInstance?.DataSo;
		if (_ghostImage == null || itemData == null)
			return;

		_ghostImage.sprite = itemData.IsAnimated
			? GlobalHelper.GetAnimatedSprite(itemData)
			: itemData.PrimaryIcon;
	}

	private void EndDrag()
	{
		if (_sourceSlotUI == null)
			return;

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
