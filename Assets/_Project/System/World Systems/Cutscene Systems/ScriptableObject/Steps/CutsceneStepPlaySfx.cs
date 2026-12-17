using System;
using System.Collections;
using UnityEngine;
/// <summary>
/// Cutscene step that plays a one-shot <see cref="SoundCueSo"/> through <see cref="AudioManager"/> (e.g., boat horn).
/// </summary>
[Serializable]
public class CutsceneStepPlaySfx : CutsceneStep
{
	[SerializeField] private SoundCueSo _soundCue;

	public override IEnumerator Execute(CutsceneContext context)
	{
		if (_soundCue == null)
			yield break;

		if (AudioManager.Instance != null)
			AudioManager.Instance.PlaySfx(_soundCue);
		else
			Debug.LogWarning("[CutsceneStepPlaySfx] AudioManager.Instance is null.");

		yield break;
	}
}
