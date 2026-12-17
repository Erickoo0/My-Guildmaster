using System;
using System.Collections;
using UnityEngine;
/// <summary>
/// Cutscene step that walks the player smoothly toward a target <see cref="PointOfInterest"/>
/// using real walk animations and physics movement, with a safety timeout so collisions never softlock playback.
/// Chain multiple steps to walk around corners (e.g., stepping out of the boat washroom onto the deck).
/// </summary>
[Serializable]
public class CutsceneStepMovePlayer : CutsceneStep
{
	[HierarchySelector(typeof(PointOfInterest))]
	[SerializeField] private string _targetPOI;

	[SerializeField, Min(0.02f)] private float _arrivalDistance = 0.15f;
	[Tooltip("Safety timeout in seconds; snaps the player to the destination if blocked so cutscenes never softlock.")]
	[SerializeField, Min(0.5f)] private float _maxDuration = 10f;
	[SerializeField] private bool _updateLocationOnArrival = true;

	public override IEnumerator Execute(CutsceneContext context)
	{
		if (context == null || context.Player == null)
			yield break;

		// 1. Resolve destination POI from POIRegistry
		PointOfInterest destination = POIRegistry.GetPOIByID(_targetPOI);
		if (destination == null)
			yield break;

		// 2. Walk steadily toward the destination POI until within arrival distance or timeout expires
		Vector3 targetPosition = destination.transform.position;
		float elapsed = 0f;

		while (elapsed < _maxDuration)
		{
			Vector2 delta = (Vector2)targetPosition - (Vector2)context.Player.transform.position;
			if (delta.magnitude <= _arrivalDistance)
				break;

			context.Player.SetCutsceneMoveDirection(delta.normalized);
			elapsed += Time.deltaTime;
			yield return null;
		}

		// 3. Stop movement and snap cleanly to the destination POI
		context.Player.SetCutsceneMoveDirection(Vector2.zero);

		if (elapsed >= _maxDuration)
			Debug.LogWarning($"[CutsceneStepMovePlayer] Timed out walking player to POI '{_targetPOI}'. Snapping to target.");

		context.Player.transform.position = targetPosition;
		if (PlayerStatsManager.Instance != null)
			PlayerStatsManager.Instance.transform.position = targetPosition;

		// 4. Face the POI's configured direction and optionally update LocationManager
		context.Player.EntityAnimator?.FaceDirection(destination.lookDirection);

		if (_updateLocationOnArrival && destination.Location != null && LocationManager.Instance != null)
			LocationManager.Instance.UpdateLocation(destination.Location);
	}
}
