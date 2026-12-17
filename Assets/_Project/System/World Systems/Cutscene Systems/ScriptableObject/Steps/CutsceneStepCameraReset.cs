using System;
using System.Collections;
using DG.Tweening;
using UnityEngine;
/// <summary>
/// Cutscene step that optionally pans the camera back to the player and restores Cinemachine tracking to the player.
/// Set <see cref="_duration"/> to 0 for an instant reset (ideal behind a fade-to-black).
/// </summary>
[Serializable]
public class CutsceneStepCameraReset : CutsceneStep
{
	[Tooltip("Optional pan duration back to the player before restoring tracking. Set to 0 for instant reset.")]
	[SerializeField, Min(0f)] private float _duration = 0f;
	[SerializeField] private Ease _ease = Ease.InOutSine;

	public override IEnumerator Execute(CutsceneContext context)
	{
		if (CameraManager.Instance == null || context == null)
			yield break;

		// 1. Optionally glide smoothly back to the player's current position first
		if (_duration > 0f && context.IsCameraRedirected && context.Player != null && context.CameraTarget != null)
		{
			Tween returnTween = context.Manager.MoveCameraTarget(context.Player.transform.position, _duration, _ease);
			if (returnTween != null)
				yield return returnTween.WaitForCompletion();
		}

		// 2. Kill any active pan tween and restore Cinemachine tracking + confiner back to the player
		context.Manager.KillCameraTween();
		CameraManager.Instance.ResetFollowTargetToPlayer();
		context.IsCameraRedirected = false;
	}
}
