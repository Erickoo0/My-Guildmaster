using UnityEngine;
/// <summary>
/// Periodically spawns and despawns floating ambient speech bubbles above an <see cref="Npc"/>
/// using the NPC's schedule-appropriate speech bubble lines.
/// </summary>
public class SpeechBubbleController : MonoBehaviour
{
	[Header("References")]
	[SerializeField] private GameObject speechBubblePrefab;

	[Header("Speech Bubble Settings")]
	[SerializeField] private Vector3 spawnOffset = new Vector3(0f, 2f, 0f);
	[SerializeField] private float speechBubbleMinWaitTime = 3f;
	[SerializeField] private float speechBubbleMaxWaitTime = 9f;
	[SerializeField] private float speechBubbleDuration = 2.5f;
	private GameObject _currentBubble;

	private Npc _npc;
	private float _timer;

	#region UNITY_LIFECYCLE

	private void Start()
	{
		_npc = GetComponent<Npc>();
		SetRandomWaitTime();
	}

	private void Update()
	{
		if (PauseManager.IsGamePaused) return;

		_timer -= Time.deltaTime;
		if (_timer > 0f) return;

		if (_currentBubble != null)
			DespawnBubble();
		else
			SpawnBubble();
	}

	#endregion

	#region SPEECH_BUBBLE_HANDLING

	private void SpawnBubble()
	{
		// 1. Fetch ambient lines for the NPC's current state; reset wait timer if none are available
		string[] speechBubbleLines = _npc != null ? _npc.CurrentSpeechBubble : null;
		if (speechBubblePrefab == null || speechBubbleLines == null || speechBubbleLines.Length == 0)
		{
			SetRandomWaitTime();
			return;
		}

		// 2. Instantiate the speech bubble parented to the NPC at the configured offset
		_currentBubble = Instantiate(speechBubblePrefab, transform.position + spawnOffset, Quaternion.identity, transform);

		// 3. Start typing a randomly chosen ambient line
		TypeWriter typewriter = _currentBubble.GetComponentInChildren<TypeWriter>();
		if (typewriter != null)
			typewriter.StartTyping(speechBubbleLines[Random.Range(0, speechBubbleLines.Length)]);

		// 4. Schedule despawn after the display duration
		_timer = speechBubbleDuration;
	}

	private void DespawnBubble()
	{
		Destroy(_currentBubble);
		_currentBubble = null;
		SetRandomWaitTime();
	}

	private void SetRandomWaitTime() => _timer = Random.Range(speechBubbleMinWaitTime, speechBubbleMaxWaitTime);

	#endregion
}
