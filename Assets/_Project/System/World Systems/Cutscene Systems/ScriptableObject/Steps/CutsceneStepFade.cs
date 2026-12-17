using System;
using System.Collections;
using UnityEngine;
/// <summary>
/// Fade operations supported by <see cref="CutsceneStepFade"/>.
/// </summary>
public enum CutsceneFadeAction
{
	FadeOut,
	FadeIn,
	SetBlackInstant,
	SetClearInstant
}

/// <summary>
/// Cutscene step that fades the screen to/from black or snaps the fade overlay instantly via <see cref="FadeController"/>.
/// </summary>
[Serializable]
public class CutsceneStepFade : CutsceneStep
{
	[SerializeField] private CutsceneFadeAction _action = CutsceneFadeAction.FadeOut;
	[Tooltip("Duration in seconds for FadeOut/FadeIn. Leave negative (-1) to use FadeController's default fadeTime.")]
	[SerializeField] private float _durationOverride = -1f;

	public override IEnumerator Execute(CutsceneContext context)
	{
		if (FadeController.Instance == null)
		{
			Debug.LogWarning("[CutsceneStepFade] FadeController.Instance is null.");
			yield break;
		}

		switch (_action)
		{
			case CutsceneFadeAction.FadeOut:
				yield return FadeController.Instance.FadeOut(_durationOverride);
				break;

			case CutsceneFadeAction.FadeIn:
				yield return FadeController.Instance.FadeIn(_durationOverride);
				break;

			case CutsceneFadeAction.SetBlackInstant:
				FadeController.Instance.SetBlackInstant();
				break;

			case CutsceneFadeAction.SetClearInstant:
				FadeController.Instance.SetClearInstant();
				break;
		}
	}
}
