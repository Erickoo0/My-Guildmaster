using UnityEngine;
/// <summary>
/// Smoothly tracks the player target before Cinemachine updates to prevent sub-pixel camera jitter.
/// </summary>
// Runs before Cinemachine to avoid update-order race conditions
[DefaultExecutionOrder(-100)]
public class PixelPerfectProxy : MonoBehaviour
{
	[Header("References")]
	public Transform playerTarget;

	[Header("Camera Settings")]
	[Tooltip("Smoothing time for following the target; lower values track faster.")]
	public float smoothTime = 0.15f;

	private Vector2 _velocity = Vector2.zero;

	private void Start()
	{
		if (playerTarget != null)
		{
			transform.position = new Vector3(playerTarget.position.x, playerTarget.position.y, transform.position.z);
		}
	}

	private void LateUpdate()
	{
		if (playerTarget == null)
			return;

		// 1. Smoothly damp toward the player's current position
		Vector2 newPos = Vector2.SmoothDamp(transform.position, playerTarget.position, ref _velocity, smoothTime);

		// 2. Snap within a microscopic threshold to prevent infinite sub-pixel drift
		if (Vector2.Distance(newPos, playerTarget.position) < 0.005f)
		{
			newPos = playerTarget.position;
			_velocity = Vector2.zero;
		}

		// 3. Apply the updated XY coordinates while preserving the proxy's Z depth
		transform.position = new Vector3(newPos.x, newPos.y, transform.position.z);
	}
}
