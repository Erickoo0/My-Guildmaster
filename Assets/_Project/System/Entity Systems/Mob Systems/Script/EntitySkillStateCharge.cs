using System;
using UnityEngine;
/// <summary>
/// AI entity skill state for high-speed charging attacks.
/// Winds up, locks target direction, temporarily excludes victim collisions to pass through targets,
/// activates the charge hitbox, and spawns red afterimages until the charge duration elapses.
/// </summary>
[Serializable]
public class EntitySkillStateCharge : EntitySkillStateBase
{
	private const float AfterImageInterval = 0.04f;

	[Header("Charge Settings")]
	[SerializeField] private float _chargeSpeedMultiplier = 5.0f;
	[SerializeField] private float _overshootDistance = 4.0f;

	private float _afterImageTimer;
	private HitBox _chargeHitbox;
	private float _chargeTimer;
	private Collider2D _entityCollider;
	private bool _hasModifiedExcludeLayers;
	private bool _isCharging;
	private LayerMask _originalExcludeLayers;
	private SpriteRenderer _spriteRenderer;

	#region STATE_LIFECYCLE

	public override void Setup(ControllerEntity controller, StateMachine stateMachine)
	{
		base.Setup(controller, stateMachine);

		// 1. Cache and disable the charge hitbox by default
		_chargeHitbox = controller.GetComponentInChildren<HitBox>(true);
		if (_chargeHitbox == null)
			Debug.LogError($"EntitySkillStateCharge: No HitBox found on {controller.gameObject.name}");
		else
			_chargeHitbox.EnableHitBox = false;

		// 2. Cache body collider and sprite renderer for pass-through and afterimages
		_entityCollider = controller.GetComponent<Collider2D>();
		_spriteRenderer = controller.gameObject.GetComponentInChildren<SpriteRenderer>(true);

		if (_entityCollider == null || _spriteRenderer == null)
			Debug.LogError($"EntitySkillStateCharge: Missing Collider2D or SpriteRenderer on {controller.gameObject.name}");
	}

	public override void Enter()
	{
		base.Enter();

		_isCharging = false;
		_hasModifiedExcludeLayers = false;
		_chargeTimer = 0f;
		_afterImageTimer = 0f;

		// Abort safely if required charge components are missing
		if (_chargeHitbox == null || _entityCollider == null)
			stateMachine.ChangeState(controller.IdleState);
	}

	public override void Update()
	{
		base.Update();

		if (stateMachine.CurrentState != this) return;

		if (_isCharging)
		{
			// 1. Tick down remaining charge time
			_chargeTimer -= Time.deltaTime;

			// 2. Spawn periodic afterimages while charging
			if (_afterImageTimer <= 0f)
			{
				SpawnAfterImage();
				_afterImageTimer = AfterImageInterval;
			}
			_afterImageTimer -= Time.deltaTime;

			// 3. Finish the charge once the computed travel time elapses
			if (_chargeTimer <= 0f)
				stateMachine.ChangeState(controller.IdleState);
		}
	}

	public override void Exit()
	{
		_isCharging = false;

		// 1. Stop charge movement and disable the hitbox
		controller.EntityMover?.StopCharge();
		if (_chargeHitbox != null)
			_chargeHitbox.EnableHitBox = false;

		// 2. Restore collision layers only if this charge actually modified them
		if (_hasModifiedExcludeLayers && _entityCollider != null)
		{
			_entityCollider.excludeLayers = _originalExcludeLayers;
			_hasModifiedExcludeLayers = false;
		}

		base.Exit();
	}

	#endregion

	#region CHARGE_LOGIC

	protected override void HandleAnimationEvent()
	{
		if (HasTriggered || SkillDataInstance == null || _chargeHitbox == null || _entityCollider == null)
			return;

		HasTriggered = true;

		float chargeSpeed = controller.EntityMover.moveSpeed*_chargeSpeedMultiplier;

		// 1. Freeze the animator so the clip does not fire animationEnd before the charge finishes
		if (controller.EntityAnimator != null)
			controller.EntityAnimator.animator.speed = 0f;

		// 2. Compute charge direction and travel duration (distance to target plus overshoot)
		TryUpdateAttackDirection();
		Vector2 chargeDirection = SkillDirection;
		float distanceToTarget = controller.CurrentTarget != null
			? Vector2.Distance(controller.transform.position, controller.CurrentTarget.position)
			: 0f;

		float totalDistance = distanceToTarget + _overshootDistance;
		_chargeTimer = chargeSpeed > 0f ? totalDistance/chargeSpeed : 0f;

		// 3. Exclude victim collisions during the dash so the entity passes cleanly through targets
		_originalExcludeLayers = _entityCollider.excludeLayers;
		_entityCollider.excludeLayers |= _chargeHitbox.VictimLayer;
		_hasModifiedExcludeLayers = true;

		// 4. Configure and activate the charge hitbox
		HitBoxSettings hitBoxSettings = new HitBoxSettings
		{
			MaxEnemiesHit = 999, // Charge can strike every target along its path
			HitOncePerTarget = true,
			DestroyOnMaxHits = false
		};

		_chargeHitbox.Setup(CreateCombatContext(), hitBoxSettings);
		_chargeHitbox.EnableHitBox = true;

		// 5. Hand movement control over to EntityMover for the charge burst
		controller.EntityMover.StartCharge(chargeDirection, chargeSpeed);

		// 6. Cue sound effects
		AudioManager.Instance?.PlaySfx(SkillDataInstance.SoundEffect);

		_isCharging = true;
		_afterImageTimer = 0f;
	}

	private void SpawnAfterImage()
	{
		if (AfterImageManager.Instance != null && _spriteRenderer != null)
			AfterImageManager.Instance.SpawnAfterImage(_spriteRenderer.sprite, controller.transform.position, Color.red);
	}

	#endregion
}
