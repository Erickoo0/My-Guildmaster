using System;
using System.Collections.Generic;
using UnityEngine;
/// <summary>
/// Controls entity Animator parameters (movement, facing, sitting, and weight-based attack actions)
/// and relays animation timeline events to active states.
/// Supports graceful parameter fallback so simpler controllers (e.g., Melee / 2Frame) do not need
/// separate Light/Medium/Heavy states unless desired.
/// </summary>
[RequireComponent(typeof(Animator))]
public class EntityAnimator : MonoBehaviour, IFaceable
{
	private const string AnimationEventMethodName = nameof(RequestAnimationEvent);
	private const float MoveThreshold = 0.25f;

	private static readonly int _isRunningHash = Animator.StringToHash("IsRunning");
	private static readonly int _isSittingHash = Animator.StringToHash("IsSitting");
	private static readonly int _inputXHash = Animator.StringToHash("InputX");
	private static readonly int _inputYHash = Animator.StringToHash("InputY");
	private static readonly int _lastInputXHash = Animator.StringToHash("LastInputX");
	private static readonly int _lastInputYHash = Animator.StringToHash("LastInputY");
	private static readonly int _idleMultiHash = Animator.StringToHash("IdleMulti");
	private static readonly int _runMultiHash = Animator.StringToHash("RunMulti");
	private static readonly int _attackMultiHash = Animator.StringToHash("AttackMulti");

	// Standardized weight-based attack parameters
	private static readonly int _isAttackLightHash = Animator.StringToHash("IsAttackLight");
	private static readonly int _isAttackMediumHash = Animator.StringToHash("IsAttackMedium");
	private static readonly int _isAttackHeavyHash = Animator.StringToHash("IsAttackHeavy");

	// Legacy fallbacks so existing AnimatorControllers keep working smoothly while migrating
	private static readonly int _legacyAttackHash = Animator.StringToHash("IsAttacking");
	private static readonly int _legacyAttackStrongHash = Animator.StringToHash("IsAttackingStrong");

	[HideInInspector] public Animator Animator;

	[Header("Animation Speed Settings")]
	[SerializeField] private float IdleSpeedMultiplier = 1f;
	[SerializeField] private float RunSpeedMultiplier = 1f;
	[SerializeField] private float AttackSpeedMultiplier = 1f;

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
	/// Pushes the configured idle, run, and attack speed multipliers to the Animator.
	/// </summary>
	public void ApplySpeedMultipliers()
	{
		if (Animator == null) return;

		if (HasParameter(_idleMultiHash)) Animator.SetFloat(_idleMultiHash, IdleSpeedMultiplier);
		if (HasParameter(_runMultiHash)) Animator.SetFloat(_runMultiHash, RunSpeedMultiplier);
		if (HasParameter(_attackMultiHash)) Animator.SetFloat(_attackMultiHash, AttackSpeedMultiplier);
	}

	/// <summary>
	/// Updates and immediately applies all animation playback speed multipliers.
	/// </summary>
	public void SetSpeedMultipliers(float idle, float run, float attack)
	{
		IdleSpeedMultiplier = idle;
		RunSpeedMultiplier = run;
		AttackSpeedMultiplier = attack;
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

		bool isRunning = moveDirection.sqrMagnitude > (MoveThreshold*MoveThreshold);
		Animator.SetBool(_isRunningHash, isRunning);

		Vector2 displayDirection = facingOverride.HasValue && facingOverride.Value != Vector2.zero
			? SnapToCardinal(facingOverride.Value)
			: moveDirection;

		if (isRunning)
		{
			Animator.SetFloat(_inputXHash, displayDirection.x);
			Animator.SetFloat(_inputYHash, displayDirection.y);
			Animator.SetFloat(_lastInputXHash, displayDirection.x);
			Animator.SetFloat(_lastInputYHash, displayDirection.y);
		} else if (facingOverride.HasValue && facingOverride.Value != Vector2.zero)
		{
			Animator.SetFloat(_inputXHash, displayDirection.x);
			Animator.SetFloat(_inputYHash, displayDirection.y);
			Animator.SetFloat(_lastInputXHash, displayDirection.x);
			Animator.SetFloat(_lastInputYHash, displayDirection.y);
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
	/// Snaps a raw direction vector to a 4-way cardinal orientation and updates idle/directional parameters.
	/// </summary>
	public void FaceDirection(Vector2 lookDirection)
	{
		if (Animator == null || lookDirection == Vector2.zero) return;

		// Forcing a direction represents a stationary orientation update
		Animator.SetBool(_isRunningHash, false);

		Vector2 snappedDirection = SnapToCardinal(lookDirection);
		Animator.SetFloat(_inputXHash, snappedDirection.x);
		Animator.SetFloat(_inputYHash, snappedDirection.y);
		Animator.SetFloat(_lastInputXHash, snappedDirection.x);
		Animator.SetFloat(_lastInputYHash, snappedDirection.y);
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
		if (Animator == null || !HasParameter(_isSittingHash))
			return;

		if (isSitting)
			Animator.SetBool(_isRunningHash, false);

		Animator.SetBool(_isSittingHash, isSitting);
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

	private int ResolveAttackParameterHash(SkillAnimationWeight weight)
	{
		// 1. Check standardized weight parameters with graceful fallback to lighter weights and legacy params
		switch (weight)
		{
		case SkillAnimationWeight.Heavy:
			if (HasParameter(_isAttackHeavyHash)) return _isAttackHeavyHash;
			if (HasParameter(_legacyAttackStrongHash)) return _legacyAttackStrongHash;
			if (HasParameter(_isAttackMediumHash)) return _isAttackMediumHash;
			if (HasParameter(_isAttackLightHash)) return _isAttackLightHash;
			if (HasParameter(_legacyAttackHash)) return _legacyAttackHash;
			return 0;

		case SkillAnimationWeight.Medium:
			if (HasParameter(_isAttackMediumHash)) return _isAttackMediumHash;
			if (HasParameter(_isAttackLightHash)) return _isAttackLightHash;
			if (HasParameter(_legacyAttackHash)) return _legacyAttackHash;
			return 0;

		case SkillAnimationWeight.Light:
		default:
			if (HasParameter(_isAttackLightHash)) return _isAttackLightHash;
			if (HasParameter(_legacyAttackHash)) return _legacyAttackHash;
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

	private Vector2 SnapToCardinal(Vector2 rawDirection)
	{
		// Strict > favors horizontal orientation when perfectly diagonal
		return Mathf.Abs(rawDirection.x) > Mathf.Abs(rawDirection.y)
			? new Vector2(Mathf.Sign(rawDirection.x), 0f)
			: new Vector2(0f, Mathf.Sign(rawDirection.y));
	}

	#endregion
}
