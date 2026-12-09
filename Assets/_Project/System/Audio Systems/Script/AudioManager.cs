using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.Pool;
using UnityEngine.SceneManagement;
/// <summary>
/// Ties a BGM with a Unity scene name
/// </summary>
[Serializable]
public struct SceneBgmEntry
{
	public string SceneName;
	public AudioClip BgmClip;
	[Range(0f, 1f)] public float Volume;
}

/// <summary>
/// Manages audio, controlling Master/BGM/SFX mixer volumes, scene based BGM crossfading,
/// and pooled 2D SFX playback.
/// </summary>
public class AudioManager : MonoBehaviour
{

	private const string MasterPrefKey = "Audio_VolumeMaster";
	private const string BgmPrefKey = "Audio_VolumeBgm";
	private const string SfxPrefKey = "Audio_VolumeSfx";

	private const float DefaultVolume = 0.8f;
	private const float MinLinearVolume = 0.0001f;
	private const float MutedDecibels = -80f;

	[Header("Audio Mixer")]
	[SerializeField] private AudioMixer _mainAudioMixer;
	[SerializeField] private AudioMixerGroup _bgmMixerGroup;
	[SerializeField] private AudioMixerGroup _sfxMixerGroup;
	[SerializeField] private string _volumeMasterParam = "VolumeMaster";
	[SerializeField] private string _volumeBgmParam = "VolumeBgm";
	[SerializeField] private string _volumeSfxParam = "VolumeSfx";

	[Header("BGM Settings")]
	[SerializeField] private List<SceneBgmEntry> _sceneBgmList = new List<SceneBgmEntry>();
	[SerializeField, Min(0f)] private float _defaultBgmFadeDuration = 1.0f;

	[Header("SFX Settings")]
	[SerializeField, Min(1)] private int _sfxPoolDefaultSize = 10;
	[SerializeField, Min(1)] private int _sfxPoolMaxSize = 30;

	[Header("Default SFX cues")]
	[SerializeField] private SoundCueSo _defaultItemPickupSfx;
	[SerializeField] private SoundCueSo _defaultGoldPickupSfx;
	[SerializeField] private SoundCueSo _defaultDeathSfx;
	private readonly Dictionary<SoundCueSo, float> _lastPlayedTimes = new Dictionary<SoundCueSo, float>();
	private AudioSource _activeBgmSource;
	private Coroutine _bgmFadeRoutine;

	// BGM cross fade variables
	private AudioSource _bgmSourceA;
	private AudioSource _bgmSourceB;

	// SFX pooling variables
	private IObjectPool<AudioSource> _sfxPool;
	private Transform _sfxPoolContainer;
	public static AudioManager Instance { get; private set; }

	public float VolumeMaster { get; private set; } = DefaultVolume;
	public float VolumeBgm { get; private set; } = DefaultVolume;
	public float VolumeSfx { get; private set; } = DefaultVolume;

	public SoundCueSo DefaultItemPickupSfx => _defaultItemPickupSfx;
	public SoundCueSo DefaultGoldPickupSfx => _defaultGoldPickupSfx;
	public SoundCueSo DefaultDeathSfx => _defaultDeathSfx;

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void ResetStatics()
	{
		Instance = null;
	}

	#region UNITY_LIFECYCLE

	private void Awake()
	{
		if (Instance != null && Instance != this)
		{
			Destroy(gameObject);
			return;
		}

		Instance = this;

		// 1. Create dedicated BGM AudioSources for crossfading
		_bgmSourceA = CreateBgmSource("Bgm_Source_A");
		_bgmSourceB = CreateBgmSource("Bgm_Source_B");
		_activeBgmSource = _bgmSourceA;

		// 2. Initialize pooled 2D SFX AudioSources
		InitializeSfxPool();

		// 3. Load saved audio volume values
		LoadSavedVolumes();
	}

	private void OnEnable()
	{
		if (Instance != this)
			return;

		SceneManager.sceneLoaded += HandleSceneLoaded;
	}

	private void Start()
	{
		if (Instance != this)
			return;

		// 1. Apply mixer parameters
		ApplyAllMixerVolumes();

		// 2. Start Bgm matching scene.
		PlayBgmForScene(SceneManager.GetActiveScene().name);
	}

