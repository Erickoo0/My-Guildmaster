using System.Collections.Generic;
using UnityEngine;
/// <summary>
/// Global runtime lookup registry mapping PointOfInterest IDs to active scene instances.
/// </summary>
public static class POIRegistry
{
	public static readonly Dictionary<string, PointOfInterest> POIRegistryDict = new Dictionary<string, PointOfInterest>();

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void ResetRegistry() => POIRegistryDict.Clear();

	#region REGISTRATION

	/// <summary>
	/// Registers a PointOfInterest by its ID if not already occupied by another active instance.
	/// </summary>
	public static void Add(PointOfInterest POI)
	{
		if (POI == null || string.IsNullOrEmpty(POI.ID)) return;

		if (POIRegistryDict.TryGetValue(POI.ID, out PointOfInterest existingPOI))
		{
			// Ignore harmless re-registration of the same POI instance
			if (existingPOI == POI) return;

			// Replace stale destroyed references if any remained registered
			if (existingPOI == null)
			{
				POIRegistryDict[POI.ID] = POI;
				return;
			}

			Debug.LogWarning($"[POIRegistry] Duplicate ID '{POI.ID}'.");
			return;
		}

		POIRegistryDict.Add(POI.ID, POI);
	}

	/// <summary>
	/// Unregisters a PointOfInterest if it is currently the registered instance for its ID.
	/// </summary>
	public static void Remove(PointOfInterest POI)
	{
		if (POI == null || string.IsNullOrEmpty(POI.ID)) return;

		if (POIRegistryDict.TryGetValue(POI.ID, out PointOfInterest registeredPoi) && registeredPoi == POI)
			POIRegistryDict.Remove(POI.ID);
	}

	#endregion

	#region QUERIES

	/// <summary>
	/// Returns true if this exact POI instance is currently registered under its ID.
	/// </summary>
	public static bool IsRegistered(PointOfInterest POI)
	{
		if (POI == null || string.IsNullOrEmpty(POI.ID))
			return false;

		return POIRegistryDict.TryGetValue(POI.ID, out PointOfInterest registeredPoi) && registeredPoi == POI;
	}

	/// <summary>
	/// Returns true if the given ID is already registered by a different active PointOfInterest instance.
	/// </summary>
	public static bool IsIDTakenByOther(string id, PointOfInterest requester)
	{
		if (string.IsNullOrEmpty(id))
			return false;

		return POIRegistryDict.TryGetValue(id, out PointOfInterest registeredPoi)
			&& registeredPoi != null
			&& registeredPoi != requester;
	}

	/// <summary>
	/// Resolves an ordered list of PointOfInterest instances from the requested IDs.
	/// </summary>
	public static List<PointOfInterest> GetPOIByIDs(List<string> ids)
	{
		List<PointOfInterest> orderedResults = new List<PointOfInterest>();
		if (ids == null) return orderedResults;

		foreach (string id in ids)
		{
			if (string.IsNullOrEmpty(id)) continue;

			if (POIRegistryDict.TryGetValue(id, out PointOfInterest foundPOI) && foundPOI != null)
				orderedResults.Add(foundPOI);
			else
				Debug.LogWarning($"[POIRegistry] Could not find POI with ID '{id}'.");
		}

		return orderedResults;
	}

	/// <summary>
	/// Retrieves a single registered PointOfInterest by ID, or null if not found.
	/// </summary>
	public static PointOfInterest GetPOIByID(string ID)
	{
		if (string.IsNullOrEmpty(ID)) return null;

		if (POIRegistryDict.TryGetValue(ID, out PointOfInterest foundPOI) && foundPOI != null)
			return foundPOI;

		Debug.LogWarning($"[POIRegistry] Could not find POI with ID '{ID}'.");
		return null;
	}

	#endregion
}
