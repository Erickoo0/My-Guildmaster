using UnityEngine;
/// <summary>
/// Manages the lifetime of a one-shot entity spawn visual effect while respecting <see cref="PauseManager"/>.
/// </summary>
public class SpawnFX : MonoBehaviour
{
	private Animator[] _animators;
	private float _despawnTime;
	private bool _isInitialized;
	private ParticleSystem[] _particleSystems;

	#region PUBLIC_API

	/// <summary>
	/// Configures how long this spawn effect remains active before destroying itself.
	/// </summary>
	public void SetupSpawnFX(float lifetime)
	{
		_despawnTime = Mathf.Max(0f, lifetime);
		_isInitialized = true;
	}

	#endregion

	#region EVENT_HANDLERS

	private void HandlePauseStateChanged(bool isPaused)
	{
		if (_particleSystems != null)
		{
			for (int i = 0; i < _particleSystems.Length; i++)
			{
				if (_particleSystems[i] == null)
					continue;

				if (isPaused)
					_particleSystems[i].Pause(false);
				else
					_particleSystems[i].Play(false);
			}
		}

		if (_animators != null)
		{
			for (int i = 0; i < _animators.Length; i++)
			{
				if (_animators[i] != null)
					_animators[i].speed = isPaused ? 0f : 1f;
			}
		}
	}

	#endregion

	#region LIFECYCLE

	private void Awake()
	{
		_particleSystems = GetComponentsInChildren<ParticleSystem>(true);
		_animators = GetComponentsInChildren<Animator>(true);
	}

	private void OnEnable()
	{
		PauseManager.OnPauseStateChanged += HandlePauseStateChanged;
		if (PauseManager.IsGamePaused)
			HandlePauseStateChanged(true);
	}

	private void Update()
	{
		if (!_isInitialized || PauseManager.IsGamePaused)
			return;

		_despawnTime -= Time.deltaTime;
		if (_despawnTime <= 0f)
			Destroy(gameObject);
	}

	private void OnDisable()
	{
		PauseManager.OnPauseStateChanged -= HandlePauseStateChanged;
	}

	#endregion
}
