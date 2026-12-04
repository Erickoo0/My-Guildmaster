using System.Collections.Generic;
using UnityEngine;
/// <summary>
/// Represents a scene dungeon zone, collecting its child spawn points and registering itself by <see cref="GameLocationSo"/>.
/// </summary>
public class DungeonZone : MonoBehaviour
{
	public GameLocationSo zoneLocation;
	[HideInInspector] public List<Transform> enemySpawnPoints = new List<Transform>();

	/// <summary>
	/// Global lookup mapping active dungeon <see cref="GameLocationSo"/> assets to their scene <see cref="DungeonZone"/>.
	/// </summary>
	public static Dictionary<GameLocationSo, DungeonZone> Registry { get; } = new Dictionary<GameLocationSo, DungeonZone>();

	private void Awake()
	{
		// 1. Register this zone under its configured GameLocationSo
		if (zoneLocation != null)
			Registry[zoneLocation] = this;
		else
			Debug.LogWarning($"[DungeonZone] {gameObject.name} has no GameLocationSo assigned.");

		// 2. Collect all spawn point transforms from the SpawnPoints child container
		enemySpawnPoints.Clear();
		Transform container = transform.Find("SpawnPoints");
		if (container != null)
		{
			foreach (Transform point in container)
				enemySpawnPoints.Add(point);
		} else
		{
			Debug.LogError($"[DungeonZone] {gameObject.name} is missing a child named 'SpawnPoints'!");
		}
	}

	private void OnDestroy()
	{
		if (zoneLocation != null && Registry.TryGetValue(zoneLocation, out DungeonZone registered) && registered == this)
			Registry.Remove(zoneLocation);
	}

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void ResetStatics() => Registry.Clear();
}
