using UnityEngine;
/// <summary>
/// Cycles a SpriteRenderer through configured animation frames either continuously or after random idle intervals.
/// </summary>
[RequireComponent(typeof(SpriteRenderer))]
public class SimpleAnimationController : MonoBehaviour
{
	[Header("References")]
	[SerializeField] private SimpleAnimationData animationData;

	[Header("Settings")]
	[SerializeField] private float minIdleTime = 2f;
	[SerializeField] private float maxIdleTime = 10f;
	private int _currentFrame;
	private float _frameDuration;
	private bool _isConstantPlay;
	private bool _isSwaying;
	private float _nextSwayCooldown;

	private SpriteRenderer _spriteRenderer;
	private float _timer;

	#region LIFECYCLE

	private void Awake()
	{
		// 1. Cache the renderer and disable the component if no animation data is assigned
		_spriteRenderer = GetComponent<SpriteRenderer>();
		if (animationData == null)
		{
			enabled = false;
			return;
		}

		// 2. Initialize frame timing and starting sprite
		_frameDuration = 1f/animationData.fps;
		_spriteRenderer.sprite = animationData.animationFrames[0];

		// 3. Configure constant playback or randomized idle intervals
		_isConstantPlay = Mathf.Approximately(minIdleTime, 0f) && Mathf.Approximately(maxIdleTime, 0f);
		if (_isConstantPlay)
		{
			_isSwaying = true;
			_timer = 0f;
		} else
		{
			ResetSwayTimer();
		}
	}

	private void Update()
	{
		if (_isSwaying)
		{
			UpdateAnimation();
		} else
		{
			UpdateIdle();
		}
	}

	#endregion

	#region PRIVATE_HELPERS

	private void UpdateAnimation()
	{
		_timer += Time.deltaTime;
		if (_timer < _frameDuration) return;

		_timer -= _frameDuration;
		_currentFrame++;

		if (_currentFrame < animationData.animationFrames.Length)
		{
			_spriteRenderer.sprite = animationData.animationFrames[_currentFrame];
			return;
		}

		// Reached the end of the animation; either loop immediately or return to idle
		_spriteRenderer.sprite = animationData.animationFrames[0];
		if (_isConstantPlay)
		{
			_currentFrame = 0;
		} else
		{
			_isSwaying = false;
			ResetSwayTimer();
		}
	}

	private void UpdateIdle()
	{
		if (_isConstantPlay)
		{
			_isSwaying = true;
			_timer = 0f;
			_currentFrame = 0;
			return;
		}

		_timer += Time.deltaTime;
		if (_timer >= _nextSwayCooldown)
		{
			_isSwaying = true;
			_timer = 0f;
			_currentFrame = 0;
		}
	}

	private void ResetSwayTimer()
	{
		_timer = 0f;
		_nextSwayCooldown = Random.Range(minIdleTime, maxIdleTime);
	}

	#endregion
}
