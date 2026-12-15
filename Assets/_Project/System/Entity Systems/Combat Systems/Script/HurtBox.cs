using Unity.Cinemachine;
using UnityEngine;
/// <summary>
/// Receives incoming combat damage, manages invulnerability frames, and triggers hit feedback.
/// </summary>
[RequireComponent(typeof(Collider2D))]
[RequireComponent(typeof(Rigidbody2D))]
public class HurtBox : MonoBehaviour, IDamagable
{
	[Header("References")]
	[Tooltip("If null, will look for a Health component on the same GameObject")]
	[SerializeField] private Health _health;

	private EntityMover _entityMover;
	private FlashShader _flashShader;
	private CinemachineImpulseSource _impulseSource;
	private float _invulnerabilityTimer;
	private SquashAndStretch _squashAndStretch;

	#region PUBLIC_API

	/// <summary>
	/// Processes an incoming hit, applying resolved damage, invulnerability FX, and knockback.
	/// </summary>
	public void TakeDamage(DamageData damageData)
	{
		// 1. Ignore hits and knockback if this entity has already fainted or died
		if (_health == null || _health.IsDead)
			return;

		// 2. Ignore hits while invulnerable unless this is a bonus hit
		if (_invulnerabilityTimer > 0f && !damageData.IsBonusHit) return;

		// 3. Resolve and apply final damage to Health
		float finalDamage = DamageCalculator.CalculateFinalDamage(
			damageData.Amount,
			damageData.Type,
			damageData.Source,
			gameObject
			);

		if (_health != null)
			_health.HpCurrent -= finalDamage;

		// 4. Start invulnerability and visual hit feedback on non-bonus hits
		if (!damageData.IsBonusHit)
		{
			_invulnerabilityTimer = damageData.InvulnerableTimer;

			if (_flashShader != null)
			{
				_flashShader.ApplyFlash();

				// Only start blinking when there is an active invulnerability timer to turn it off
				if (_invulnerabilityTimer > 0f)
					_flashShader.SetBlinking(true);
			}

			if (_squashAndStretch != null)
				_squashAndStretch.SquishAndSquash();
		}

		// 5. Apply knockback and camera impulse if supported
		if (_entityMover != null)
		{
			_entityMover.ApplyKnockback(
				damageData.Direction,
				damageData.KnockbackForce,
				damageData.KnockbackDuration,
				damageData.KnockbackHeight,
				damageData.Source
				);

			if (_impulseSource != null)
				_impulseSource.GenerateImpulse();
		}
	}

	#endregion

	#region LIFECYCLE

	private void Awake()
	{
		if (_health == null) _health = GetComponent<Health>();
		_flashShader = GetComponentInChildren<FlashShader>();
		_squashAndStretch = GetComponent<SquashAndStretch>();
		_entityMover = GetComponent<EntityMover>();
		_impulseSource = GetComponent<CinemachineImpulseSource>();
	}

	private void Update()
	{
		if (PauseManager.IsGamePaused || _invulnerabilityTimer <= 0f) return;

		_invulnerabilityTimer -= Time.deltaTime;

		// Stop blinking only when the invulnerability window finishes
		if (_invulnerabilityTimer <= 0f && _flashShader != null)
			_flashShader.SetBlinking(false);
	}

	#endregion
}
