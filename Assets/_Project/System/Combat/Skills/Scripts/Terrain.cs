using UnityEngine;
/// <summary>
/// Spawned combat terrain object (e.g., ice wall or barrier) with optional health, lifetime, and directional orientation.
/// </summary>
public class Terrain : MonoBehaviour
{
	private SpriteRenderer _spriteRenderer;

	private void Awake()
	{
		_spriteRenderer = GetComponent<SpriteRenderer>();
	}

	/// <summary>
	/// Configures terrain orientation, health pool, and automatic despawn lifetime.
	/// </summary>
	public void Setup(Vector2 lookDirection, float hpMax, float terrainLifetime)
	{
		// 1. Initialize health pool if this terrain is destructible
		if (TryGetComponent(out IStatProvider statProvider) && statProvider.EntityHealth != null)
		{
			statProvider.EntityHealth.HpMax = hpMax;
			statProvider.EntityHealth.HpCurrent = hpMax;
		}

		// 2. Schedule despawn when a positive lifetime is provided
		if (terrainLifetime > 0f)
			Destroy(gameObject, terrainLifetime);

		// 3. Orient the terrain sprite along the cast direction
		HandleRotationAndFlipping(lookDirection);
	}

	private void HandleRotationAndFlipping(Vector2 direction)
	{
		// 1. Rotate the transform to face the cast direction
		float angle = Mathf.Atan2(direction.y, direction.x)*Mathf.Rad2Deg;
		transform.rotation = Quaternion.AngleAxis(angle, Vector3.forward);

		// 2. Flip vertically when facing left so the sprite stays upright
		if (_spriteRenderer != null)
			_spriteRenderer.flipY = direction.x < 0f;
	}
}
