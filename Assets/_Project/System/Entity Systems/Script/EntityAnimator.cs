using System;
using System.Collections.Generic;
using UnityEngine;
/// <summary>
/// Controls entity Animator parameters (movement, facing, sitting, and weight-based attack actions)
/// and relays animation timeline events to active states.
/// </summary>
[RequireComponent(typeof(Animator))]
public class EntityAnimator : MonoBehaviour, IFaceable
{
	private const string AnimationEventMethodName = nameof(RequestAnimationEvent);
	private const float MoveThreshold = 0.25f;

	// Standardized state bool parameters
	private static readonly int _runHash = Animator.StringToHash("Run");
	private static readonly int _sitHash = Animator.StringToHash("Sit");
	private static readonly int _lightAttackHash = Animator.StringToHash("LightAttack");
	private static readonly int _mediumAttackHash = Animator.StringToHash("MediumAttack");
	private static readonly int _heavyAttackHash = Animator.StringToHash("HeavyAttack");

	// Standardized directional blend-tree parameters
	private static readonly int _moveXHash = Animator.StringToHash("MoveX");
	private static readonly int _moveYHash = Animator.StringToHash("MoveY");
	private static readonly int _faceXHash = Animator.StringToHash("FaceX");
	private static readonly int _faceYHash = Animator.StringToHash("FaceY");

	// Standardized locomotion speed multiplier parameters (attack speed is driven by CastTime via Animator.speed)
	private static readonly int _idleSpeedHash = Animator.StringToHash("IdleSpeed");
	private static readonly int _runSpeedHash = Animator.StringToHash("RunSpeed");

	[HideInInspector] public Animator Animator;

	[Header("Animation Speed Settings")]
	[SerializeField] private float IdleSpeedMultiplier = 1f;
	[SerializeField] private float RunSpeedMultiplier = 1f;

	private readonly HashSet<int> _availableParamHashes = new HashSet<int>();
	private int _currentActionBoolHash;
	private bool _isAnimatorPaused;
	private bool _isEventRequested;
	private float _prePauseAnimatorSpeed = 1f;

	public bool IsAttackAnimationActive =>
		Animator != null && _currentActionBoolHash != 0 && Animator.GetBool(_currentActionBoolHash);

	public event Action OnAnimationEventRequested;
	public event Action OnAnimationFinished;
	public event Action OnAnimationCanceled;

	#region UNITY_LIFECYCLE

	private void Awake()
	{
		Animator = GetComponent<Animator>();
		CacheAvailableParameters();
		ApplySpeedMultipliers();
	}

	private void OnEnable()
	{
		PauseManager.OnPauseStateChanged += HandlePauseStateChanged;

		if (PauseManager.IsGamePaused)
			HandlePauseStateChanged(true);
	}

	private void OnDisable()
	{
		PauseManager.OnPauseStateChanged -= HandlePauseStateChanged;

		if (_isAnimatorPaused)
			HandlePauseStateChanged(false);
	}

	#endregion

	#region SPEED_SETTINGS

	/// <summary>
	/// Pushes the configured idle and run speed multipliers to the Animator.
	/// </summary>
	public void ApplySpeedMultipliers()
	{
		if (Animator == null) return;

		if (HasParameter(_idleSpeedHash)) Animator.SetFloat(_idleSpeedHash, IdleSpeedMultiplier);
		if (HasParameter(_runSpeedHash)) Animator.SetFloat(_runSpeedHash, RunSpeedMultiplier);
	}

	/// <summary>
	/// Updates and immediately applies idle and run animation playback speed multipliers.
	/// </summary>
	public void SetSpeedMultipliers(float idle, float run)
	{
		IdleSpeedMultiplier = idle;
		RunSpeedMultiplier = run;
		ApplySpeedMultipliers();
	}

	/// <summary>
	/// Sets Animator playback speed safely without corrupting stored pause speed while paused.
	/// </summary>
	public void SetAnimatorSpeed(float speed)
	{
		if (Animator == null)
			return;

		float safeSpeed = Mathf.Max(0f, speed);
		if (_isAnimatorPaused)
			_prePauseAnimatorSpeed = safeSpeed;
		else
			Animator.speed = safeSpeed;
	}

	#endregion

