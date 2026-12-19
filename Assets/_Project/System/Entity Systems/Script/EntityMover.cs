using Pathfinding;
using System.Collections;
using UnityEngine;
/// <summary>
/// Handles 2D physics movement, AILerp speed synchronization, temporary speed multipliers
/// (cast-while-moving, strafing, fleeing), and movement overrides (knockback, recoil, dash,
/// melee lunges, and charges) without ever mutating base <see cref="moveSpeed"/>.
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
public class EntityMover : MonoBehaviour
{
	/// <summary>
	/// Active movement override modes that temporarily supersede normal locomotion.
	/// </summary>
	public enum OverrideMovementState
	{
		None,
		KnockedBack,
		Recoiling,
		Dashing,
		Melee,
		Charging
	}

	[Header("Movement Settings")]
	public float moveSpeed = 5f;

	[Header("Combat Resistance")]
	[SerializeField] private bool _isKnockbackImmune;
	private AILerp _aiLerp;
	private bool _canAiLerpMoveBeforePause;
	private Collider2D _collider;
	private Vector2 _initialOverrideVelocity;
	private bool _isAiLerpPaused;
	private float _knockbackHeight;
	private float _overrideSpeed;
	private float _overrideTimer;

	private Rigidbody2D _rigidbody;
	private SpriteRenderer _spriteRenderer;
	private IStatProvider _statProvider;
	private float _temporarySpeedMultiplier = 1f;
	private float _totalOverrideDuration;

	public Vector2 MoveDirection { get; private set; }
	public OverrideMovementState currentOverrideState { get; private set; } = OverrideMovementState.None;
	public bool IsKnockedBack => currentOverrideState == OverrideMovementState.KnockedBack;
	public bool IsDashing => currentOverrideState == OverrideMovementState.Dashing;
	public bool IsKnockbackImmune { get => _isKnockbackImmune; set => _isKnockbackImmune = value; }

	#region UNITY_LIFECYCLE

	private void Awake()
	{
		_rigidbody = GetComponent<Rigidbody2D>();
		_collider = GetComponent<Collider2D>();
		_spriteRenderer = GetComponentInChildren<SpriteRenderer>();
		_aiLerp = GetComponent<AILerp>();
		_statProvider = GetComponent<IStatProvider>();
	}

	private void OnEnable()
	{
		PauseManager.OnPauseStateChanged += HandlePauseStateChanged;

		if (PauseManager.IsGamePaused)
			HandlePauseStateChanged(true);
	}

	private void FixedUpdate()
	{
		// 1. Freeze physics velocity and A* pathing while the game is paused
		if (PauseManager.IsGamePaused)
		{
			_rigidbody.linearVelocity = Vector2.zero;
			if (_aiLerp != null && _aiLerp.canMove)
			{
				_canAiLerpMoveBeforePause = true;
				_aiLerp.canMove = false;
				_isAiLerpPaused = true;
			}
			return;
		}

		// 2. Dispatch physics movement based on whether a movement override is active
		switch (currentOverrideState)
		{
		case OverrideMovementState.KnockedBack:
			if (_aiLerp != null) _aiLerp.canMove = false;
			UpdateKnockback();
			break;
		case OverrideMovementState.Recoiling:
			if (_aiLerp != null) _aiLerp.canMove = false;
			UpdateRecoil();
			break;
		case OverrideMovementState.Dashing:
		case OverrideMovementState.Melee:
		case OverrideMovementState.Charging:
			if (_aiLerp != null) _aiLerp.canMove = false;
			_rigidbody.linearVelocity = MoveDirection*GetEffectiveOverrideSpeed();
			break;
		case OverrideMovementState.None:
		default:
			// Use Rigidbody velocity for player/manual movers, or sync speed to AILerp for AI movers
			if (_aiLerp == null)
				UpdateNormalMovement();
			else
				_aiLerp.speed = GetEffectiveMoveSpeed();
			break;
		}
	}

	private void OnDisable()
	{
		PauseManager.OnPauseStateChanged -= HandlePauseStateChanged;

		// Restore AILerp state if disabled while paused so it isn't stuck disabled on re-enable
		if (_isAiLerpPaused)
			HandlePauseStateChanged(false);
	}

	#endregion

	#region MOVEMENT_CONTROL

