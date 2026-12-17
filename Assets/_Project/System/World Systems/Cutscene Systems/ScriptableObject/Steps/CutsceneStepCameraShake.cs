using System;
using System.Collections;
using UnityEngine;
/// <summary>
/// Cutscene step that triggers a Cinemachine camera shake impulse via <see cref="CameraManager"/>.
/// </summary>
[Serializable]
public class CutsceneStepCameraShake : CutsceneStep
{
	[SerializeField, Min(0f)] private float _intensity = 1f;

	public override IEnumerator Execute(CutsceneContext context)
	{
		if (CameraManager.Instance != null)
			CameraManager.Instance.ShakeCamera(_intensity);
		else
			Debug.LogWarning("[CutsceneStepCameraShake] CameraManager.Instance is null.");

		yield break;
	}
}
