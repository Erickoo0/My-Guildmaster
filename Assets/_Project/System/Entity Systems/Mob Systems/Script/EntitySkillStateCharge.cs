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
	private const float AFTER_IMAGE_INTERVAL = 0.04f;
	private const float OBSTACLE_IMPACT_DOT_THRESHOLD = -0.2f;

	[Header("Charge Settings")]
	[SerializeField] private float _chargeSpeedMultiplier = 5.0f;
	[SerializeField] private float _overshootDistance = 4.0f;

	[Header("Obstacle Impact Settings")]
	[SerializeField, Min(0.01f)] private float _obstacleCheckDistance = 0.15f;
	[SerializeField, Min(0f)] private float _obstacleImpactBounceForce = 4f;
	[SerializeField, Min(0f)] private float _obstacleImpactBounceDuration = 0.15f;
	[SerializeField] private LayerMask _obstacleLayerMask;

	private readonly RaycastHit2D[] _obstacleCastHits = new RaycastHit2D[4];
	private float _afterImageTimer;
	private Vector2 _chargeDirection;
	private HitBox _chargeHitbox;
	private float _chargeTimer;
	private Collider2D _entityCollider;
	private bool _hasModifiedExcludeLayers;
	private bool _isCharging;
	private ContactFilter2D _obstacleContactFilter;
	private LayerMask _originalExcludeLayers;

	private SpriteRenderer _spriteRenderer;


	#region UNITY_LIFECYCLE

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
			stateMachine.ChangeState(controller.GetPostActionState());
	}

	public override void Update()
	{
		base.Update();

		if (stateMachine.CurrentState != this)
			return;

		if (_isCharging)
		{
			// 1. Cancel immediately if an external knockbackForce knocked the mob out of charging
			if (controller.EntityMover == null || controller.EntityMover.currentOverrideState != EntityMover.OverrideMovementState.Charging)
			{
				stateMachine.ChangeState(controller.GetPostActionState());
				return;
			}

			// 2. Knock mob out of charge into recovery if it collides with a obstacle
			if (HasHitChargeObstacle())
			{
				EndChargeIntoRecovery();

				if (_obstacleImpactBounceForce > 0f && _obstacleImpactBounceDuration > 0f)
					controller.EntityMover.ApplyKnockback(-_chargeDirection, _obstacleImpactBounceForce, _obstacleImpactBounceDuration, 0.15f);

				return;
			}

			// 3. Tick down remaining charge time
			_chargeTimer -= Time.deltaTime;

			// 4. Spawn periodic afterimages while charging
			if (_afterImageTimer <= 0f)
			{
				SpawnAfterImage();
				_afterImageTimer = AFTER_IMAGE_INTERVAL;
			}
			_afterImageTimer -= Time.deltaTime;

			// 5. Finish the charge movement and resume recovery frames once travel finishes
			if (_chargeTimer <= 0f)
				EndChargeIntoRecovery();
		}
	}

	public override void Exit()
	{
		CleanupChargeState();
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

		// 1. Freeze the Animator so the clip does not fire animationEnd before the charge finishes
		controller.EntityAnimator?.SetAnimatorSpeed(0f);

		// 2. Compute charge direction and travel duration from the locked aim position (distance to target plus overshoot)
		if (!IsAimLocked)
			TryUpdateAttackDirection();

		_chargeDirection = SkillDirection != Vector2.zero ? SkillDirection.normalized : Vector2.right;

		float distanceToTarget = HasLockedTargetPosition
			? Vector2.Distance(controller.transform.position, LockedTargetPosition)
			: (controller.CurrentTarget != null ? Vector2.Distance(controller.transform.position, controller.CurrentTarget.position) : 0f);

		float totalDistance = distanceToTarget + _overshootDistance;
		_chargeTimer = chargeSpeed > 0f ? totalDistance/chargeSpeed : 0f;

		// 3. Build obstacle filter (always excludes VictimLayer so charges pass through the player)
		int baseMask = _obstacleLayerMask.value != 0 ? _obstacleLayerMask.value : Physics2D.GetLayerCollisionMask(controller.gameObject.layer);
		_obstacleContactFilter = new ContactFilter2D
		{
			useTriggers = false,
			useLayerMask = true,
			layerMask = baseMask & ~_chargeHitbox.VictimLayer.value
		};

		// 4. Exclude victim collisions during the dash so the entity passes cleanly through targets
		_originalExcludeLayers = _entityCollider.excludeLayers;
		_entityCollider.excludeLayers |= _chargeHitbox.VictimLayer;
		_hasModifiedExcludeLayers = true;

		// 5. Configure and activate the charge hitbox
		HitBoxSettings hitBoxSettings = new HitBoxSettings
		{
			MaxEnemiesHit = 999, // Charge can strike every target along its path
			HitOncePerTarget = true,
			DestroyOnMaxHits = false
		};

		_chargeHitbox.Setup(CreateCombatContext(), hitBoxSettings);
		_chargeHitbox.EnableHitBox = true;

		// 6. Hand movement control over to EntityMover for the charge burst
		controller.EntityMover.StartCharge(_chargeDirection, chargeSpeed);

		// 7. Cue sound effects
		AudioManager.Instance?.PlaySfx(SkillDataInstance.SoundEffect);

		_isCharging = true;
		_afterImageTimer = 0f;
	}

	private bool HasHitChargeObstacle()
	{
		if (_entityCollider == null || _obstacleContactFilter.layerMask.value == 0)
			return false;

		int hitCount = _entityCollider.Cast(_chargeDirection, _obstacleContactFilter, _obstacleCastHits, _obstacleCheckDistance);
		for (int i = 0; i < hitCount; i++)
		{
			RaycastHit2D hit = _obstacleCastHits[i];
			if (hit.collider == null)
				continue;

			// Ignore any collider belonging to this entity's own hierarchy
			if (hit.collider.transform.root == controller.transform.root)
				continue;

			// Only stop on opposing impacts (walls/obstacles ahead), not surfaces parallel to travel
			if (Vector2.Dot(hit.normal, _chargeDirection) < OBSTACLE_IMPACT_DOT_THRESHOLD)
				return true;
		}

		return false;
	}

	private void EndChargeIntoRecovery()
	{
		CleanupChargeState();
		controller.EntityAnimator?.SetAnimatorSpeed(1f);
	}

	private void CleanupChargeState()
	{
		_isCharging = false;

		// 1. Stop charge movement (no-op if knockback already replaced the override) and disable the hitbox
		controller.EntityMover?.StopCharge();
		if (_chargeHitbox != null)
			_chargeHitbox.EnableHitBox = false;

		// 2. Restore collision layers only if this charge actually modified them
		if (_hasModifiedExcludeLayers && _entityCollider != null)
		{
			_entityCollider.excludeLayers = _originalExcludeLayers;
			_hasModifiedExcludeLayers = false;
		}
	}

	private void SpawnAfterImage()
	{
		if (AfterImageManager.Instance != null && _spriteRenderer != null)
			AfterImageManager.Instance.SpawnAfterImage(_spriteRenderer.sprite, controller.transform.position, Color.red);
	}

	#endregion
}
