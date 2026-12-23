using System.Collections.Generic;
using UnityEngine;
/// <summary>
/// Controls linear and arced projectile flight, hitbox setup, and expiry effect execution.
/// </summary>
public class Projectile : MonoBehaviour
{
	[Header("References")]
	[SerializeField] private Transform _projectileVisual;

	private CombatContext _combatContext;
	private float _currentDuration;
	private bool _hasExpired;
	private HitBox _hitBox;
	private bool _isInitialized;
	private Vector3 _linearDirection;
	private MovementType _movementType;
	private ProjectileFlightData _projectileFlightData;
	private float _projectileMaxRelativeHeight;
	private Vector3 _projectileStartPosition;
	private float _totalDuration;

	#region UNITY_LIFECYCLE

	private void Update()
	{
		if (PauseManager.IsGamePaused || !_isInitialized || _hasExpired) return;

		if (_movementType == MovementType.Linear)
			UpdateLinearMovement();
		else if (_movementType == MovementType.Curved)
			UpdateCurvedMovement();
	}

	#endregion

	#region PUBLIC_API

	/// <summary>
	/// Initializes the projectile's combat context, hitbox settings, and flight trajectory.
	/// </summary>
	public void Setup(CombatContext combatContext, HitBoxSettings hitBoxSettings, ProjectileFlightData projectileFlightData)
	{
		_combatContext = combatContext;
		_projectileFlightData = projectileFlightData;
		_projectileStartPosition = transform.position;
		_currentDuration = 0f;
		_hasExpired = false;

		// 1. Forward combat data to the attached hitbox if present
		if (TryGetComponent(out _hitBox))
			_hitBox.Setup(combatContext, hitBoxSettings);

		// 2. Compute travel direction and orient the projectile visual
		_linearDirection = (_projectileFlightData.TargetPosition - _projectileStartPosition).normalized;
		if (_linearDirection == Vector3.zero) _linearDirection = Vector3.right;
		FaceTargetDirection(_linearDirection);

		// 3. Configure either linear or arced flight mode
		if (_projectileFlightData.MaxHeight <= 0f)
		{
			_movementType = MovementType.Linear;
			_totalDuration = _projectileFlightData.Duration;

			if (_hitBox != null)
				_hitBox.EnableHitBox = true;
		} else
		{
			_movementType = MovementType.Curved;

			if (_hitBox != null)
				_hitBox.EnableHitBox = false;

			float distance = Vector3.Distance(_projectileStartPosition, _projectileFlightData.TargetPosition);
			_totalDuration = (distance > 0f && _projectileFlightData.Speed > 0f)
				? (distance/_projectileFlightData.Speed)
				: 0f;

			_projectileMaxRelativeHeight = distance*_projectileFlightData.MaxHeight;
		}

		_isInitialized = true;
	}

	#endregion

	/// <summary>
	/// Flight trajectory mode for a projectile instance.
	/// </summary>
	private enum MovementType
	{
		Linear,
		Curved
	}

	#region MOVEMENT

	private void UpdateLinearMovement()
	{
		transform.position += _linearDirection*(_projectileFlightData.Speed*Time.deltaTime);

		if (_totalDuration > 0f)
		{
			_currentDuration += Time.deltaTime;
			if (_currentDuration >= _totalDuration)
				OnExpire();
		}
	}

	private void UpdateCurvedMovement()
	{
		// 1. Advance flight progress along the [0, 1] arc
		_currentDuration += Time.deltaTime;
		float t = _totalDuration > 0f ? Mathf.Clamp01(_currentDuration/_totalDuration) : 1f;

		// 2. Move the root GameObject (hitbox and shadow) linearly toward the landing spot
		transform.position = Vector3.Lerp(_projectileStartPosition, _projectileFlightData.TargetPosition, t);

		// 3. Offset the projectile visual vertically using the configured arc curve
		if (_projectileVisual != null && _projectileFlightData.Curve != null)
		{
			float heightOffset = _projectileFlightData.Curve.Evaluate(t)*_projectileMaxRelativeHeight;
			_projectileVisual.localPosition = new Vector3(0f, heightOffset, 0f);
		}

		// 4. Trigger arrival when the arc completes
		if (t >= 1f)
			OnTargetReached();
	}

	private void FaceTargetDirection(Vector2 direction)
	{
		float angle = Mathf.Atan2(direction.y, direction.x)*Mathf.Rad2Deg;
		if (_projectileVisual != null)
			_projectileVisual.rotation = Quaternion.AngleAxis(angle, Vector3.forward);
		else
			transform.rotation = Quaternion.AngleAxis(angle, Vector3.forward);
	}

	#endregion

	#region EXPIRY

	private void OnTargetReached()
	{
		if (_movementType == MovementType.Curved)
			OnExpire();
	}

	private void OnExpire()
	{
		if (_hasExpired) return;
		_hasExpired = true;

		if (_hitBox != null) _hitBox.EnableHitBox = false;
		if (_projectileVisual != null) _projectileVisual.gameObject.SetActive(false);

		// 1. Construct the expiry payload and execute any expiry effects
		if (_combatContext.EffectsList?.Count > 0)
		{
			EffectPayload expirePayload = new EffectPayload(_combatContext.User)
			{
				Target = null,
				TargetPosition = transform.position,
				HitDirection = _linearDirection,
				HitImpactPoint = transform.position,
				HitTargets = new HashSet<IDamagable>(),
				SkillDataInstance = _combatContext.SkillDataInstance,
				SkillDamageBase = _combatContext.SkillDamageBase,
				IsBonusHit = _combatContext.IsBonusHit
			};

			foreach (Effect effect in _combatContext.EffectsList)
				effect?.Execute(expirePayload);
		}

		// 2. Remove the expired projectile
		Destroy(gameObject);
	}

	#endregion
}
