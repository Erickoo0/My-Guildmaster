using System;
using System.Collections;
using UnityEngine;
/// <summary>
/// Cutscene step that warps the player to a <see cref="PointOfInterest"/>,
/// syncs <see cref="PlayerStatsManager"/>, updates <see cref="LocationManager"/> (camera bounds & zoom),
/// and orients the player sprite to the POI's look direction.
/// </summary>
[Serializable]
public class CutsceneStepTeleportPlayer : CutsceneStep
{
	[HierarchySelector(typeof(PointOfInterest))]
	[SerializeField] private string _targetPOI;
	[SerializeField] private bool _updateLocation = true;

	public override IEnumerator Execute(CutsceneContext context)
	{
		if (context == null || context.Player == null)
			yield break;

		// 1. Resolve destination POI from POIRegistry
		PointOfInterest destination = POIRegistry.GetPOIByID(_targetPOI);
		if (destination == null)
			yield break;

		// 2. Halt residual movement and warp both player controller and stats anchor
		context.Player.SetCutsceneMoveDirection(Vector2.zero);
		Vector3 targetPosition = destination.transform.position;
		context.Player.transform.position = targetPosition;

		if (PlayerStatsManager.Instance != null)
			PlayerStatsManager.Instance.transform.position = targetPosition;

		// 3. Update active world location so CameraManager updates confiner bounds and zoom
		if (_updateLocation && destination.Location != null && LocationManager.Instance != null)
			LocationManager.Instance.UpdateLocation(destination.Location);

		// 4. Orient sprite to match the destination POI's facing direction
		context.Player.EntityAnimator?.FaceDirection(destination.lookDirection);

		yield break;
	}
}
