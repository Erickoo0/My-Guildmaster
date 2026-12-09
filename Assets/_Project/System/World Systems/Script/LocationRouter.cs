using System.Collections.Generic;
using UnityEngine;
/// <summary>
/// Finds the shortest sequence of teleporter POIs between two <see cref="GameLocationSo"/> assets using breadth-first search.
/// </summary>
public static class LocationRouter
{
	/// <summary>
	/// Calculates the shortest path of teleporter POIs between two locations
	/// and returns the next teleporter POI the entity should walk to.
	/// </summary>
	public static PointOfInterest GetNextTransitNode(GameLocationSo startLocation, GameLocationSo targetLocation)
	{
		if (startLocation == null || targetLocation == null || startLocation == targetLocation)
			return null;

		// 1. Initialize BFS frontier and visited location set
		Queue<(GameLocationSo location, PointOfInterest firstTransit)> queue = new Queue<(GameLocationSo, PointOfInterest)>();
		HashSet<GameLocationSo> visited = new HashSet<GameLocationSo>();

		queue.Enqueue((startLocation, null));
		visited.Add(startLocation);

		// 2. Explore connected locations through registered teleporter POIs
		while (queue.Count > 0)
		{
			(GameLocationSo currentLocation, PointOfInterest firstTransit) = queue.Dequeue();

			if (currentLocation == targetLocation)
				return firstTransit;

			foreach (KeyValuePair<string, PointOfInterest> kvp in POIRegistry.POIRegistryDict)
			{
				PointOfInterest poi = kvp.Value;
				if (poi == null || poi.Location != currentLocation || string.IsNullOrEmpty(poi.TeleportPOI))
					continue;

				PointOfInterest targetDoor = POIRegistry.GetPOIByID(poi.TeleportPOI);
				if (targetDoor == null || targetDoor.Location == null || visited.Contains(targetDoor.Location))
					continue;

				visited.Add(targetDoor.Location);

				// Preserve the very first teleporter step along this path
				PointOfInterest pathInitiator = firstTransit == null ? poi : firstTransit;
				queue.Enqueue((targetDoor.Location, pathInitiator));
			}
		}

		Debug.LogWarning($"[LocationRouter] Could not find a route from {startLocation} to {targetLocation}. Are they connected?");
		return null;
	}
}