	#region MOVEMENT_AND_FACING

	/// <summary>
	/// Drives run/idle blend tree parameters from a movement velocity or input vector.
	/// Pass <paramref name="facingOverride"/> to animate running while facing a target.
	/// </summary>
	public void SetMoveAnimation(Vector2 moveDirection, Vector2? facingOverride = null)
	{
		if (Animator == null)
			return;

		// 1. Toggle the running parameter based on the movement threshold
		bool isRunning = moveDirection.sqrMagnitude > (MoveThreshold*MoveThreshold);
		Animator.SetBool(_runHash, isRunning);

		// 2. Snap either the facing override or movement vector to its exact diagonal quadrant
		bool hasFacingOverride = facingOverride.HasValue && facingOverride.Value != Vector2.zero;
		if (isRunning || hasFacingOverride)
		{
			Vector2 rawDirection = hasFacingOverride ? facingOverride.Value : moveDirection;
			SetDirectionParameters(SnapToQuadrant(rawDirection));
		}
	}

	/// <summary>
	/// Faces the entity toward a cardinal FacingDirection enum Value.
	/// </summary>
	public void FaceDirection(FacingDirection lookDirection)
	{
		if (lookDirection == FacingDirection.None) return;
		FaceDirection(lookDirection.ToVector2());
	}

	/// <summary>
	/// Snaps a raw direction vector to one of the 4 diagonal entity quadrants and updates directional parameters.
	/// </summary>
	public void FaceDirection(Vector2 lookDirection)
	{
		if (Animator == null || lookDirection == Vector2.zero) return;

		// Forcing a direction represents a stationary orientation update
		Animator.SetBool(_runHash, false);

		Vector2 snappedDirection = SnapToQuadrant(lookDirection);
		SetDirectionParameters(snappedDirection);
	}

	#endregion

	#region ACTION_ANIMATIONS

	/// <summary>
	/// Starts the attack animation matching <paramref name="weight"/>, falling back if
	/// this entity's AnimationController only defines fewer attack tiers.
	/// Immediately evaluates the transition so clip timing queries return newly entered clip.
	/// </summary>
	public void PlayAttackAnimation(SkillAnimationWeight weight)
	{
		if (Animator == null)
			return;

		// 1. Clear any previously active attack bool before starting a new action
		if (_currentActionBoolHash != 0)
			Animator.SetBool(_currentActionBoolHash, false);

		// 2. Resolve the best matching Animator parameter for this weight
		int targetHash = ResolveAttackParameterHash(weight);
		if (targetHash == 0)
		{
			Debug.LogWarning($"EntityAnimator: No compatible attack bool parameter found on '{gameObject.name}' for weight '{weight}'.");
			return;
		}

		// 3. Activate animaiton parameter and force an immediate state transition
		_currentActionBoolHash = targetHash;
		_isEventRequested = false;
		Animator.SetBool(_currentActionBoolHash, true);
		Animator.Update(0f);
	}

	/// <summary>
	/// Stops any active attack animation, restores normal playback speed, and notifies particle listeners.
	/// </summary>
	public void StopAttackAnimation()
	{
		if (Animator == null)
			return;

		SetAnimatorSpeed(1f);

		if (_currentActionBoolHash != 0)
		{
			Animator.SetBool(_currentActionBoolHash, false);
			_currentActionBoolHash = 0;
		}

		Animator.Update(0f);
		RequestAnimationCancel();
	}

	/// <summary>
	/// Toggles the sitting animation parameter and clears running state when sitting down.
	/// </summary>
	public void SetSitAnimation(bool isSitting)
	{
		if (Animator == null || !HasParameter(_sitHash))
			return;

		if (isSitting)
			Animator.SetBool(_runHash, false);

		Animator.SetBool(_sitHash, isSitting);
	}

	/// <summary>
	/// Returns the timestamp (in seconds) of the RequestAnimationEvent keyframe on the active clip,
	/// or falls back to the full clip length if no event keyframe is placed.
	/// </summary>
	public float GetCurrentClipEventTime()
	{
		AnimationClip clip = GetCurrentActiveClip();
		if (clip == null)
			return 0f;

		foreach (AnimationEvent eventInfo in clip.events)
		{
			if (eventInfo.functionName == AnimationEventMethodName)
				return eventInfo.time;
		}

		// Default to full clip length if no event keyframe was placed on the clip timeline
		return clip.length;
	}

