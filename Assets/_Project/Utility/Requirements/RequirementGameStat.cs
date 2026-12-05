using System;
using UnityEngine;
/// <summary>
/// Requirement that checks whether a <see cref="GameStatSo"/> meets or equals a target integer value.
/// </summary>
[Serializable]
public class RequirementGameStat : Requirement
{
	public GameStatSo requiredGameStat;
	public int requiredMinimumValue;
	public bool requireEqualValue = false;

	public override bool IsMet(GameObject context = null)
	{
		if (requiredGameStat == null || GameFlagManager.Instance == null)
			return false;

		int currentValue = GameFlagManager.Instance.GetGameStat(requiredGameStat);
		return requireEqualValue
			? currentValue == requiredMinimumValue
			: currentValue >= requiredMinimumValue;
	}

	public override string GetProgressText(GameObject context = null)
	{
		int currentValue = (requiredGameStat != null && GameFlagManager.Instance != null)
			? GameFlagManager.Instance.GetGameStat(requiredGameStat)
			: 0;

		return $"{currentValue} / {requiredMinimumValue}";
	}
}
