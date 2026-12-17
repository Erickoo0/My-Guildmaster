using System;
using UnityEngine;
/// <summary>
/// Advances the in-game world clock and broadcasts minute-level time updates via EventBus.
/// </summary>
public class WorldTime : MonoBehaviour, ISaveable
{
	[Header("Day Length")]
	[SerializeField] private float dayLengthInMinutes = 10f;
	[SerializeField, HideInInspector] private float dayLength; // Real-time seconds for a full in-game day

	[Header("Starting Date & Time")]
	[SerializeField, Range(0, 23)] private int startHour = 8;
	[SerializeField, Min(1)] private int startDay = 1;
	[SerializeField, Min(1)] private int startMonth = 1;
	[SerializeField, Min(1)] private int startYear = 2026;

	private TimeSpan _currentTime;
	private float _minuteAccumulator;
	public static TimeSpan CurrentWorldTime { get; private set; }
	public static bool HasInitializedTime { get; private set; }
	public static bool IsTimePaused { get; private set; }

	public int LoadPriority => 0;

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void ResetStatics()
	{
		CurrentWorldTime = TimeSpan.Zero;
		HasInitializedTime = false;
		IsTimePaused = false;
	}

	#region UNITY_LIFECYCLE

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
		if (PauseManager.IsGamePaused || IsTimePaused || dayLength <= 0f)
			return;

		// Convert elapsed real seconds into in-game minutes
		float gameMinutesPassed = Time.deltaTime*(WorldTimeConstants.MinutesInDay/dayLength);
		_minuteAccumulator += gameMinutesPassed;

		// Advance the clock and broadcast whenever at least one full in-game minute has accumulated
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
		IsTimePaused = false;
	}

#if UNITY_EDITOR
	private void OnValidate()
	{
		dayLengthInMinutes = Mathf.Max(0.1f, dayLengthInMinutes);
		startDay = Mathf.Clamp(startDay, 1, WorldTimeConstants.DaysInMonth);
		startMonth = Mathf.Clamp(startMonth, 1, WorldTimeConstants.MonthsInYear);
		startYear = Mathf.Max(1, startYear);
		RecalculateDayLength();

		if (!Application.isPlaying)
		{
			WorldLight lightSystem = FindFirstObjectByType<WorldLight>();
			if (lightSystem != null)
				lightSystem.RefreshLights();
		}
	}
#endif

	#endregion

	#region PUBLIC_API

	public static void SetTimePaused(bool isPaused) => IsTimePaused = isPaused;

	/// <summary>
	/// Returns the normalized [0, 1) time-of-day preview percentage for Editor lighting previews.
	/// </summary>
	public float GetPreviewPercent()
	{
		return startHour/24f;
	}

	#endregion

	#region SAVE_LOAD

	/// <summary>
	/// Stores the current world clock ticks and sub-minute accumulator in <paramref name="saveData"/>.
	/// </summary>
	public void PopulateSaveData(SaveData saveData)
	{
		if (saveData == null)
			return;

		saveData.WorldTimeTicks = _currentTime.Ticks;
		saveData.WorldTimeMinuteAccumulator = _minuteAccumulator;
	}

	/// <summary>
	/// Restores world time from <paramref name="saveData"/>, syncs the calendar silently, and broadcasts the restored time.
	/// </summary>
	public void LoadFromSaveData(SaveData saveData)
	{
		if (saveData == null)
			return;

		// 1. Restore world time and partial-minute accumulator
		_currentTime = new TimeSpan(Math.Max(0L, saveData.WorldTimeTicks));
		_minuteAccumulator = Mathf.Max(0f, saveData.WorldTimeMinuteAccumulator);
		CurrentWorldTime = _currentTime;
		HasInitializedTime = true;

		// 2. Silently sync calendar day tracking first so broadcasting time below does not fire a fake day rollover
		if (WorldTimeCalendar.Instance != null)
			WorldTimeCalendar.Instance.SyncCalendarSilent(_currentTime);

		// 3. Broadcast restored time so WorldLight, WorldTimeUI, and NPC schedules sync
		EventBus.RequestUpdateWorldTime(this, _currentTime);
	}

	#endregion

	#region PRIVATE_HELPERS

	private void RecalculateDayLength()
	{
		dayLength = Mathf.Max(0.1f, dayLengthInMinutes)*60f;
	}

	private void SetupTime()
	{
		// Compute total elapsed days from configured 1-based starting date
		int clampedYear = Mathf.Max(1, startYear);
		int clampedMonth = Mathf.Clamp(startMonth, 1, WorldTimeConstants.MonthsInYear);
		int clampedDay = Mathf.Clamp(startDay, 1, WorldTimeConstants.DaysInMonth);

		int totalDays = ((clampedYear - 1)*(WorldTimeConstants.MonthsInYear*WorldTimeConstants.DaysInMonth))
			+ ((clampedMonth - 1)*WorldTimeConstants.DaysInMonth)
			+ (clampedDay - 1);

		// Initialize world clock and notify all time listeners
		_currentTime = TimeSpan.FromDays(totalDays) + TimeSpan.FromHours(startHour);
		CurrentWorldTime = _currentTime;
		HasInitializedTime = true;
		EventBus.RequestUpdateWorldTime(this, _currentTime);
	}

	#endregion
}
