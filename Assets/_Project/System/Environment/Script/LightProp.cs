using System;
using UnityEngine;
using UnityEngine.Rendering.Universal;
/// <summary>
/// Controls a prop's Light2D visibility automatically based on WorldTime hours.
/// </summary>
[RequireComponent(typeof(Light2D))]
public class LightProp : MonoBehaviour
{
	[SerializeField, Range(0, 23)] private int turnOffHour = 6;
	[SerializeField, Range(0, 23)] private int turnOnHour = 20;

	private Light2D _light;

	private void Awake()
	{
		_light = GetComponent<Light2D>();
	}

	private void OnEnable()
	{
		EventBus.OnWorldTimeChanged += HandleTimeUpdate;

		// Sync immediately if spawned or enabled after WorldTime has already initialized
		if (WorldTime.HasInitializedTime)
			HandleTimeUpdate(this, WorldTime.CurrentWorldTime);
	}

	private void OnDisable()
	{
		EventBus.OnWorldTimeChanged -= HandleTimeUpdate;
	}

	private void HandleTimeUpdate(object sender, TimeSpan currentTime)
	{
		if (_light == null) return;

		int currentHour = currentTime.Hours;

		// 1. Handle overnight schedules spanning midnight (e.g., 20:00 to 06:00)
		if (turnOnHour > turnOffHour)
		{
			_light.enabled = currentHour >= turnOnHour || currentHour < turnOffHour;
		} else
		{
			// 2. Handle daytime schedules within the same day (e.g., 06:00 to 20:00)
			_light.enabled = currentHour >= turnOnHour && currentHour < turnOffHour;
		}
	}
}
