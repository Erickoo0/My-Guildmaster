using System;
using UnityEngine;
using UnityEngine.Rendering.Universal;
/// <summary>
/// Drives a global 2D Light color across the day-night cycle using a configured Gradient and WorldTime updates.
/// </summary>
[ExecuteAlways]
[RequireComponent(typeof(Light2D))]
public class WorldLight : MonoBehaviour
{
	[SerializeField] private WorldTime worldTime;
	[SerializeField] private Gradient gradient;

	private Light2D _light2D;

	private void Awake()
	{
		_light2D = GetComponent<Light2D>();
	}

	private void OnEnable()
	{
		if (_light2D == null) _light2D = GetComponent<Light2D>();

		if (Application.isPlaying)
		{
			EventBus.OnWorldTimeChanged += UpdateWorldLight;

			if (WorldTime.HasInitializedTime)
				UpdateWorldLight(this, WorldTime.CurrentWorldTime);
		} else
		{
			RefreshLights();
		}
	}

	private void OnDisable()
	{
		if (Application.isPlaying)
			EventBus.OnWorldTimeChanged -= UpdateWorldLight;
	}

	private void OnValidate()
	{
		RefreshLights();
	}

	/// <summary>
	/// Updates the light color in Edit Mode using WorldTime's starting hour preview.
	/// </summary>
	public void RefreshLights()
	{
		if (_light2D == null) _light2D = GetComponent<Light2D>();
		if (_light2D == null || worldTime == null || gradient == null) return;

		if (!Application.isPlaying)
		{
			float previewTime = worldTime.GetPreviewPercent();
			_light2D.color = gradient.Evaluate(previewTime);
		}
	}

	private void UpdateWorldLight(object sender, TimeSpan time)
	{
		if (_light2D == null || gradient == null) return;

		_light2D.color = gradient.Evaluate(PercentOfDay(time));
	}

	/// <summary>
	/// Converts a cumulative world timestamp into a normalized [0, 1) fraction of the current day.
	/// </summary>
	private float PercentOfDay(TimeSpan time)
	{
		float minutesInCurrentDay = Mathf.Repeat((float)time.TotalMinutes, WorldTimeConstants.MinutesInDay);
		return minutesInCurrentDay/WorldTimeConstants.MinutesInDay;
	}
}
