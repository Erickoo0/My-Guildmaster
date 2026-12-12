using System;
using UnityEngine;
using Object = UnityEngine.Object;

/// <summary>
/// Spawns a temporary terrain prefab (such as a barrier or wall) at the payload's TargetPosition.
/// </summary>
[Serializable]
public class EffectSpawnTerrain : Effect
{
	[Header("References")]
	[field: SerializeField] public GameObject Prefab { get; private set; }

	[Header("Terrain Settings")]
	[field: SerializeField] public float Duration { get; private set; } = 5f;
	[field: SerializeField] public float HpMax { get; private set; } = 50f;

	/// <summary>
	/// Instantiates and configures the temporary terrain prefab at the payload's TargetPosition.
	/// </summary>
	public override bool Execute(EffectPayload payload)
	{
		if (Prefab == null) return false;

		// 1. Spawn the terrain prefab at the target Position
		GameObject terrainInstance = Object.Instantiate(Prefab, payload.TargetPosition, Quaternion.identity);

		// 2. Initialize terrain health, lifetime, and orientation
		if (terrainInstance.TryGetComponent(out Terrain terrainComponent))
		{
			terrainComponent.Setup(payload.HitDirection, HpMax, Duration);
			return true;
		}

		// 3. Clean up the orphaned instance if the prefab lacks a Terrain component
		Debug.LogError($"[EffectSpawnTerrain] Prefab '{Prefab.name}' does not have a Terrain component.");
		Object.Destroy(terrainInstance);
		return false;
	}

	/// <summary>
	/// Returns a clone of this terrain spawn effect.
	/// </summary>
	public override Effect Clone()
	{
		return new EffectSpawnTerrain
		{
			Prefab = Prefab,
			Duration = Duration,
			HpMax = HpMax
		};
	}
}
