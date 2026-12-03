using System;
using UnityEngine;
/// <summary>
/// Advances the in-game world clock and broadcasts minute-level time updates via EventBus.
/// </summary>
public class WorldTime : MonoBehaviour
{
	[SerializeField] private float dayLengthInMinutes = 10f;
	[SerializeField, HideInInspector] private float dayLength; // Real-time seconds for a full in-game day

	[Header("Starting Date & Time")]
	[SerializeField, Range(0, 23)] private int startHour = 8;
	[SerializeField, Min(1)] private int startDay = 1;
	[SerializeField, Min(1)] private int startMonth = 1;
	[SerializeField, Min(1)] private int startYear = 2026;

	private TimeSpan _currentTime;
	private float _minuteAccumulator;

	/// <summary>
	/// The latest world time broadcast by WorldTime. Used by runtime-spawned systems to sync immediately.
	/// </summary>
	public static TimeSpan CurrentWorldTime { get; private set; }
	public static bool HasInitializedTime { get; private set; }

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void ResetStatics()
	{
		CurrentWorldTime = TimeSpan.Zero;
		HasInitializedTime = false;
	}

	#region LIFECYCLE

	private void Awake()
	{
		RecalculateDayLength();
	}

	private void Start()
	{
		SetupTime();
	}

	private void Update()
	{
		if (PauseManager.IsGamePaused || dayLength <= 0f) return;

		// 1. Convert elapsed real seconds into in-game minutes
		float gameMinutesPassed = Time.deltaTime*(WorldTimeConstants.MinutesInDay/dayLength);
		_minuteAccumulator += gameMinutesPassed;

		// 2. Advance the clock and broadcast whenever at least one full in-game minute has accumulated
		if (_minuteAccumulator >= 1f)
		{
			int minutesToAdd = Mathf.FloorToInt(_minuteAccumulator);
			_minuteAccumulator -= minutesToAdd;

			_currentTime += TimeSpan.FromMinutes(minutesToAdd);
			CurrentWorldTime = _currentTime;
			EventBus.RequestUpdateWorldTime(this, _currentTime);
		}
	}

	private void OnDestroy()
	{
		HasInitializedTime = false;
	}

	private void OnValidate()
	{
		dayLengthInMinutes = Mathf.Max(0.1f, dayLengthInMinutes);
		startDay = Mathf.Clamp(startDay, 1, WorldTimeConstants.DaysInMonth);
		startMonth = Mathf.Clamp(startMonth, 1, WorldTimeConstants.MonthsInYear);
		startYear = Mathf.Max(1, startYear);
		RecalculateDayLength();

#if UNITY_EDITOR
		if (!Application.isPlaying)
		{
			WorldLight lightSystem = FindFirstObjectByType<WorldLight>();
			if (lightSystem != null)
				lightSystem.RefreshLights();
		}
#endif
	}

	#endregion

	#region TIME_HELPERS

	/// <summary>
	/// Returns the normalized [0, 1) time-of-day preview percentage for Editor lighting previews.
	/// </summary>
	public float GetPreviewPercent()
	{
		return startHour/24f;
	}

	private void RecalculateDayLength()
	{
		dayLength = Mathf.Max(0.1f, dayLengthInMinutes)*60f;
	}

	private void SetupTime()
	{
		// 1. Compute total elapsed days from configured 1-based starting date
		int clampedYear = Mathf.Max(1, startYear);
		int clampedMonth = Mathf.Clamp(startMonth, 1, WorldTimeConstants.MonthsInYear);
		int clampedDay = Mathf.Clamp(startDay, 1, WorldTimeConstants.DaysInMonth);

		int totalDays = ((clampedYear - 1)*(WorldTimeConstants.MonthsInYear*WorldTimeConstants.DaysInMonth))
			+ ((clampedMonth - 1)*WorldTimeConstants.DaysInMonth)
			+ (clampedDay - 1);

		// 2. Initialize world clock and notify all time listeners
		_currentTime = TimeSpan.FromDays(totalDays) + TimeSpan.FromHours(startHour);
		CurrentWorldTime = _currentTime;
		HasInitializedTime = true;
		EventBus.RequestUpdateWorldTime(this, _currentTime);
	}

	#endregion
}
