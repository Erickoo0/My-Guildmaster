using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
/// <summary>
/// Manages the world map menu UI, tile highlighting, and player map marker Position.
/// </summary>
public class MapManager : MonoBehaviour
{
	[Header("References")]
	[SerializeField] private GameObject mapMenuPanel;
	[SerializeField] private GameObject mapTilePanel;
	[SerializeField] private RectTransform playerIconTransform;

	[Header("Highlight Settings")]
	[SerializeField] private Color highlightColor = Color.yellow;
	[SerializeField] private Color defaultColor = new Color(1f, 1f, 1f, 0.5f);

	private readonly List<Image> _mapTiles = new List<Image>();

	public static MapManager Instance { get; private set; }
	public string CurrentTileName { get; private set; }
	public string CurrentLocationTag { get; private set; }

	#region HELPERS

	private void CacheMapTiles()
	{
		_mapTiles.Clear();
		if (mapTilePanel == null)
		{
			Debug.LogWarning("MapManager: No mapTilePanel assigned.");
			return;
		}

		// Include inactive children (panel often starts closed), but skip the container itself and player icon
		Image[] images = mapTilePanel.GetComponentsInChildren<Image>(true);
		foreach (Image img in images)
		{
			if (img == null || img.gameObject == mapTilePanel)
				continue;

			if (playerIconTransform != null && (img.transform == playerIconTransform || img.transform.IsChildOf(playerIconTransform)))
				continue;

			_mapTiles.Add(img);
		}
	}

	#endregion

	#region LIFECYCLE

	private void Awake()
	{
		if (Instance != null && Instance != this)
		{
			Debug.LogWarning("MapManager: Multiple MapManagers detected. Destroying duplicate.");
			Destroy(gameObject);
			return;
		}

		Instance = this;
		CacheMapTiles();
	}

	private void OnDestroy()
	{
		if (Instance == this)
			Instance = null;
	}

	#endregion

	#region PUBLIC_API

	/// <summary>
	/// Opens or closes the map menu panel in response to player input.
	/// </summary>
	public void ToggleMenu(InputAction.CallbackContext context)
	{
		if (!context.performed || mapMenuPanel == null)
			return;

		if (!mapMenuPanel.activeSelf)
			EventBus.RequestOpenMenu(mapMenuPanel);
		else
			EventBus.RequestCloseMenu(mapMenuPanel);
	}

	/// <summary>
	/// Highlights the map tile matching <paramref name="tileName"/> and moves the player marker to it.
	/// </summary>
	public void HighlightTile(string tileName)
	{
		CurrentTileName = tileName;
		if (_mapTiles.Count == 0)
			return;

		// 1. Reset all tiles to default color and find the matching tile
		Image currentTile = null;
		foreach (Image tile in _mapTiles)
		{
			if (tile == null)
				continue;

			tile.color = defaultColor;

			if (tile.name == CurrentTileName)
				currentTile = tile;
		}

		// 2. Highlight the active tile and reposition the player marker
		if (currentTile != null)
		{
			currentTile.color = highlightColor;
			if (playerIconTransform != null)
				playerIconTransform.position = currentTile.rectTransform.position;
		} else
		{
			Debug.LogWarning($"MapManager: Map tile '{tileName}' not found.");
		}
	}

	/// <summary>
	/// Records the player's current location tag.
	/// </summary>
	public void SetLocationTag(string locationTag)
	{
		CurrentLocationTag = locationTag;
	}

	#endregion
}
