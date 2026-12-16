using System;
using Unity.Cinemachine;
using UnityEngine;
/// <summary>
/// Updates Cinemachine 2D confiner bounds/zoom on location changes,
/// and provides APIs for cutscenes to redirect camera tracking targets, toggle confiner bounds,
/// and trigger camera shake via a <see cref="CinemachineImpulseSource"/>.
/// </summary>
public class CameraManager : MonoBehaviour
{
	[Header("References")]
	[SerializeField] private CinemachineConfiner2D _confiner;
	[SerializeField] private CinemachineCamera _camera;
	[SerializeField] private CinemachineImpulseSource _impulseSource;

	[Header("Location Bounds")]
	[SerializeField] private LocationData[] _locationBounds;

	private Transform _defaultFollowTarget;

	public static CameraManager Instance { get; private set; }

	public Vector3 CurrentCameraPosition => _camera != null && _camera.Target.TrackingTarget != null
		? _camera.Target.TrackingTarget.transform.position
		: (_camera != null ? _camera.transform.position : Vector3.zero);

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void ResetStatics() => Instance = null;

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

	#region UNITY_LIFECYCLE

	private void Awake()
	{
		if (Instance != null && Instance != this)
		{
			Destroy(this);
			return;
		}

		Instance = this;

		if (_impulseSource == null)
			_impulseSource = GetComponent<CinemachineImpulseSource>();

		if (_camera != null)
			_defaultFollowTarget = _camera.Target.TrackingTarget;
	}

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

	private void OnDestroy()
	{
		if (Instance == this)
			Instance = null;
	}

	#endregion

	#region PUBLIC_API

	public void SetFollowTarget(Transform target)
	{
		if (_camera == null || target == null)
			return;

		_camera.Target.TrackingTarget = target;
	}

	public void ResetFollowTargetToPlayer()
	{
		if (_camera == null)
			return;

		if (_defaultFollowTarget == null)
		{
			GameObject player = GameObject.FindGameObjectWithTag("Player");
			if (player != null)
				_defaultFollowTarget = player.transform;
		}

		if (_defaultFollowTarget != null)
			_camera.Target.TrackingTarget = _defaultFollowTarget;

		SetConfinerEnabled(true);
	}

	/// <summary>
	/// Enables or disables the Cinemachine 2D confiner (useful for cross-zone cutscene camera pans).
	/// </summary>
	public void SetConfinerEnabled(bool enabled)
	{
		if (_confiner == null)
			return;

		_confiner.enabled = enabled;
		if (enabled)
			_confiner.InvalidateBoundingShapeCache();
	}

	public void ShakeCamera(float intensity = 1f)
	{
		float clampedIntensity = Mathf.Max(0f, intensity);
		if (clampedIntensity <= 0f)
			return;

		if (_impulseSource != null)
			_impulseSource.GenerateImpulse(clampedIntensity);
	}

	#endregion
}
