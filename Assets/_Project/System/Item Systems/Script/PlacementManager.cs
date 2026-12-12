using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
/// <summary>
/// Handles grid-snapped and freeform world placement of items containing <see cref="ItemPropertyPlaceable"/>.
/// </summary>
public class PlacementManager : MonoBehaviour, ISaveable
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
	public int LoadPriority => 10;

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void ResetStatics()
	{
		Instance = null;
	}

	private readonly struct PlacedPropEntry
	{
		public readonly string PropInstanceID;
		public readonly string ItemID;
		public readonly Vector3 Position;
		public readonly GameObject Instance;
		public readonly Bounds Footprint;

		public PlacedPropEntry(string propInstanceID, string itemID, Vector3 position, GameObject instance, Bounds footprint)
		{
			PropInstanceID = propInstanceID;
			ItemID = itemID;
			Position = position;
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
			PlaceItem(placeableProperty, objectPosition);
	}

	private void PlaceItem(ItemPropertyPlaceable placeableProperty, Vector3 objectPosition)
	{
		if (placeableProperty?.PlaceablePrefab == null || ItemStoragePlayer.Instance == null || _activeItem?.DataSo == null)
			return;

		// 1. Spawn the placed prop with a newly generated GUID and record its footprint
		string itemID = _activeItem.DataSo.ItemID;
		string propInstanceID = Guid.NewGuid().ToString();
		SpawnProp(placeableProperty, itemID, objectPosition, propInstanceID);

		// 2. Consume one item from the active hotbar slot
		ItemStoragePlayer.Instance.RemoveItems(_activeSlotIndex);

		// 3. Refresh the active item reference and ghost preview
		_activeItem = ItemStoragePlayer.Instance.GetItem(_activeSlotIndex);
		UpdateGhostVisuals();
	}

	private GameObject SpawnProp(ItemPropertyPlaceable placeableProperty, string itemID, Vector3 objectPosition, string propInstanceID)
	{
		// 1. Instantiate the prop
		GameObject placedPropInstance = Instantiate(placeableProperty.PlaceablePrefab, objectPosition, Quaternion.identity, _propContainer);

		// 2. Inject GUID into prop
		UniqueIdentifier uniqueID = placedPropInstance.GetComponentInChildren<UniqueIdentifier>(true);
		if (uniqueID != null)
			uniqueID.InitializeID(propInstanceID);

		// 3. Reconstruct placement footprint bounds so other props cannot overlap this one
		Vector2Int cellSize = placeableProperty.GetGridSize();
		Vector3 footprintCenter = objectPosition + new Vector3(0f, cellSize.y*0.5f, 0f);
		Bounds footprint = new Bounds(footprintCenter, new Vector3(cellSize.x, cellSize.y, 1f));

		_placedProps.Add(new PlacedPropEntry(propInstanceID, itemID, objectPosition, placedPropInstance, footprint));
		return placedPropInstance;
	}
	private void ClearPlacedProps()
	{
		for (int i = 0; i < _placedProps.Count; i++)
		{
			if (_placedProps[i].Instance != null)
				Destroy(_placedProps[i].Instance);
		}

		_placedProps.Clear();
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

	#region SAVE_LOAD

	/// <summary>
	/// Serializes all live player-placed props with their persistent GUIDs, item IDs, and world positions into <paramref name="saveData"/>.
	/// </summary>
	public void PopulateSaveData(SaveData saveData)
	{
		if (saveData == null)
			return;

		// 1. Reset saved prop list
		saveData.SavedPlacedPropsList.Clear();

		// 2. Serialize all live placed props and prune any destroyed entries
		for (int i = _placedProps.Count - 1; i >= 0; i--)
		{
			PlacedPropEntry prop = _placedProps[i];
			if (prop.Instance == null)
			{
				_placedProps.RemoveAt(i);
				continue;
			}

			if (string.IsNullOrEmpty(prop.ItemID))
				continue;

			saveData.SavedPlacedPropsList.Add(new SavedPlacedProp
			{
				PropInstanceID = prop.PropInstanceID,
				ItemID = prop.ItemID,
				Position = prop.Instance.transform.position
			});
		}
	}

	/// <summary>
	/// Clears runtime-placed props and respawns all saved props with their original GUIDs and footprints from <paramref name="saveData"/>.
	/// </summary>
	public void LoadFromSaveData(SaveData saveData)
	{
		if (saveData == null || saveData.SavedPlacedPropsList == null)
			return;

		// 1. Clear any existing placed props before respawning saved ones
		ClearPlacedProps();

		// 2. Resolve ItemDatabase from player storage before respawning saved props
		ItemDatabase itemDatabase = ItemStoragePlayer.Instance != null ? ItemStoragePlayer.Instance.ItemDatabase : null;
		if (itemDatabase == null)
			return;

		// 3. Respawn each saved prop with its persistent GUID
		foreach (SavedPlacedProp savedProp in saveData.SavedPlacedPropsList)
		{
			if (string.IsNullOrEmpty(savedProp.ItemID))
				continue;

			ItemDataSo itemData = itemDatabase.GetItem(savedProp.ItemID);
			if (itemData == null)
				continue;

			if (!itemData.TryGetProperty(out ItemPropertyPlaceable placeableProperty) || placeableProperty.PlaceablePrefab == null)
				continue;

			string propID = !string.IsNullOrEmpty(savedProp.PropInstanceID)
				? savedProp.PropInstanceID
				: Guid.NewGuid().ToString();

			SpawnProp(placeableProperty, savedProp.ItemID, savedProp.Position, propID);
		}
	}

	#endregion
}
