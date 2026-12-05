using Unity.Cinemachine;
using UnityEngine;
/// <summary>
/// Updates the Cinemachine 2D confiner boundary and map tile highlight when the player crosses a map transition trigger.
/// </summary>
public class MapTransitioner : MonoBehaviour
{

	// Shared across all MapTransitioner instances so crossing back and forth cannot rapidly ping-pong
	private static float _lastTransitionTime = float.NegativeInfinity;
	[Header("References")]
	[SerializeField] private BoxCollider2D targetMapBoundry;

	[Header("Cooldown Settings")]
	[SerializeField, Min(0f)] private float transitionCooldown = 1.5f;

	private CinemachineConfiner2D _confiner;

	private void Awake()
	{
		_confiner = FindAnyObjectByType<CinemachineConfiner2D>();
		if (_confiner == null)
			Debug.LogError("MapTransitioner: No CinemachineConfiner2D found in scene.");
	}

	private void OnTriggerEnter2D(Collider2D collision)
	{
		// 1. Ignore triggers, paused state, and transitions within cooldown
		if (collision == null || collision.isTrigger || PauseManager.IsGamePaused)
			return;

		float now = PauseManager.GameplayTime;
		if (now < _lastTransitionTime + transitionCooldown)
			return;

		// 2. Only transition when the player enters and confiner/boundary are assigned
		if (!collision.gameObject.CompareTag("Player") || _confiner == null || targetMapBoundry == null)
			return;

		// 3. Swap camera confiner bounds, record cooldown timestamp, and highlight active map tile
		_confiner.BoundingShape2D = targetMapBoundry;
		_confiner.InvalidateBoundingShapeCache();
		_lastTransitionTime = now;

		MapManager.Instance?.HighlightTile(targetMapBoundry.name);
	}

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void ResetStaticState()
	{
		_lastTransitionTime = float.NegativeInfinity;
	}
}