	/// <summary>
	/// Sets the normalized movement direction used during normal and override movement.
	/// </summary>
	public void SetMoveDirection(Vector2 direction) => MoveDirection = direction.normalized;

	/// <summary>
	/// Applies a temporary speed multiplier for cast while moving, AI strafing, or fleeing,
	/// without mutating base <see cref="moveSpeed"/> or entityStats.
	/// </summary>
	public void SetTemporarySpeedMultiplier(float multiplier)
	{
		_temporarySpeedMultiplier = Mathf.Max(0f, multiplier);
	}

	/// <summary>
	/// Restores the temporary multiplier back to 1.
	/// </summary>
	public void ClearTemporarySpeedMultiplier() => _temporarySpeedMultiplier = 1f;

	#endregion

	#region MOVEMENT_OVERRIDES

	/// <summary>
	/// Launches the entity in a snappy ease-out knockback impulse.
	/// Returns false without overriding movement if the entity is immune or the impulse is zero.
	/// </summary>
	public bool ApplyKnockback(Vector2 knockbackDirection, float knockbackForce, float knockbackDuration, float knockbackHeight, GameObject source = null)
	{
		// 1. Ignore knockback when inactive, immune, or given a light/none hit
		if (!gameObject.activeInHierarchy || _isKnockbackImmune)
			return false;
		if (knockbackForce <= 0f || knockbackDuration <= 0f)
			return false;

		// 2. Configure knockback timers, arc height, and initial impulse velocity
		currentOverrideState = OverrideMovementState.KnockedBack;
		_overrideTimer = knockbackDuration;
		_totalOverrideDuration = knockbackDuration;
		_knockbackHeight = knockbackHeight;

		Vector2 safeDirection = knockbackDirection == Vector2.zero ? Vector2.up : knockbackDirection.normalized;
		_initialOverrideVelocity = safeDirection*knockbackForce;
		_rigidbody.linearVelocity = _initialOverrideVelocity;

		if (_aiLerp != null)
			_aiLerp.canMove = false;

		// 3. Temporarily ignore collisions with the attacker during knockback
		if (source != null)
			StartCoroutine(TemporaryIgnoreCollision(source, knockbackDuration));

		return true;
	}

	/// <summary>
	/// Applies a brief backward recoil impulse opposite to the attack direction.
	/// </summary>
	public void ApplyRecoil(Vector2 direction, float recoilForce = 8f, float recoilDuration = 0.1f)
	{
		// 1. Knockback and dashing takes priority over recoil
		if (currentOverrideState == OverrideMovementState.KnockedBack
			|| currentOverrideState == OverrideMovementState.Dashing)
			return;

		// 2. Do nothing if no force or duration
		if (recoilForce <= 0f || recoilDuration <= 0f)
			return;

		currentOverrideState = OverrideMovementState.Recoiling;
		_overrideTimer = recoilDuration;
		_totalOverrideDuration = recoilDuration;

		// Reverse attack direction to push the caster backward
		_initialOverrideVelocity = -direction.normalized*recoilForce;
		_rigidbody.linearVelocity = _initialOverrideVelocity;
	}

	/// <summary>
	/// Overrides movement for a locked direction dash burst without mutating base <see cref="moveSpeed"/>.
	/// </summary>
	public void StartDash(Vector2 direction, float dashSpeed) => SetupMovementOverride(direction, dashSpeed, OverrideMovementState.Dashing);

