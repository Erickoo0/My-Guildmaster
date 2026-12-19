using System;
using UnityEngine;
/// <summary>
/// AI entity skill state for close-range melee attacks with an optional forward lunge.
/// Lunges toward the target after a brief windup delay, activates an oriented melee hitbox on the
/// animation event, and disables the hitbox once its active window expires.
/// </summary>
[Serializable]
public class EntitySkillStateMelee : EntitySkillStateBase
{
	[Header("Melee Settings")]
	[SerializeField] private float _activeDuration = 0.2f;

	[Header("Attack Movement Settings")]
	[SerializeField] private float _lungeSpeed = 12.0f;
	[SerializeField] private float _lungeDelay = 0.1f;
	[SerializeField] private float _lungeStoppingDistance = 1.5f;

	private float _currentLungeDelay;
	private float _deactivateTime;
	private Collider2D _entityCollider;
	private bool _hasLunged;
	private bool _hasModifiedExcludeLayers;
	private bool _hasReachedTarget;
	private HitBox _meleeHitbox;
	private LayerMask _originalExcludeLayers;

	#region MELEE_LOGIC

	protected override void HandleAnimationEvent()
	{
		if (HasTriggered || SkillDataInstance == null || _meleeHitbox == null)
			return;

		HasTriggered = true;

		// 1. Rotate the melee hitbox to face the attack direction
		float angle = Mathf.Atan2(SkillDirection.y, SkillDirection.x)*Mathf.Rad2Deg;
		_meleeHitbox.transform.rotation = Quaternion.Euler(0f, 0f, angle);

		// 2. Configure and activate the melee hitbox
		HitBoxSettings hitBoxSettings = new HitBoxSettings
		{
			MaxEnemiesHit = 999, // Melee swing can cleave multiple targets in range
			HitOncePerTarget = true,
			DestroyOnMaxHits = false
		};

		_meleeHitbox.Setup(CreateCombatContext(), hitBoxSettings);
		_meleeHitbox.EnableHitBox = true;

		// 3. Cue sound effect
		AudioManager.Instance?.PlaySfx(SkillDataInstance.SoundEffect);

		// 4. End lunge momentum and schedule hitbox deactivation
		controller.EntityMover?.StopMeleeLunge();
		_deactivateTime = PauseManager.GameplayTime + _activeDuration;
	}

	#endregion

	#region UNITY_LIFECYCLE

	public override void Setup(ControllerEntity controller, StateMachine stateMachine)
	{
		base.Setup(controller, stateMachine);

		// 1. Cache and disable the melee hitbox by default
		_meleeHitbox = controller.GetComponentInChildren<HitBox>(true);
		if (_meleeHitbox == null)
			Debug.LogError($"EntitySkillStateMelee: No HitBox found on {controller.gameObject.name}");
		else
			_meleeHitbox.EnableHitBox = false;

		// 2. Cache body collider for lunge pass-through
		_entityCollider = controller.GetComponent<Collider2D>();
		if (_entityCollider == null)
			Debug.LogError($"EntitySkillStateMelee: No Collider2D found on {controller.gameObject.name}");
	}

	public override void Enter()
	{
		base.Enter();

		_currentLungeDelay = _lungeDelay;
		_hasLunged = false;
		_hasModifiedExcludeLayers = false;
		_hasReachedTarget = false;

		// Abort safely if required melee components are missing
		if (_meleeHitbox == null || _entityCollider == null)
			stateMachine.ChangeState(controller.GetPostActionState());
	}

	public override void Update()
	{
		base.Update();

		if (stateMachine.CurrentState != this) return;

		// 1. Wait out the lunge windup delay, then begin lunging toward the target
		if (!_hasLunged)
		{
			_currentLungeDelay -= Time.deltaTime;
			if (_currentLungeDelay <= 0f)
			{
				controller.EntityMover?.StartMeleeLunge(SkillDirection, _lungeSpeed);
				_hasLunged = true;

				// Exclude victim collisions while lunging so the attacker doesn't snag early
				if (_entityCollider != null && _meleeHitbox != null)
				{
					_originalExcludeLayers = _entityCollider.excludeLayers;
					_entityCollider.excludeLayers |= _meleeHitbox.VictimLayer;
					_hasModifiedExcludeLayers = true;
				}
			}
		} else if (!HasTriggered && !_hasReachedTarget && controller.CurrentTarget != null)
		{
			// 2. Stop lunging once within melee stopping distance of the target
			float distanceToTarget = Vector2.Distance(controller.transform.position, controller.CurrentTarget.position);

			if (distanceToTarget <= _lungeStoppingDistance)
			{
				controller.EntityMover?.StopMeleeLunge();
				_hasReachedTarget = true;
			} else
			{
				controller.EntityMover?.SetMoveDirection(SkillDirection);
			}
		}

		// 3. Deactivate the hitbox once its active swing window expires
		if (_meleeHitbox != null && _meleeHitbox.EnableHitBox && PauseManager.GameplayTime >= _deactivateTime)
			_meleeHitbox.EnableHitBox = false;
	}

	public override void Exit()
	{
		_hasLunged = false;

		// 1. Stop any active lunge and disable the melee hitbox
		controller.EntityMover?.StopMeleeLunge();
		if (_meleeHitbox != null)
			_meleeHitbox.EnableHitBox = false;

		// 2. Restore collision layers only if the lunge actually modified them
		if (_hasModifiedExcludeLayers && _entityCollider != null)
		{
			_entityCollider.excludeLayers = _originalExcludeLayers;
			_hasModifiedExcludeLayers = false;
		}

		base.Exit();
	}

	#endregion
}
