using System;
using System.Collections;
using UnityEngine;
/// <summary>
/// Cutscene step that sets a boolean <see cref="GameFlagSo"/> via <see cref="GameFlagManager"/>
/// (e.g., setting Flag_Boat_Arrived = true during the fade-to-black arrival transition).
/// </summary>
[Serializable]
public class CutsceneStepSetGameFlag : CutsceneStep
{
	[SerializeField] private GameFlagSo _flag;
	[SerializeField] private bool _state = true;

	public override IEnumerator Execute(CutsceneContext context)
	{
		if (_flag == null)
			yield break;

		if (GameFlagManager.Instance != null)
			GameFlagManager.Instance.SetGameFlag(_flag, _state);
		else
			Debug.LogWarning("[CutsceneStepSetGameFlag] GameFlagManager.Instance is null.");

		yield break;
	}
}
