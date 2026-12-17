using System;
using System.Collections;
using UnityEngine;
/// <summary>
/// Cutscene step that pauses sequence progression for a fixed duration in seconds.
/// </summary>
[Serializable]
public class CutsceneStepWait : CutsceneStep
{
	[SerializeField, Min(0f)] private float _duration = 1f;

	public override IEnumerator Execute(CutsceneContext context)
	{
		if (_duration <= 0f)
			yield break;

		yield return new WaitForSeconds(_duration);
	}
}
