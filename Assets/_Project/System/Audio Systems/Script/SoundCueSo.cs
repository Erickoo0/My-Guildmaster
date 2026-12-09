using UnityEngine;
/// <summary>
/// Static SO configuring one reusable soudn effect cue.
/// Optional clip variations, volume scaling, pitch randomization, and anti-spam cooldown.
/// </summary>
[CreateAssetMenu(fileName = "SoundCueSo", menuName = "Audio/Sound Cue")]
public class SoundCueSo : ScriptableObject
{
	[Header("Audio Clips")]
	[SerializeField] private AudioClip[] audioClips;

	[Header("Playback Settings")]
	[SerializeField, Range(0f, 1f)] private float volume = 1f;
	[SerializeField, Range(0.5f, 2f)] private float pitchMin = 0.95f;
	[SerializeField, Range(0.5f, 2f)] private float pitchMax = 1.05f;

	[Header("Spam Prevention")]
	[SerializeField, Min(0f)] private float minReplayInterval = 0.04f;

	public float Volume => volume;
	public float MinReplayInterval => minReplayInterval;

	#region UNITY_LIFECYCLE

#if UNITY_EDITOR
	private void OnValidate()
	{
		if (pitchMax < pitchMin)
			pitchMax = pitchMin;
	}
#endif

	#endregion

	#region PUBLIC_API

	/// <summary>
	/// Returns a random AudioClip from this aue.
	/// </summary>
	public AudioClip GetRandomAudioClip()
	{
		if (audioClips == null || audioClips.Length == 0)
			return null;

		// 1. Fast path for single clip cues
		if (audioClips.Length == 1)
			return audioClips[0];


		// 2. Pick a random audio clip
		int index = Random.Range(0, audioClips.Length);
		for (int i = 0; i < audioClips.Length; i++)
		{
			AudioClip audio = audioClips[(index + i)%audioClips.Length];
			if (audio != null)
				return audio;
		}

		return null;
	}

	/// <summary>
	/// Returns a randomized pitch within range pitchMin and pitchMax
	/// </summary>
	public float GetRandomPitch() => Random.Range(pitchMin, pitchMax);

	#endregion
}
