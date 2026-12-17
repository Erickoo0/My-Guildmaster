using System;
using UnityEngine;
/// <summary>
/// Calendar month/season filter used by <see cref="RequirementDate"/> (1-based values match <see cref="WorldTimeCalendar"/>).
/// </summary>
public enum CalendarMonth
{
	Any = 0,
	Spring = 1,
	Summer = 2,
	Fall = 3,
	Winter = 4
}

/// <summary>
/// Comparison behavior for <see cref="RequirementDate"/>.
/// </summary>
public enum DateComparisonMode
{
	ExactDate,
	OnOrAfterDate
}

/// <summary>
/// Reusable requirement that checks the current in-game calendar date derived from <see cref="WorldTime.CurrentWorldTime"/>.
/// Supports exact dates, recurring seasonal/annual dates (leave Year/Month/Day at 0 or Any), and on-or-after date gates.
/// Works across <see cref="CutsceneTrigger"/>, <see cref="NpcOverrideStateSo"/>, <see cref="DialogueNode"/>, <see cref="DialogueOption"/>, and <see cref="QuestSo"/>.
/// </summary>
[Serializable]
public class RequirementDate : Requirement
{
	[Tooltip("ExactDate matches only the configured fields; OnOrAfterDate passes starting on that date and onward.")]
	public DateComparisonMode comparisonMode = DateComparisonMode.ExactDate;

	[Tooltip("Set to 0 to match any year (e.g., annual festivals). Default WorldTime start year is 2026.")]
	[Min(0)] public int requiredYear = 0;

	[Tooltip("Set to Any to match any season/month.")]
	public CalendarMonth requiredMonth = CalendarMonth.Any;

	[Tooltip("1-based day of the month (1-10). Set to 0 to match any day.")]
	[Range(0, WorldTimeConstants.DaysInMonth)]
	public int requiredDay = 0;

	public override bool IsMet(GameObject context = null)
	{
		if (!WorldTime.HasInitializedTime)
			return false;

		// 1. Derive 1-based calendar fields directly from WorldTime so evaluation never depends on listener order
		int totalDaysPassed = Mathf.Max(0, WorldTime.CurrentWorldTime.Days);
		int currentDay = (totalDaysPassed%WorldTimeConstants.DaysInMonth) + 1;
		int currentMonth = ((totalDaysPassed/WorldTimeConstants.DaysInMonth)%WorldTimeConstants.MonthsInYear) + 1;
		int currentYear = (totalDaysPassed/(WorldTimeConstants.DaysInMonth*WorldTimeConstants.MonthsInYear)) + 1;

		// 2. Evaluate exact match against every configured (non-zero / non-Any) field
		if (comparisonMode == DateComparisonMode.ExactDate)
		{
			if (requiredYear > 0 && currentYear != requiredYear)
				return false;

			if (requiredMonth != CalendarMonth.Any && currentMonth != (int)requiredMonth)
				return false;

			if (requiredDay > 0 && currentDay != requiredDay)
				return false;

			return true;
		}

		// 3. Evaluate on-or-after comparison using total calendar days (wildcards inherit the current period)
		int targetYear = requiredYear > 0 ? requiredYear : currentYear;
		int targetMonth = requiredMonth != CalendarMonth.Any
			? (int)requiredMonth
			: (requiredYear > 0 ? 1 : currentMonth);
		int targetDay = requiredDay > 0 ? requiredDay : 1;

		int currentDateNumber = ToDateNumber(currentYear, currentMonth, currentDay);
		int targetDateNumber = ToDateNumber(targetYear, targetMonth, targetDay);
		return currentDateNumber >= targetDateNumber;
	}

	public override string GetProgressText(GameObject context = null)
	{
		string monthText = requiredMonth != CalendarMonth.Any ? requiredMonth.ToString() : "Any Season";
		string dayText = requiredDay > 0 ? $"Day {requiredDay}" : "Any Day";
		string yearText = requiredYear > 0 ? $", Year {requiredYear}" : string.Empty;
		string prefix = comparisonMode == DateComparisonMode.OnOrAfterDate ? "On or after " : string.Empty;

		return $"{prefix}{monthText} {dayText}{yearText}";
	}

	private static int ToDateNumber(int year, int month, int day)
	{
		int daysPerYear = WorldTimeConstants.DaysInMonth*WorldTimeConstants.MonthsInYear;
		return (year*daysPerYear) + ((month - 1)*WorldTimeConstants.DaysInMonth) + (day - 1);
	}
}
