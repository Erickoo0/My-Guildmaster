using UnityEngine;
/// <summary>
/// World anchor representing a named destination, work spot, or teleporter door registered in POIRegistry.
/// </summary>
public class PointOfInterest : MonoBehaviour
{
	[Header("Settings")]
	public string ID;
	public GameLocationSo Location;
	[HierarchySelector(typeof(PointOfInterest))]
	public string TeleportPOI;
	public FacingDirection lookDirection;

	public Vector2 Position => transform.position;

	private void OnEnable() => POIRegistry.Add(this);
	private void OnDisable() => POIRegistry.Remove(this);

	/// <summary>
	/// Updates this POI's ID at runtime, safely re-registering it in POIRegistry when active.
	/// </summary>
	public void SetRuntimeID(string newId)
	{
		if (string.IsNullOrEmpty(newId) || ID == newId)
			return;

		// 1. Unregister from the previous ID if this instance was registered
		if (isActiveAndEnabled)
			POIRegistry.Remove(this);

		// 2. Assign the new runtime-unique ID
		ID = newId;

		// 3. Register under the new ID if this POI is active
		if (isActiveAndEnabled)
			POIRegistry.Add(this);
	}
}
