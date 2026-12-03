using System;
using UnityEngine;
/// <summary>
/// Controls entity Animator parameters (movement, facing, sitting, spell/attack actions)
/// and relays animation timeline events to active states.
/// </summary>
[RequireComponent(typeof(Animator))]
public class EntityAnimator : MonoBehaviour, IFaceable
{
	private const string AnimationEventMethodName = nameof(RequestAnimationEvent);

	// Cached animator parameter hashes for performance
	private static readonly int IsRunningHash = Animator.StringToHash("IsRunning");
	private static readonly int IsSittingHash = Animator.StringToHash("IsSitting");
	private static readonly int InputXHash = Animator.StringToHash("InputX");
	private static readonly int InputYHash = Animator.StringToHash("InputY");
	private static readonly int LastInputXHash = Animator.StringToHash("LastInputX");
	private static readonly int LastInputYHash = Animator.StringToHash("LastInputY");

	private static readonly int IdleMultiHash = Animator.StringToHash("IdleMulti");
	private static readonly int RunMultiHash = Animator.StringToHash("RunMulti");
	private static readonly int AttackMultiHash = Animator.StringToHash("AttackMulti");

	[HideInInspector] public Animator animator;

	[Header("Animation Speed Settings")]
	[SerializeField] private float IdleSpeedMultiplier = 1f;
	[SerializeField] private float RunSpeedMultiplier = 1f;
	[SerializeField] private float AttackSpeedMultiplier = 1f;

	private readonly float _moveThreshold = 0.25f;
	private int _currentActionBoolHash;
	private bool _isAnimatorPaused;
	private float _prePauseAnimatorSpeed = 1f;
	private bool isEventRequested = false;

	private void Awake()
	{
		animator = GetComponent<Animator>();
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

	private void HandlePauseStateChanged(bool isPaused)
	{
		if (animator == null) return;

		if (isPaused && !_isAnimatorPaused)
		{
			_prePauseAnimatorSpeed = animator.speed;
			animator.speed = 0f;
			_isAnimatorPaused = true;
		} else if (!isPaused && _isAnimatorPaused)
		{
			animator.speed = _prePauseAnimatorSpeed;
			_isAnimatorPaused = false;
		}
	}

	public event Action OnAnimationEventRequested;
	public event Action OnAnimationFinished;
	public event Action OnAnimationCanceled;

	#region SPEED_SETTINGS

	/// <summary>
	/// Pushes the configured idle, run, and attack speed multipliers to the Animator.
	/// </summary>
	public void ApplySpeedMultipliers()
	{
		if (animator == null) return;

		animator.SetFloat(IdleMultiHash, IdleSpeedMultiplier);
		animator.SetFloat(RunMultiHash, RunSpeedMultiplier);
		animator.SetFloat(AttackMultiHash, AttackSpeedMultiplier);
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

	#endregion

	#region MOVEMENT_AND_FACING

	/// <summary>
	/// Drives run/idle blend tree parameters from a movement velocity or input vector.
	/// </summary>
	public void SetMoveAnimation(Vector2 moveDirection)
	{
		if (animator == null) return;

		bool isRunning = moveDirection.sqrMagnitude > (_moveThreshold*_moveThreshold);
		animator.SetBool(IsRunningHash, isRunning);

		if (isRunning)
		{
			animator.SetFloat(InputXHash, moveDirection.x);
			animator.SetFloat(InputYHash, moveDirection.y);
			animator.SetFloat(LastInputXHash, moveDirection.x);
			animator.SetFloat(LastInputYHash, moveDirection.y);
		}
	}

	/// <summary>
	/// Faces the entity toward a cardinal FacingDirection enum value.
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
		if (animator == null || lookDirection == Vector2.zero) return;

		// Forcing a direction represents a stationary orientation update
		animator.SetBool(IsRunningHash, false);

		Vector2 snappedDirection = SnapToCardinal(lookDirection);
		animator.SetFloat(InputXHash, snappedDirection.x);
		animator.SetFloat(InputYHash, snappedDirection.y);
		animator.SetFloat(LastInputXHash, snappedDirection.x);
		animator.SetFloat(LastInputYHash, snappedDirection.y);
	}

	private Vector2 SnapToCardinal(Vector2 rawDirection)
	{
		// Strict > favors horizontal orientation when perfectly diagonal
		return Mathf.Abs(rawDirection.x) > Mathf.Abs(rawDirection.y)
			? new Vector2(Mathf.Sign(rawDirection.x), 0)
			: new Vector2(0, Mathf.Sign(rawDirection.y));
	}

	#endregion

	#region ACTION_ANIMATIONS

	/// <summary>
	/// Activates a spell/attack animation bool parameter and resets the animation event latch.
	/// </summary>
	public void SetSpellAnimation(int boolHash)
	{
		if (animator == null) return;

		_currentActionBoolHash = boolHash;
		isEventRequested = false;
		animator.SetBool(_currentActionBoolHash, true);
	}

	/// <summary>
	/// Toggles the sitting animation parameter and clears running state when sitting down.
	/// </summary>
	public void SetSitAnimation(bool isSitting)
	{
		if (animator == null) return;

		if (isSitting)
			animator.SetBool(IsRunningHash, false);
		animator.SetBool(IsSittingHash, isSitting);
	}

	/// <summary>
	/// Returns the timestamp (in seconds) of the RequestAnimationEvent keyframe on the active clip,
	/// or falls back to the full clip length if no event keyframe is placed.
	/// Used by skill states to scale animator speed to match a skill's CastTime.
	/// </summary>
	public float GetCurrentClipEventTime()
	{
		if (animator == null) return 0f;

		AnimatorClipInfo[] clipInfo = animator.GetCurrentAnimatorClipInfo(0);
		if (clipInfo.Length == 0 || clipInfo[0].clip == null) return 0f;

		AnimationClip clip = clipInfo[0].clip;
		foreach (AnimationEvent eventInfo in clip.events)
		{
			if (eventInfo.functionName == AnimationEventMethodName)
				return eventInfo.time;
		}

		// Default to full clip length if no event keyframe was placed on the clip timeline
		return clip.length;
	}

	#endregion

	#region ANIMATION_EVENTS

	/// <summary>
	/// Invoked by an Animation Event at the end of an attack/spell clip to clear its active bool and notify listeners.
	/// </summary>
	public void OnAttackAnimationFinished()
	{
		if (animator != null && _currentActionBoolHash != 0)
			animator.SetBool(_currentActionBoolHash, false);

		isEventRequested = false;
		OnAnimationFinished?.Invoke();
	}

	/// <summary>
	/// Invoked by an Animation Event at the trigger frame of an attack/spell clip. Fires once per action.
	/// </summary>
	public void RequestAnimationEvent()
	{
		if (isEventRequested) return;
		isEventRequested = true;
		OnAnimationEventRequested?.Invoke();
	}

	/// <summary>
	/// Cancels any pending action animation event latch and notifies listeners.
	/// </summary>
	public void RequestAnimationCancel()
	{
		isEventRequested = false;
		OnAnimationCanceled?.Invoke();
	}

	#endregion
}
