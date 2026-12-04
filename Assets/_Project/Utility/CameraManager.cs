using System;
using Unity.Cinemachine;
using UnityEngine;
/// <summary>
/// Updates the Cinemachine 2D confiner bounds and orthographic zoom whenever the active game location changes.
/// </summary>
public class CameraManager : MonoBehaviour
{
	[Header("References")]
	[SerializeField] private CinemachineConfiner2D _confiner;
	[SerializeField] private CinemachineCamera _camera;

	[Header("Location Bounds")]
	[SerializeField] private LocationData[] _locationBounds;

	#region EVENT_HANDLERS

	private void HandleLocationChanged(GameLocationSo location)
	{
		if (location == null)
			return;

		LocationData locationData = GetLocationData(location);
		if (locationData == null)
		{
			Debug.LogWarning($"No camera data found for location: {location}");
			return;
		}

		// 1. Update camera bounds
		if (_confiner != null)
		{
			_confiner.BoundingShape2D = locationData.Bounds;
			_confiner.InvalidateBoundingShapeCache();
		}

		// 2. Update camera zoom
		if (_camera != null)
			_camera.Lens.OrthographicSize = locationData.ZoomLevel;
	}

	#endregion

	#region HELPERS

	private LocationData GetLocationData(GameLocationSo location)
	{
		if (_locationBounds == null || location == null)
			return null;

		for (int i = 0; i < _locationBounds.Length; i++)
		{
			if (_locationBounds[i] != null && _locationBounds[i].Location == location)
				return _locationBounds[i];
		}

		return null;
	}

	#endregion

	/// <summary>
	/// Pairs a <see cref="GameLocationSo"/> with its camera confiner bounds and zoom level.
	/// </summary>
	[Serializable]
	private class LocationData
	{
		public GameLocationSo Location;
		public Collider2D Bounds;
		public float ZoomLevel = 10f;
	}

	#region LIFECYCLE

	private void Start()
	{
		if (LocationManager.Instance == null)
			return;

		LocationManager.Instance.OnLocationChanged += HandleLocationChanged;
		HandleLocationChanged(LocationManager.Instance.CurrentLocation);
	}

	private void OnDisable()
	{
		if (LocationManager.Instance != null)
			LocationManager.Instance.OnLocationChanged -= HandleLocationChanged;
	}

	#endregion
}
