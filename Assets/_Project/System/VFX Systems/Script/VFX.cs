using UnityEngine;
using UnityEngine.Pool;
/// <summary>
/// Manages a pooled one-shot particle effect, syncing playback with <see cref="PauseManager"/>
/// and returning itself to its pool when finished.
/// </summary>
[RequireComponent(typeof(ParticleSystem))]
public class VFX : MonoBehaviour
{
	private bool _isReleased;
	private ParticleSystem _particleSystem;
	private IObjectPool<VFX> _pool;

	#region LIFECYCLE

	private void Awake() => CacheParticleSystem();

	private void OnEnable()
	{
		PauseManager.OnPauseStateChanged += HandlePauseStateChanged;
	}

	// Automatically called when the ParticleSystem finishes (requires Stop Action = Callback)
	private void OnParticleSystemStopped()
	{
		if (_isReleased)
			return;

		_isReleased = true;

		if (_pool != null)
			_pool.Release(this);
		else
			Destroy(gameObject);
	}

	private void OnDisable()
	{
		PauseManager.OnPauseStateChanged -= HandlePauseStateChanged;
	}

	#endregion

	#region PUBLIC_API

	/// <summary>
	/// Links this VFX instance to its owning object pool.
	/// </summary>
	public void SetPool(IObjectPool<VFX> pool) => _pool = pool;

	/// <summary>
	/// Moves the particle system to <paramref name="position"/>, resets any prior particles, and plays it.
	/// </summary>
	public void PlayAt(Vector3 position)
	{
		CacheParticleSystem();

		// 1. Reset state and move before emitting so world-space bursts spawn at the exact target Position
		_isReleased = false;
		transform.position = position;

		if (_particleSystem == null)
			return;

		_particleSystem.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
		_particleSystem.Play(true);

		// 2. Respect current pause state immediately if spawned while paused
		if (PauseManager.IsGamePaused)
			_particleSystem.Pause(true);
	}

	#endregion

	#region HELPERS

	private void HandlePauseStateChanged(bool isPaused)
	{
		if (_particleSystem == null)
			return;

		if (isPaused)
			_particleSystem.Pause(true);
		else if (!_isReleased)
			_particleSystem.Play(true);
	}

	private void CacheParticleSystem()
	{
		if (_particleSystem == null)
			_particleSystem = GetComponent<ParticleSystem>();
	}

	#endregion
}
