using System;
using UnityEngine;
using Object = UnityEngine.Object;

/// <summary>
/// Spawns a temporary terrain prefab (such as a barrier or wall) at the payload's TargetPosition.
/// </summary>
[Serializable]
public class EffectSpawnTerrain : Effect
{
	[field: SerializeField] public GameObject Prefab { get; private set; }
	[field: SerializeField] public float Duration { get; private set; } = 5f;
	[field: SerializeField] public float HpMax { get; private set; } = 50f;

	public override bool Execute(EffectPayload payload)
	{
		if (Prefab == null) return false;

		// 1. Spawn the terrain prefab at the target position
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
