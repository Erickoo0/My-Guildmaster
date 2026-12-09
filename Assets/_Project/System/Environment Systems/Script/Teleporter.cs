using System.Collections;
using UnityEngine;
/// <summary>
/// Cardinal facing directions used for teleporter arrival orientation.
/// </summary>
public enum TeleportFacing { Up, Down, Left, Right }

/// <summary>
/// Teleports the player to a linked destination teleporter with screen fade transitions and cooldowns.
/// </summary>
public class Teleporter : MonoBehaviour
{
	[Header("References")]
	[SerializeField] private Teleporter targetDestinationTeleporter;

	[Header("Settings")]
	[SerializeField] private GameLocationSo teleporterLocation;
	[SerializeField] private FacingDirection faceDirection;
	[SerializeField] private float teleportCooldown = 1f;

	private float _teleportCooldownTimer;

	#region PUBLIC_API

	public FacingDirection GetFacingDirection() => faceDirection;

	#endregion

	#region LIFECYCLE

	private void Update()
	{
		if (PauseManager.IsGamePaused) return;

		if (_teleportCooldownTimer > 0f)
			_teleportCooldownTimer -= Time.deltaTime;
	}

	private void OnTriggerEnter2D(Collider2D other)
	{
		if (!other.CompareTag("Player") || _teleportCooldownTimer > 0f || other.isTrigger) return;

		if (targetDestinationTeleporter == null)
		{
			Debug.LogWarning($"Teleporter on {gameObject.name} is missing a target destination!");
			return;
		}

		StartCoroutine(TeleportSequence(other));
	}

	#endregion

	#region PRIVATE_HELPERS

	private IEnumerator TeleportSequence(Collider2D other)
	{
		// 1. Freeze player movement and fade out the screen
		ControllerPlayer controller = other.GetComponent<ControllerPlayer>();
		if (FadeController.Instance != null)
		{
			controller.SetCanMove(false);
			yield return FadeController.Instance.FadeOut();
		}

		// 2. Move the player to the destination teleporter
		other.transform.position = targetDestinationTeleporter.transform.position;

		// 3. Notify LocationManager of the destination location
		if (LocationManager.Instance != null && targetDestinationTeleporter.teleporterLocation != null)
			LocationManager.Instance.UpdateLocation(targetDestinationTeleporter.teleporterLocation);

		// 4. Orient the player to the destination facing direction
		controller.EntityAnimator.FaceDirection(targetDestinationTeleporter.GetFacingDirection());

		// 5. Apply cooldown to both teleporters to prevent immediate re-triggering
		SetTeleporterCooldown();
		targetDestinationTeleporter.SetTeleporterCooldown();

		// 6. Display announcement of target location
		EventBus.RequestAnnouncement(targetDestinationTeleporter.teleporterLocation.DisplayName);

		// 7. Wait briefly so the camera catches up to the new position
		yield return new WaitForSeconds(0.1f);

		// 8. Fade the screen back in and restore player movement
		if (FadeController.Instance != null)
		{
			yield return FadeController.Instance.FadeIn();
			controller.SetCanMove(true);
		}
	}

	private void SetTeleporterCooldown() => _teleportCooldownTimer = teleportCooldown;

	#endregion
}