	private void OnDisable()
	{
		SceneManager.sceneLoaded -= HandleSceneLoaded;
	}

	private void OnDestroy()
	{
		_sfxPool?.Clear();

		if (Instance == this)
			Instance = null;
	}

	#endregion

	#region VOLUME_API

	/// <summary>
	/// Sets the master volume using a linear 0-1 slider and save to PlayerPrefs
	/// </summary>
	public void SetMasterVolume(float volume)
	{
		VolumeMaster = Mathf.Clamp01(volume);
		ApplyMixerVolume(_volumeMasterParam, VolumeMaster);
		PlayerPrefs.SetFloat(MasterPrefKey, VolumeMaster);
		PlayerPrefs.Save();
	}

	/// <summary>
	/// Sets the Bgm volume using a linear 0-1 slider and save to PlayerPrefs
	/// </summary>
	public void SetBgmVolume(float volume)
	{
		VolumeBgm = Mathf.Clamp01(volume);
		ApplyMixerVolume(_volumeBgmParam, VolumeBgm);
		PlayerPrefs.SetFloat(BgmPrefKey, VolumeBgm);
		PlayerPrefs.Save();
	}

	/// <summary>
	/// Sets the Sfx volume using a linear 0-1 slider and save to PlayerPrefs
	/// </summary>
	public void SetSfxVolume(float volume)
	{
		VolumeSfx = Mathf.Clamp01(volume);
		ApplyMixerVolume(_volumeSfxParam, VolumeSfx);
		PlayerPrefs.SetFloat(SfxPrefKey, VolumeSfx);
		PlayerPrefs.Save();
	}

	#endregion

	#region BGM_API

	/// <summary>
	/// Smoothly crossfades to the specified Bgm.
	/// Passing null fades out the current track.
	/// </summary>
	public void PlayBgm(AudioClip newClip, float targetVolume = 1f, float fadeDuration = -1f)
	{
		if (_bgmSourceA == null || _bgmSourceB == null)
			return;

		float resolvedFadeDuration = fadeDuration >= 0f ? fadeDuration : _defaultBgmFadeDuration;
		float clampedVolume = Mathf.Clamp01(targetVolume);

		// 1. Fade out if no clip was provided
		if (newClip == null)
		{
			StopBgm(resolvedFadeDuration);
			return;
		}

		// 2. Avoid restarting if the exact same track is already playing
		if (_activeBgmSource != null && _activeBgmSource.isPlaying && _activeBgmSource.clip == newClip)
			return;

		// 3. Swap active and inactive Bgm sources and start crossfade coroutine
		AudioSource outgoingSource = _activeBgmSource;
		AudioSource incomingSource = _activeBgmSource == _bgmSourceA ? _bgmSourceB : _bgmSourceA;
		_activeBgmSource = incomingSource;

		// If a fade coroutine is in progress, cancel it
		if (_bgmFadeRoutine != null)
			StopCoroutine(_bgmFadeRoutine);

		_bgmFadeRoutine = StartCoroutine(CrossfadeBgmRoutine(outgoingSource, incomingSource, newClip, clampedVolume, resolvedFadeDuration));
	}

	/// <summary>
	/// Smoothly fades out and stops all active Bgm playback
	/// </summary>
	public void StopBgm(float fadeDuration = -1f)
	{
		float resolvedFadeDuration = fadeDuration >= 0f ? fadeDuration : _defaultBgmFadeDuration;

		if (_bgmFadeRoutine != null)
			StopCoroutine(_bgmFadeRoutine);

		_bgmFadeRoutine = StartCoroutine(FadeOutAllBgmRoutine(resolvedFadeDuration));
	}

	#endregion

	#region SFX_API

