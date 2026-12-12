using UnityEngine;
/// <summary>
/// Provides shared stateless helper functions for scene-based object IDs and animated item sprites.
/// </summary>
public static class GlobalHelper
{
	// Controls global frame rate for multi-frame item icon animations
	public static float _animationFPS = 10f;

	/// <summary>
	/// Builds a deterministic identifier from the object's scene name and world XY Position.
	/// </summary>
	public static string GenerateUniqueID(GameObject obj)
	{
		return $"{obj.scene.name}_{obj.transform.position.x}_{obj.transform.position.y}";
	}

	/// <summary>
	/// Returns the current animation frame sprite for <paramref name="itemDataSo"/>, or null if no icons are assigned.
	/// </summary>
	public static Sprite GetAnimatedSprite(ItemDataSo itemDataSo)
	{
		if (itemDataSo == null || itemDataSo.ItemIcon == null || itemDataSo.ItemIcon.Length == 0)
			return null;

		if (itemDataSo.ItemIcon.Length == 1)
			return itemDataSo.ItemIcon[0];

		int frameIndex = Mathf.FloorToInt(Time.time*_animationFPS)%itemDataSo.ItemIcon.Length;
		return itemDataSo.ItemIcon[frameIndex];
	}
}