	public float GetCurrentClipLength()
	{
		AnimationClip clip = GetCurrentActiveClip();
		return clip != null ? clip.length : 0f;
	}

	#endregion

	#region ANIMATION_EVENTS

	/// <summary>
	/// Invoked by an Animation Event at the end of an attack/spell clip to clear its active bool and notify listeners.
	/// </summary>
	public void OnAttackAnimationFinished()
	{
		if (Animator != null && _currentActionBoolHash != 0)
			Animator.SetBool(_currentActionBoolHash, false);

		_isEventRequested = false;
		OnAnimationFinished?.Invoke();
	}

	/// <summary>
	/// Invoked by an Animation Event at the trigger frame of an attack/spell clip. Fires once per action.
	/// </summary>
	public void RequestAnimationEvent()
	{
		if (_isEventRequested) return;
		_isEventRequested = true;
		OnAnimationEventRequested?.Invoke();
	}

	/// <summary>
	/// Cancels any pending action animation event latch and notifies listeners.
	/// </summary>
	public void RequestAnimationCancel()
	{
		_isEventRequested = false;
		OnAnimationCanceled?.Invoke();
	}

	#endregion

	#region PRIVATE_HELPERS

	private void CacheAvailableParameters()
	{
		_availableParamHashes.Clear();

		if (Animator == null || Animator.runtimeAnimatorController == null)
			return;

		// Finds every animation parameter 
		foreach (AnimatorControllerParameter parameter in Animator.parameters)
			_availableParamHashes.Add(parameter.nameHash);
	}

	private bool HasParameter(int paramHash)
	{
		return _availableParamHashes.Contains(paramHash);
	}

	private void SetDirectionParameters(Vector2 direction)
	{
		Animator.SetFloat(_moveXHash, direction.x);
		Animator.SetFloat(_moveYHash, direction.y);
		Animator.SetFloat(_faceXHash, direction.x);
		Animator.SetFloat(_faceYHash, direction.y);
	}

	private int ResolveAttackParameterHash(SkillAnimationWeight weight)
	{
		// Resolve the matching standardized attack weight, falling back to lighter tiers if omitted
		switch (weight)
		{
		case SkillAnimationWeight.Heavy:
			if (HasParameter(_heavyAttackHash)) return _heavyAttackHash;
			if (HasParameter(_mediumAttackHash)) return _mediumAttackHash;
			if (HasParameter(_lightAttackHash)) return _lightAttackHash;
			return 0;

		case SkillAnimationWeight.Medium:
			if (HasParameter(_mediumAttackHash)) return _mediumAttackHash;
			if (HasParameter(_lightAttackHash)) return _lightAttackHash;
			return 0;

		case SkillAnimationWeight.Light:
		default:
			if (HasParameter(_lightAttackHash)) return _lightAttackHash;
			return 0;
		}
	}

	private AnimationClip GetCurrentActiveClip()
	{
		if (Animator == null)
			return null;

		AnimatorClipInfo[] clipInfo = Animator.GetCurrentAnimatorClipInfo(0);
		if (clipInfo.Length == 0 || clipInfo[0].clip == null)
			return null;

		return clipInfo[0].clip;
	}

	private void HandlePauseStateChanged(bool isPaused)
	{
		if (Animator == null) return;

		if (isPaused && !_isAnimatorPaused)
		{
			_prePauseAnimatorSpeed = Animator.speed;
			Animator.speed = 0f;
			_isAnimatorPaused = true;
		} else if (!isPaused && _isAnimatorPaused)
		{
			Animator.speed = _prePauseAnimatorSpeed;
			_isAnimatorPaused = false;
		}
	}

	private static Vector2 SnapToQuadrant(Vector2 rawDirection)
	{
		// Entity sprites use 4 diagonal quadrants (UR, UL, DL, DR); snap directly to exact BlendTree diagonal points
		float x = rawDirection.x < 0f ? -1f : 1f;
		float y = rawDirection.y > 0f ? 1f : -1f;
		return new Vector2(x, y);
	}

	#endregion
}