	/// <summary>
	/// Plays a SoundCueSo through the 2D Sfx pool with pitch randomization and spam protection.
	/// </summary>
	public void PlaySfx(SoundCueSo soundCue)
	{
		if (soundCue == null || _sfxPool == null)
			return;

		// 1. Skip if this SoundCue played too recently
		float now = Time.unscaledTime;
		if (soundCue.MinReplayInterval > 0f &&
			_lastPlayedTimes.TryGetValue(soundCue, out float lastPlayed) &&
			now - lastPlayed < soundCue.MinReplayInterval)
		{
			return;
		}

		// 2. Pick a random AudioClip from the SoundCueSo
		AudioClip audioClip = soundCue.GetRandomAudioClip();
		if (audioClip == null)
			return;

		_lastPlayedTimes[soundCue] = now;
		PlaySfx(audioClip, soundCue.Volume, soundCue.GetRandomPitch());
	}

	public void PlaySfx(AudioClip audioClip, float volume = 1f, float pitch = 1f)
	{
		if (audioClip == null || _sfxPool == null)
			return;

		// 1. Borrow a pooled AudioSource and configure playback
		AudioSource audioSource = _sfxPool.Get();
		if (audioSource == null)
			return;

		float safePitch = Mathf.Max(0.05f, Mathf.Abs(pitch));
		audioSource.clip = audioClip;
		audioSource.volume = Mathf.Clamp01(volume);
		audioSource.pitch = safePitch;
		audioSource.Play();

		// 2. Return the AudioSource to the pool once playback finishes
		float playbackDuration = audioClip.length/safePitch;
		StartCoroutine(ReleaseSfxAfterDelay(audioSource, playbackDuration));
	}

	#endregion

	#region HELPERS

	private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
	{
		// Clear cooldown history on scene change
		_lastPlayedTimes.Clear();
		PlayBgmForScene(scene.name);
	}

	private void PlayBgmForScene(string sceneName)
	{
		if (_sceneBgmList == null || string.IsNullOrEmpty(sceneName))
			return;

		foreach (SceneBgmEntry entry in _sceneBgmList)
		{
			if (entry.SceneName == sceneName)
			{
				float volume = entry.Volume > 0f ? entry.Volume : 1f;
				PlayBgm(entry.BgmClip, volume);
				return;
			}
		}
	}

	private void LoadSavedVolumes()
	{
		VolumeMaster = Mathf.Clamp01(PlayerPrefs.GetFloat(MasterPrefKey, DefaultVolume));
		VolumeBgm = Mathf.Clamp01(PlayerPrefs.GetFloat(BgmPrefKey, DefaultVolume));
		VolumeSfx = Mathf.Clamp01(PlayerPrefs.GetFloat(SfxPrefKey, DefaultVolume));
	}

	private void ApplyAllMixerVolumes()
	{
		ApplyMixerVolume(_volumeMasterParam, VolumeMaster);
		ApplyMixerVolume(_volumeBgmParam, VolumeBgm);
		ApplyMixerVolume(_volumeSfxParam, VolumeSfx);
	}

	private void ApplyMixerVolume(string parameterName, float volume)
	{
		if (_mainAudioMixer == null || string.IsNullOrEmpty(parameterName))
			return;

		_mainAudioMixer.SetFloat(parameterName, LinearToDecibels(volume));
	}

	private static float LinearToDecibels(float volume)
	{
		if (volume <= MinLinearVolume)
			return MutedDecibels;

		return Mathf.Log10(Mathf.Clamp01(volume))*20f;
	}

	private AudioSource CreateBgmSource(string sourceName)
	{
		GameObject child = new GameObject(sourceName);
		child.transform.SetParent(transform, false);

		AudioSource source = child.AddComponent<AudioSource>();
		source.outputAudioMixerGroup = _bgmMixerGroup;
		source.loop = true;
		source.playOnAwake = false;
		source.spatialBlend = 0f;
		source.volume = 0f;
		return source;
	}

