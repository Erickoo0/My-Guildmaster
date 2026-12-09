using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
/// <summary>
/// Handles grid-snapped and freeform world placement of items containing <see cref="ItemPropertyPlaceable"/>.
/// </summary>
public class PlacementManager : MonoBehaviour
{

	private static readonly ContactFilter2D _solidColliderFilter = new ContactFilter2D
	{
		useTriggers = false
	};
	[Header("References")]
	[SerializeField] private Grid _worldGrid;
	[SerializeField] private SpriteRenderer _ghostRenderer;
	[SerializeField] private SpriteRenderer _cellHighlightRenderer;
	[SerializeField] private Transform _propContainer;

	[Header("Rules")]
	[SerializeField] private LayerMask _obstacleLayers;

	private readonly List<PlacedPropEntry> _placedProps = new List<PlacedPropEntry>();
	private readonly Collider2D[] _propOverlapBuffer = new Collider2D[16];
	private ItemInstance _activeItem;
	private int _activeSlotIndex;
	private Vector2Int _currentCellSize;
	private Camera _mainCamera;

	public static PlacementManager Instance { get; private set; }

	/// <summary>
	/// Returns true when the currently selected hotbar item can be placed in the world.
	/// </summary>
	public bool IsPlacementMode => _activeItem?.DataSo != null && _activeItem.DataSo.TryGetProperty<ItemPropertyPlaceable>(out _);

	private readonly struct PlacedPropEntry
	{
		public readonly GameObject Instance;
		public readonly Bounds Footprint;

		public PlacedPropEntry(GameObject instance, Bounds footprint)
		{
			Instance = instance;
			Footprint = footprint;
		}
	}

	#region UNITY_LIFECYCLE

	private void Awake()
	{
		if (Instance != null && Instance != this)
		{
			Destroy(gameObject);
			return;
		}

		Instance = this;
		_mainCamera = Camera.main;

		if (_ghostRenderer != null)
			_ghostRenderer.enabled = false;

		if (_cellHighlightRenderer != null)
			_cellHighlightRenderer.enabled = false;
	}

	private void Start()
	{
		if (ItemStoragePlayer.Instance == null)
			return;

		// 1. Subscribe to both hotbar selection changes and slot content mutations
		ItemStoragePlayer.Instance.OnActiveSlotIndexChanged += HandleActiveSlotIndexChanged;
		ItemStoragePlayer.Instance.OnSlotUpdated += HandleSlotUpdated;

		// 2. Sync the initial hotbar slot state on startup
		UpdateActiveItem(_activeSlotIndex);
	}