	/// <summary>
	/// Ends an active dash override and restores normal movement.
	/// </summary>
	public void StopDash()
	{
		if (currentOverrideState == OverrideMovementState.Dashing)
			ClearOverride();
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

	#endregion

	#region PRIVATE_HELPERS

	private void HandlePauseStateChanged(bool isPaused)
	{
		if (isPaused)
		{
			if (_rigidbody != null)
				_rigidbody.linearVelocity = Vector2.zero;

			if (_aiLerp != null && !_isAiLerpPaused)
			{
				_canAiLerpMoveBeforePause = _aiLerp.canMove;
				_aiLerp.canMove = false;
				_isAiLerpPaused = true;
			}
		} else if (_isAiLerpPaused)
		{
			_isAiLerpPaused = false;

			if (_aiLerp != null && currentOverrideState == OverrideMovementState.None)
				_aiLerp.canMove = _canAiLerpMoveBeforePause;
		}
	}

	private void UpdateNormalMovement() => _rigidbody.linearVelocity = MoveDirection*GetEffectiveMoveSpeed();

	private void UpdateKnockback()
	{
		// 1. Advance override timer and compute normalized progress [0, 1]
		_overrideTimer -= Time.fixedDeltaTime;
		float knockbackProgress = _totalOverrideDuration > 0f
			? Mathf.Clamp01(1f - (_overrideTimer/_totalOverrideDuration))
			: 1f;

		// 2. Decay horizontal knockback velocity with ease-out decay for punchy crisp halt
		float remaining = 1f - knockbackProgress;
		_rigidbody.linearVelocity = _initialOverrideVelocity*(remaining*remaining);

		// 3. Apply parabolic vertical arc offset on the child sprite renderer
		if (_spriteRenderer != null && _knockbackHeight > 0f)
		{
			float yOffset = Mathf.Sin(knockbackProgress*Mathf.PI)*_knockbackHeight;
			_spriteRenderer.transform.localPosition = new Vector2(_spriteRenderer.transform.localPosition.x, yOffset);
		}

		// 4. End knockback once duration expires
		if (_overrideTimer <= 0f)
			ClearOverride();
	}

	private void UpdateRecoil()
	{
		// 1. Advance override timer and compute normalized progress [0, 1]
		_overrideTimer -= Time.fixedDeltaTime;
		float recoilProgress = _totalOverrideDuration > 0f
			? Mathf.Clamp01(1f - (_overrideTimer/_totalOverrideDuration))
			: 1f;

		// 2. Decay recoil velocity with ease-out decay for punchy crisp halt
		float remaining = 1f - recoilProgress;
		_rigidbody.linearVelocity = _initialOverrideVelocity*(remaining*remaining);

		// 3. End recoil once duration expires
		if (_overrideTimer <= 0f)
			ClearOverride();
	}

	private void SetupMovementOverride(Vector2 direction, float speed, OverrideMovementState targetState)
	{
		currentOverrideState = targetState;
		MoveDirection = direction.normalized;
		_overrideSpeed = Mathf.Max(0f, speed);
	}

	private void ClearOverride()
	{
		// 1. Reset override state, physics velocity, and visual hop offset
		currentOverrideState = OverrideMovementState.None;
		_overrideSpeed = 0f;
		_rigidbody.linearVelocity = Vector2.zero;
		if (_spriteRenderer != null)
			_spriteRenderer.transform.localPosition = Vector2.zero;

		// 2. Resync AILerp to the entity's post-override Position
		if (_aiLerp != null)
		{
			_aiLerp.Teleport(transform.position, clearPath: true);
			_aiLerp.canMove = true;
		}
	}

	private float GetEffectiveMoveSpeed()
	{
		float statMultiplier = _statProvider?.EntityStats != null
			? _statProvider.EntityStats.MoveSpeedMultiplier
			: 1f;

		return moveSpeed*statMultiplier*_temporarySpeedMultiplier;
	}

	private float GetEffectiveOverrideSpeed()
	{
		// Dashing is fixed speed
		if (currentOverrideState == OverrideMovementState.Dashing)
			return _overrideSpeed;

		// Charges / Lunges respect chill/slow
		float statMultiplier = _statProvider?.EntityStats != null ? _statProvider.EntityStats.MoveSpeedMultiplier : 1f;

		return _overrideSpeed*statMultiplier;
	}

	private IEnumerator TemporaryIgnoreCollision(GameObject source, float knockbackDuration)
	{
		if (source == null || _collider == null || !source.TryGetComponent(out Collider2D sourceCollider))
			yield break;

		Physics2D.IgnoreCollision(_collider, sourceCollider, true);

		// Wait in gameplay time to respect pausing
		float elapsed = 0f;
		while (elapsed < knockbackDuration)
		{
			if (!PauseManager.IsGamePaused)
				elapsed += Time.deltaTime;
			yield return null;
		}

		// Guard against either collider being destroyed before knockback finishes
		if (_collider != null && sourceCollider != null)
			Physics2D.IgnoreCollision(_collider, sourceCollider, false);
	}

	#endregion
}
