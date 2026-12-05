using System;
using UnityEngine;
/// <summary>
/// Marks an item as placeable in the world with a prefab and grid footprint sizing rules.
/// </summary>
[Serializable]
public class ItemPropertyPlaceable : ItemPropertyBase
{
	[field: Header("References")]
	[field: SerializeField] public GameObject PlaceablePrefab { get; private set; }

	[field: Header("Grid Sizing")]
	[field: SerializeField] public bool SnapToGrid { get; private set; } = true;
	[field: Tooltip("If true, automatically calculates grid footprint from the prefab's collider or sprite size.")]
	[field: SerializeField] public bool AutoCalculateSize { get; private set; } = true;
	[field: Tooltip("Used only if Auto Calculate is FALSE. (X = Width, Y = Height)")]
	[field: SerializeField] public Vector2Int ManualGridSize { get; private set; } = new Vector2Int(1, 1);

	/// <summary>
	/// Returns the auto-calculated grid footprint from prefab collider/sprite geometry,
	/// or ManualGridSize (clamped to at least 1x1) when auto-calculation is disabled.
	/// </summary>
	public Vector2Int GetGridSize()
	{
		if (AutoCalculateSize && PlaceablePrefab != null)
		{
			// 1. Inspect concrete collider geometry directly because Collider2D.bounds is (0,0,0) on uninstantiated prefabs
			Collider2D itemCollider = PlaceablePrefab.GetComponentInChildren<Collider2D>();
			if (itemCollider != null)
			{
				Vector2 localSize = GetColliderLocalSize(itemCollider);
				Vector3 scale = itemCollider.transform.lossyScale;
				float worldWidth = Mathf.Abs(localSize.x*scale.x);
				float worldHeight = Mathf.Abs(localSize.y*scale.y);

				if (worldWidth > 0f && worldHeight > 0f)
					return new Vector2Int(Mathf.Max(1, Mathf.CeilToInt(worldWidth)), Mathf.Max(1, Mathf.CeilToInt(worldHeight)));
			}

			// 2. Fall back to SpriteRenderer bounds if no measurable collider geometry was found
			SpriteRenderer spriteRenderer = PlaceablePrefab.GetComponentInChildren<SpriteRenderer>();
			if (spriteRenderer != null && spriteRenderer.sprite != null)
			{
				Vector3 spriteSize = spriteRenderer.sprite.bounds.size;
				Vector3 scale = spriteRenderer.transform.lossyScale;
				int autoWidth = Mathf.Max(1, Mathf.CeilToInt(Mathf.Abs(spriteSize.x*scale.x)));
				int autoHeight = Mathf.Max(1, Mathf.CeilToInt(Mathf.Abs(spriteSize.y*scale.y)));
				return new Vector2Int(autoWidth, autoHeight);
			}

			Debug.LogWarning($"[ItemPropertyPlaceable] AutoCalculateSize is true, but '{PlaceablePrefab.name}' has no usable Collider2D or SpriteRenderer. Falling back to ManualGridSize.");
		}

		// 3. Enforce a minimum 1x1 footprint
		return new Vector2Int(Mathf.Max(1, ManualGridSize.x), Mathf.Max(1, ManualGridSize.y));
	}

	private static Vector2 GetColliderLocalSize(Collider2D collider)
	{
		switch (collider)
		{
		case BoxCollider2D box:
			return box.size;
		case CapsuleCollider2D capsule:
			return capsule.size;
		case CircleCollider2D circle:
			float diameter = circle.radius*2f;
			return new Vector2(diameter, diameter);
		case PolygonCollider2D polygon when polygon.points != null && polygon.points.Length > 0:
			Vector2 min = polygon.points[0];
			Vector2 max = polygon.points[0];
			for (int i = 1; i < polygon.points.Length; i++)
			{
				min = Vector2.Min(min, polygon.points[i]);
				max = Vector2.Max(max, polygon.points[i]);
			}
			return max - min;
		default:
			return Vector2.zero;
		}
	}
}
