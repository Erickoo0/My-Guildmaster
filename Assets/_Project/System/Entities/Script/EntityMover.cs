using Pathfinding;
using System.Collections;
using UnityEngine;
/// <summary>
/// Handles 2D physics movement, AILerp speed synchronization, and temporary movement overrides
/// (knockback, recoil, melee lunges, and charges) for any entity.
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
public class EntityMover : MonoBehaviour
{
	public enum OverrideMovementState { None, KnockedBack, Recoiling, Melee, Charging }

	[Header("Movement Settings")]
	public float moveSpeed = 5f;

	private AILerp _aiLerp;
	private bool _aiLerpWasCanMove;
	private float _baseSpeed;
	private Collider2D _collider;
	private Vector2 _initialOverrideVelocity;
	private float _knockbackHeight;

	[Header("Override State Settings")]
	private float _overrideTimer;
	private bool _pausedAiLerp;
	private Rigidbody2D _rigidbody;
	private SpriteRenderer _spriteRenderer;
	private IStatProvider _statProvider;
	private float _totalOverrideDuration;

	public Vector2 MoveDirection { get; private set; }
	public OverrideMovementState currentOverrideState { get; private set; } = OverrideMovementState.None;
	public bool IsKnockedBack => currentOverrideState == OverrideMovementState.KnockedBack;

	private void Awake()
	{
		_rigidbody = GetComponent<Rigidbody2D>();
		_collider = GetComponent<Collider2D>();
		_spriteRenderer = GetComponentInChildren<SpriteRenderer>();
		_aiLerp = GetComponent<AILerp>();
		_statProvider = GetComponent<IStatProvider>();
	}

	private void FixedUpdate()
	{
		// 1. Freeze physics velocity and A* pathing while the game is paused
		if (PauseManager.IsGamePaused)
		{
			_rigidbody.linearVelocity = Vector2.zero;
			if (_aiLerp != null && _aiLerp.canMove)
			{
				_aiLerpWasCanMove = true;
				_aiLerp.canMove = false;
				_pausedAiLerp = true;
			}
			return;
		}

		// 2. Dispatch physics movement based on whether a movement override is active
		switch (currentOverrideState)
		{
		case OverrideMovementState.KnockedBack:
			if (_aiLerp != null) _aiLerp.canMove = false;
			HandleKnockbackLoop();
			break;
		case OverrideMovementState.Recoiling:
			if (_aiLerp != null) _aiLerp.canMove = false;
			HandleRecoiling();
			break;
		case OverrideMovementState.Melee:
		case OverrideMovementState.Charging:
			if (_aiLerp != null) _aiLerp.canMove = false;
			_rigidbody.linearVelocity = MoveDirection*GetEffectiveMoveSpeed();
			break;
		case OverrideMovementState.None:
		default:
			// Use Rigidbody velocity for player/manual movers, or sync speed to AILerp for AI movers
			if (_aiLerp == null) HandleNormalMovement();
			else _aiLerp.speed = GetEffectiveMoveSpeed();
			break;
		}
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

		// Restore AILerp state if disabled while paused so it isn't stuck disabled on re-enable
		if (_pausedAiLerp)
			HandlePauseStateChanged(false);
	}

	private void HandlePauseStateChanged(bool isPaused)
	{
		if (isPaused)
		{
			if (_rigidbody != null)
				_rigidbody.linearVelocity = Vector2.zero;

			if (_aiLerp != null && !_pausedAiLerp)
			{
				_aiLerpWasCanMove = _aiLerp.canMove;
				_aiLerp.canMove = false;
				_pausedAiLerp = true;
			}
		} else if (_pausedAiLerp)
		{
			_pausedAiLerp = false;

			if (_aiLerp != null && currentOverrideState == OverrideMovementState.None)
				_aiLerp.canMove = _aiLerpWasCanMove;
		}
	}

	#region MOVEMENT_EXECUTION

	/// <summary>
	/// Sets the normalized movement direction used during normal and override movement.
	/// </summary>
	public void SetMoveDirection(Vector2 direction) => MoveDirection = direction.normalized;

	private void HandleNormalMovement() => _rigidbody.linearVelocity = MoveDirection*GetEffectiveMoveSpeed();

	private void HandleKnockbackLoop()
	{
		// 1. Advance override timer and compute normalized progress [0, 1]
		_overrideTimer -= Time.fixedDeltaTime;
		float knockbackProgress = _totalOverrideDuration > 0f
			? Mathf.Clamp01(1f - (_overrideTimer/_totalOverrideDuration))
			: 1f;

		// 2. Decay horizontal knockback velocity linearly toward zero
		_rigidbody.linearVelocity = Vector2.Lerp(_initialOverrideVelocity, Vector2.zero, knockbackProgress);

		// 3. Apply parabolic vertical arc offset on the child sprite renderer
		if (_spriteRenderer != null && _knockbackHeight > 0f)
		{
			float yOffset = Mathf.Sin(knockbackProgress*Mathf.PI)*_knockbackHeight;
			_spriteRenderer.transform.localPosition = new Vector2(_spriteRenderer.transform.localPosition.x, yOffset);
		}

		// 4. End knockback once duration expires
		if (_overrideTimer <= 0f) ClearOverride();
	}

