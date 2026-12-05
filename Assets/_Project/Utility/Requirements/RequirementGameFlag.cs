using System;
using UnityEngine;
/// <summary>
/// Requirement that checks whether a <see cref="GameFlagSo"/> matches the expected boolean state.
/// </summary>
[Serializable]
public class RequirementGameFlag : Requirement
{
	public GameFlagSo requiredGameFlag;
	public bool requiredState = true;

	public override bool IsMet(GameObject context = null)
	{
		if (requiredGameFlag == null || GameFlagManager.Instance == null)
			return false;

		bool currentState = GameFlagManager.Instance.GetGameFlag(requiredGameFlag);
		return currentState == requiredState;
	}
}