	private void Update()
	{
		if (PauseManager.IsGamePaused || _ghostRenderer == null || !_ghostRenderer.enabled)
			return;

		if (_activeItem?.DataSo == null || Mouse.current == null)
			return;

		if (!_activeItem.DataSo.TryGetProperty(out ItemPropertyPlaceable placeableProperty))
			return;

		_mainCamera ??= Camera.main;
		if (_mainCamera == null)
			return;

		UpdatePlacementPreview(placeableProperty);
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

	#region EVENT_HANDLERS

	private void HandleActiveSlotIndexChanged(int slotIndex) => UpdateActiveItem(slotIndex);

	private void HandleSlotUpdated(int slotIndex)
	{
		if (slotIndex == _activeSlotIndex)
			UpdateActiveItem(_activeSlotIndex);
	}

	#endregion

	#region PLACEMENT_AND_VISUALS

	private void UpdatePlacementPreview(ItemPropertyPlaceable placeableProperty)
	{
		// 1. Calculate snapped or freeform target world positions
		Vector3 placementPosition = GetMouseWorldPosition();
		if (placeableProperty.SnapToGrid && _worldGrid != null)
			placementPosition = SnapToGrid(placementPosition);

		Vector3 objectPosition = placementPosition + new Vector3(0f, -0.5f, 0f);
		Vector3 centerBoxPosition = objectPosition + new Vector3(0f, _currentCellSize.y*0.5f, 0f);

		// 2. Position the preview ghost and optional cell highlight
		_ghostRenderer.transform.position = objectPosition;
		if (_cellHighlightRenderer != null)
			_cellHighlightRenderer.transform.position = centerBoxPosition;

		// 3. Validate placement and tint preview visuals accordingly
		bool isValid = IsPlacementValid(centerBoxPosition);
		_ghostRenderer.color = isValid ? new Color(1f, 1f, 1f, 0.7f) : new Color(1f, 1f, 1f, 0.3f);

		if (_cellHighlightRenderer != null)
			_cellHighlightRenderer.color = isValid ? new Color(0f, 1f, 0f, 0.4f) : new Color(1f, 0f, 0f, 0.4f);

		// 4. Place the item on left click when valid
		if (isValid && Mouse.current.leftButton.wasPressedThisFrame)
			PlaceItem(placeableProperty, objectPosition, centerBoxPosition);
	}

	private void PlaceItem(ItemPropertyPlaceable placeableProperty, Vector3 objectPosition, Vector3 footprintCenter)
	{
		if (placeableProperty?.PlaceablePrefab == null || ItemStoragePlayer.Instance == null)
			return;

		// 1. Spawn the placed prop under the configured prop container (if assigned)
		GameObject placedInstance = Instantiate(placeableProperty.PlaceablePrefab, objectPosition, Quaternion.identity, _propContainer);

		// 2. Record the prop's placement footprint so other props cannot stack on top of it
		Bounds footprint = new Bounds(footprintCenter, new Vector3(_currentCellSize.x, _currentCellSize.y, 1f));
		_placedProps.Add(new PlacedPropEntry(placedInstance, footprint));

		// 3. Consume one item from the active hotbar slot
		ItemStoragePlayer.Instance.RemoveItems(_activeSlotIndex);

		// 4. Refresh the active item reference and ghost preview
		_activeItem = ItemStoragePlayer.Instance.GetItem(_activeSlotIndex);
		UpdateGhostVisuals();
	}

	private void UpdateActiveItem(int slotIndex)
	{
		if (ItemStoragePlayer.Instance == null)
			return;

		_activeSlotIndex = slotIndex;
		_activeItem = ItemStoragePlayer.Instance.GetItem(slotIndex);
		UpdateGhostVisuals();
	}

	private void UpdateGhostVisuals()
	{
		// 1. Hide placement preview renderers by default
		if (_ghostRenderer != null)
			_ghostRenderer.enabled = false;

		if (_cellHighlightRenderer != null)
			_cellHighlightRenderer.enabled = false;

		if (_activeItem?.DataSo == null || _ghostRenderer == null)
			return;

		// 2. Enable and size the ghost preview if the active item is placeable
		if (_activeItem.DataSo.TryGetProperty(out ItemPropertyPlaceable placeableProperty))
		{
			_ghostRenderer.sprite = _activeItem.DataSo.PrimaryIcon;
			_ghostRenderer.enabled = true;

			_currentCellSize = placeableProperty.GetGridSize();

			if (placeableProperty.SnapToGrid && _cellHighlightRenderer != null)
			{
				_cellHighlightRenderer.enabled = true;
				_cellHighlightRenderer.transform.localScale = new Vector3(_currentCellSize.x, _currentCellSize.y, 1f);
			}
		}
	}

	#endregion

	#region VALIDATION

	private bool IsPlacementValid(Vector3 placementPosition)
	{
		// 1. Restrict placement to locations that allow prop placement
		if (LocationManager.Instance == null
			|| LocationManager.Instance.CurrentLocation == null
			|| !LocationManager.Instance.CurrentLocation.AllowPropPlacement)
			return false;

		// 2. Block placement while clicking over UI elements
		if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
			return false;

		// 3. Build a slightly shrunk check box so adjacent tiles can be placed flush without false collisions
		Vector2 collisionBoxSize = new Vector2(
			Mathf.Max(0.1f, _currentCellSize.x - 0.1f),
			Mathf.Max(0.1f, _currentCellSize.y - 0.1f));

		// 4. Reject if overlapping configured obstacle layers (walls, entities, etc.)
		if (Physics2D.OverlapBox(placementPosition, collisionBoxSize, 0f, _obstacleLayers) != null)
			return false;

		// 5. Reject if overlapping any prop previously placed by the player (works even without colliders)
		if (HasOverlappingPlacedProp(placementPosition, collisionBoxSize))
			return false;

		// 6. Reject if overlapping any pre-placed solid prop collider under the prop container
		if (HasOverlappingContainerProp(placementPosition, collisionBoxSize))
			return false;

		return true;
	}

	private bool HasOverlappingPlacedProp(Vector3 center, Vector2 size)
	{
		Bounds candidateBounds = new Bounds(center, new Vector3(size.x, size.y, 1f));

		for (int i = _placedProps.Count - 1; i >= 0; i--)
		{
			PlacedPropEntry entry = _placedProps[i];

			// Auto-clean entries for props that were destroyed or removed
			if (entry.Instance == null)
			{
				_placedProps.RemoveAt(i);
				continue;
			}

			if (entry.Footprint.Intersects(candidateBounds))
				return true;
		}

		return false;
	}

	private bool HasOverlappingContainerProp(Vector3 center, Vector2 size)
	{
		if (_propContainer == null)
			return false;

		int hitCount = Physics2D.OverlapBox(center, size, 0f, _solidColliderFilter, _propOverlapBuffer);
		for (int i = 0; i < hitCount; i++)
		{
			Collider2D hit = _propOverlapBuffer[i];
			if (hit != null && hit.transform.IsChildOf(_propContainer))
				return true;
		}

		return false;
	}

	private Vector3 GetMouseWorldPosition()
	{
		Vector3 mouseScreenPosition = Mouse.current.position.ReadValue();
		Vector3 mouseWorldPosition = _mainCamera.ScreenToWorldPoint(new Vector3(mouseScreenPosition.x, mouseScreenPosition.y, _mainCamera.nearClipPlane));
		mouseWorldPosition.z = 0f;
		return mouseWorldPosition;
	}

	private Vector3 SnapToGrid(Vector3 rawWorldPosition)
	{
		Vector3Int cellPosition = _worldGrid.WorldToCell(rawWorldPosition);
		return _worldGrid.GetCellCenterWorld(cellPosition);
	}

	#endregion
}