	private void HandleRecoiling()
	{
		// 1. Advance override timer and compute normalized progress [0, 1]
		_overrideTimer -= Time.fixedDeltaTime;
		float recoilProgress = _totalOverrideDuration > 0f
			? Mathf.Clamp01(1f - (_overrideTimer/_totalOverrideDuration))
			: 1f;

		// 2. Decay recoil velocity linearly toward zero
		_rigidbody.linearVelocity = Vector2.Lerp(_initialOverrideVelocity, Vector2.zero, recoilProgress);

		// 3. End recoil once duration expires
		if (_overrideTimer <= 0f) ClearOverride();
	}

	#endregion

	#region MOVEMENT_OVERRIDES

	/// <summary>
	/// Launches the entity in a knockback arc for the specified duration, temporarily overriding normal movement.
	/// </summary>
	public void ApplyKnockback(Vector2 knockbackDirection, float knockbackForce, float knockbackDuration, float knockbackHeight, GameObject source = null)
	{
		if (!gameObject.activeInHierarchy) return;

		// 1. Preserve base move speed before entering override
		if (currentOverrideState == OverrideMovementState.None)
			_baseSpeed = moveSpeed;

		// 2. Configure knockback timers, arc height, and initial impulse velocity
		currentOverrideState = OverrideMovementState.KnockedBack;
		_overrideTimer = knockbackDuration;
		_totalOverrideDuration = knockbackDuration;
		_knockbackHeight = knockbackHeight;

		_initialOverrideVelocity = knockbackDirection*knockbackForce;
		_rigidbody.linearVelocity = _initialOverrideVelocity;

		// 3. Temporarily ignore collisions with the attacker during knockback
		if (source != null)
			StartCoroutine(TemporaryIgnoreCollision(source, knockbackDuration));
	}

	/// <summary>
	/// Applies a brief backward recoil impulse opposite to the attack direction.
	/// </summary>
	public void ApplyRecoil(Vector2 direction, float recoilForce = 8f, float recoilDuration = 0.1f)
	{
		// Knockback takes priority over recoil
		if (currentOverrideState == OverrideMovementState.KnockedBack) return;

		if (currentOverrideState == OverrideMovementState.None)
			_baseSpeed = moveSpeed;

		currentOverrideState = OverrideMovementState.Recoiling;
		_overrideTimer = recoilDuration;
		_totalOverrideDuration = recoilDuration;

		// Reverse attack direction to push the caster backward
		_initialOverrideVelocity = -direction.normalized*recoilForce;
		_rigidbody.linearVelocity = _initialOverrideVelocity;
	}

	/// <summary>
	/// Overrides movement to charge rapidly along the specified direction.
	/// </summary>
	public void StartCharge(Vector2 direction, float chargeSpeed) => SetupMovementOverride(direction, chargeSpeed, OverrideMovementState.Charging);

	/// <summary>
	/// Ends an active charge override and restores normal movement.
	/// </summary>
	public void StopCharge()
	{
		if (currentOverrideState == OverrideMovementState.Charging) ClearOverride();
	}

	/// <summary>
	/// Overrides movement to lunge toward a melee target along the specified direction.
	/// </summary>
	public void StartMeleeLunge(Vector2 direction, float lungeSpeed) => SetupMovementOverride(direction, lungeSpeed, OverrideMovementState.Melee);

	/// <summary>
	/// Ends an active melee lunge override and restores normal movement.
	/// </summary>
	public void StopMeleeLunge()
	{
		if (currentOverrideState == OverrideMovementState.Melee) ClearOverride();
	}

	private void SetupMovementOverride(Vector2 direction, float speed, OverrideMovementState targetState)
	{
		if (currentOverrideState == OverrideMovementState.None)
			_baseSpeed = moveSpeed;

		currentOverrideState = targetState;
		MoveDirection = direction.normalized;
		moveSpeed = speed;
	}

	private void ClearOverride()
	{
		// 1. Reset override state, physics velocity, sprite arc offset, and base speed
		currentOverrideState = OverrideMovementState.None;
		_rigidbody.linearVelocity = Vector2.zero;
		if (_spriteRenderer != null) _spriteRenderer.transform.localPosition = Vector2.zero;

		moveSpeed = _baseSpeed;

		// 2. Resync AILerp to the entity's post-override position
		if (_aiLerp != null)
		{
			_aiLerp.destination = transform.position;
			_aiLerp.canMove = true;
			_aiLerp.Teleport(transform.position);
			_aiLerp.SearchPath();
		}
	}

	#endregion

	#region HELPERS

	private float GetEffectiveMoveSpeed()
	{
		if (_statProvider != null && _statProvider.EntityStats != null)
			return moveSpeed*_statProvider.EntityStats.MoveSpeedMultiplier;

		return moveSpeed;
	}

	private IEnumerator TemporaryIgnoreCollision(GameObject source, float knockbackDuration)
	{
		if (source != null && source.TryGetComponent(out Collider2D sourceCol) && _collider != null)
		{
			Physics2D.IgnoreCollision(_collider, sourceCol, true);
			yield return new WaitForSeconds(knockbackDuration);

			// Guard against either collider being destroyed before knockback finishes
			if (_collider != null && sourceCol != null)
				Physics2D.IgnoreCollision(_collider, sourceCol, false);
		}
	}

	#endregion
}