	private IEnumerator CrossfadeBgmRoutine(
		AudioSource outgoing,
		AudioSource incoming,
		AudioClip newClip,
		float targetVolume,
		float duration
	)
	{
		// 1. Prepare and start incoming Bgm track at zero volume
		incoming.clip = newClip;
		incoming.volume = 0f;
		incoming.Play();

		float outgoingStartVolume = outgoing != null && outgoing.isPlaying ? outgoing.volume : 0f;

		// 2. Handle instant swap when fade duration is zero
		if (duration <= 0f)
		{
			incoming.volume = targetVolume;
			if (outgoing != null)
			{
				outgoing.Stop();
				outgoing.volume = 0f;
			}

			_bgmFadeRoutine = null;
			yield break;
		}

		// 3. Interpolate volumes using unscaled time so fades work smoothly even during pause or transitions
		float elapsed = 0f;
		while (elapsed < duration)
		{
			elapsed += Time.unscaledDeltaTime;
			float t = Mathf.Clamp01(elapsed/duration);

			incoming.volume = Mathf.Lerp(0f, targetVolume, t);
			if (outgoing != null && outgoing.isPlaying)
				outgoing.volume = Mathf.Lerp(outgoingStartVolume, 0f, t);

			yield return null;
		}

		// 4. Finalize levels and stop the outgoing source
		incoming.volume = targetVolume;
		if (outgoing != null)
		{
			outgoing.Stop();
			outgoing.volume = 0f;
		}

		_bgmFadeRoutine = null;
	}

	private IEnumerator FadeOutAllBgmRoutine(float duration)
	{
		float startVolumeA = _bgmSourceA != null && _bgmSourceA.isPlaying ? _bgmSourceA.volume : 0f;
		float startVolumeB = _bgmSourceB != null && _bgmSourceB.isPlaying ? _bgmSourceB.volume : 0f;

		if (duration > 0f)
		{
			float elapsed = 0f;
			while (elapsed < duration)
			{
				elapsed += Time.unscaledDeltaTime;
				float t = Mathf.Clamp01(elapsed/duration);

				if (_bgmSourceA != null && _bgmSourceA.isPlaying)
					_bgmSourceA.volume = Mathf.Lerp(startVolumeA, 0f, t);

				if (_bgmSourceB != null && _bgmSourceB.isPlaying)
					_bgmSourceB.volume = Mathf.Lerp(startVolumeB, 0f, t);

				yield return null;
			}
		}

		if (_bgmSourceA != null)
		{
			_bgmSourceA.Stop();
			_bgmSourceA.volume = 0f;
		}

		if (_bgmSourceB != null)
		{
			_bgmSourceB.Stop();
			_bgmSourceB.volume = 0f;
		}

		_bgmFadeRoutine = null;
	}

	private void InitializeSfxPool()
	{
		GameObject container = new GameObject("SFX_Pool");
		container.transform.SetParent(transform, false);
		_sfxPoolContainer = container.transform;

		int sfxPoolSize = Mathf.Max(1, _sfxPoolDefaultSize);
		int sfxPoolSizeMax = Mathf.Max(sfxPoolSize, _sfxPoolMaxSize);

		_sfxPool = new ObjectPool<AudioSource>(
			createFunc: CreatePooledSfxSource,
			actionOnGet: OnTakeSfxFromPool,
			actionOnRelease: OnReturnSfxToPool,
			actionOnDestroy: OnDestroyPooledSfx,
			collectionCheck: false,
			defaultCapacity: sfxPoolSize,
			maxSize: sfxPoolSizeMax
			);
	}

	private AudioSource CreatePooledSfxSource()
	{
		GameObject child = new GameObject("SFX_Source");
		child.transform.SetParent(_sfxPoolContainer, false);

		AudioSource source = child.AddComponent<AudioSource>();
		source.outputAudioMixerGroup = _sfxMixerGroup;
		source.playOnAwake = false;
		source.loop = false;
		source.spatialBlend = 0f;
		return source;
	}

	private void OnTakeSfxFromPool(AudioSource source)
	{
		if (source != null)
			source.gameObject.SetActive(true);
	}

	private void OnReturnSfxToPool(AudioSource source)
	{
		if (source == null)
			return;

		source.Stop();
		source.clip = null;
		source.gameObject.SetActive(false);
	}

	private void OnDestroyPooledSfx(AudioSource source)
	{
		if (source != null)
			Destroy(source.gameObject);
	}

	private IEnumerator ReleaseSfxAfterDelay(AudioSource source, float delay)
	{
		yield return new WaitForSecondsRealtime(delay + 0.05f);

		if (source != null && _sfxPool != null)
			_sfxPool.Release(source);
	}

	#endregion
}
