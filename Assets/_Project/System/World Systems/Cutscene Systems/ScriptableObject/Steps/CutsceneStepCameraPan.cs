using System;
using System.Collections;
using DG.Tweening;
using UnityEngine;
/// <summary>
/// Cutscene step that redirects Cinemachine to the cutscene camera anchor and pans (or snaps) it to a target POI.
/// Set <see cref="_duration"/> to 0 to snap immediately behind a black screen.
/// </summary>
[Serializable]
public class CutsceneStepCameraPan : CutsceneStep
{
	[HierarchySelector(typeof(PointOfInterest))]
	[SerializeField] private string _targetPOI;

	[Tooltip("Pan duration in seconds. Set to 0 to snap immediately (e.g., while faded to black).")]
	[SerializeField, Min(0f)] private float _duration = 2f;
	[SerializeField] private Ease _ease = Ease.InOutSine;
	[SerializeField] private bool _waitForCompletion = true;

	[Tooltip("Optional: disable CinemachineConfiner2D while panning across zone boundaries. Re-enabled on camera reset.")]
	[SerializeField] private bool _disableConfiner = false;

	public override IEnumerator Execute(CutsceneContext context)
	{
		if (CameraManager.Instance == null || context == null || context.CameraTarget == null)
			yield break;

		// 1. Resolve destination POI from the runtime POIRegistry
		PointOfInterest destination = POIRegistry.GetPOIByID(_targetPOI);
		if (destination == null)
			yield break;

		// 2. Optionally disable camera confiner bounds for cross-zone pans
		if (_disableConfiner)
			CameraManager.Instance.SetConfinerEnabled(false);

		// 3. On first camera takeover, seed the anchor at the active camera target so smooth pans start without jumping
		if (!context.IsCameraRedirected)
		{
			Vector3 startPos = _duration > 0f
				? CameraManager.Instance.CurrentCameraPosition
				: destination.transform.position;

			context.CameraTarget.position = new Vector3(startPos.x, startPos.y, 0f);
			CameraManager.Instance.SetFollowTarget(context.CameraTarget);
			context.IsCameraRedirected = true;
		}

		// 4. Snap or tween the cutscene camera anchor to the target POI
		Tween panTween = context.Manager.MoveCameraTarget(destination.transform.position, _duration, _ease);
		if (_waitForCompletion && panTween != null)
			yield return panTween.WaitForCompletion();
	}
}
