using System;
using UnityEngine;
/// <summary>
/// Translates raw WorldTime timestamps into calendar dates (season/month, day, year, formatted time)
/// and broadcasts day-rollover notifications via EventBus.
/// </summary>
public class WorldTimeCalendar : MonoBehaviour
{

	[Header("Month Names")]
	[SerializeField] private string[] monthNames =
	{
		"Spring", "Summer", "Fall", "Winter"
	};

	private int _previousTotalDays = -1;

	public static WorldTimeCalendar Instance { get; private set; }
	public event Action OnCalendarUpdated;

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void ResetStatics()
	{
		Instance = null;
	}

	#region PUBLIC_API

	/// <summary>
	/// Returns a formatted multi-line date and time string for UI display.
	/// </summary>
	public string GetDate()
	{
		return $"{CurrentMonthName}, {CurrentDay}, {CurrentYear}\n{CurrentTime}";
	}

	public void SyncCalendarSilent(TimeSpan time)
	{
		// 1. Update displayed date and time fields
		int totalDaysPassed = UpdateCalendarFields(time);

		// 2. Align _previousTotalDays so the subsequent world time broadcast does not trigger a fake new day
		_previousTotalDays = totalDaysPassed;

		// 3. Refresh calendar UI immediately
		OnCalendarUpdated?.Invoke();
	}

	#endregion

	#region PROPERTIES

	public int CurrentDay { get; private set; }
	public int CurrentMonth { get; private set; }
	public int CurrentYear { get; private set; }
	public string CurrentTime { get; private set; } = string.Empty;

	private string CurrentMonthName
	{
		get
		{
			if (monthNames == null || monthNames.Length == 0) return "Unknown Month";

			int index = Mathf.Abs((CurrentMonth - 1)%monthNames.Length);
			return monthNames[index];
		}
	}

	#endregion

	#region UNITY_LIFECYCLE

	private void Awake()
	{
		if (Instance != null && Instance != this)
		{
			Destroy(gameObject);
			return;
		}
		Instance = this;
	}

	private void OnEnable()
	{
		EventBus.OnWorldTimeChanged += HandleWorldTimeChanged;

		if (WorldTime.HasInitializedTime)
			HandleWorldTimeChanged(this, WorldTime.CurrentWorldTime);
	}

	private void OnDisable()
	{
		EventBus.OnWorldTimeChanged -= HandleWorldTimeChanged;
	}

	private void OnDestroy()
	{
		if (Instance == this)
			Instance = null;
	}

	#endregion

	#region PRIVATE_HELPERS

	private void HandleWorldTimeChanged(object sender, TimeSpan time)
	{
		// 1. Derive 1-based day, month, year, and 24-hour clock string from total elapsed days
		int totalDaysPassed = UpdateCalendarFields(time);

		// 2. Notify UI listeners before broadcasting day-change side effects
		OnCalendarUpdated?.Invoke();

		// 3. Record the starting day on first sync without triggering a false day rollover
		if (_previousTotalDays < 0)
		{
			_previousTotalDays = totalDaysPassed;
			return;
		}

		// 4. Broadcast day rollover whenever the total elapsed day count changes
		if (totalDaysPassed != _previousTotalDays)
		{
			_previousTotalDays = totalDaysPassed;
			NotifyNewDayStarted(sender, time);
		}
	}

	private int UpdateCalendarFields(TimeSpan time)
	{
		int totalDaysPassed = Mathf.Max(0, time.Days);

		CurrentDay = (totalDaysPassed%WorldTimeConstants.DaysInMonth) + 1;
		CurrentMonth = ((totalDaysPassed/WorldTimeConstants.DaysInMonth)%WorldTimeConstants.MonthsInYear) + 1;
		CurrentYear = (totalDaysPassed/(WorldTimeConstants.DaysInMonth*WorldTimeConstants.MonthsInYear)) + 1;
		CurrentTime = time.ToString(@"hh\:mm");

		return totalDaysPassed;
	}

	private void NotifyNewDayStarted(object sender, TimeSpan time)
	{
		EventBus.NotifyDayChanged(sender, time);
	}

	#endregion
}
