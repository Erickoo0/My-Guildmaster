using System;
using Unity.Cinemachine;
using UnityEngine;
/// <summary>
/// Receives incoming combat damage, manages invulnerability frames, resolves damage with crits and Defense,
/// routes damage through Health.ApplyDamage (Shield absorption first), and triggers hit feedback.
/// </summary>
[RequireComponent(typeof(Collider2D))]
[RequireComponent(typeof(Rigidbody2D))]
public class HurtBox : MonoBehaviour, IDamagable
{
	[Header("References")]
	[Tooltip("If null, will look for a Health component on the same GameObject")]
	[SerializeField] private Health _health;

	[Header("Audio Settings")]
	[SerializeField] private SoundCueSo _lightHitSfx;
	[SerializeField] private SoundCueSo _heavyHitSfx;

	private EntityMover _entityMover;
	private FlashShader _flashShader;
	private CinemachineImpulseSource _impulseSource;
	private float _invulnerabilityTimer;
	private bool _isDashInvulnerable;
	private bool _isSpawnInvulnerable;
	private SquashAndStretch _squashAndStretch;

	public bool IsInvulnerable => _isDashInvulnerable || _isSpawnInvulnerable || _invulnerabilityTimer > 0f;

	/// <summary>
	/// Fired whenever a valid hit deals damage to this HurtBox.
	/// Used by ControllerEntity for Passive/Neutral/Off-range aggro reactions
	/// </summary>
	public event Action<DamageData> OnDamaged;

	#region UNITY_LIFECYCLE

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

	private void OnDisable()
	{
		_isDashInvulnerable = false;
		_isSpawnInvulnerable = false;
	}

	#endregion

	#region PUBLIC_API

	/// <summary>
	/// Toggles dash invulnerability independently of post-hit i-frames so dashing never clobbers hit timers.
	/// </summary>
	public void SetDashInvulnerable(bool isInvulnerable) => _isDashInvulnerable = isInvulnerable;

	/// <summary>
	/// Toggles spawn-in invulnerability independently of dash and post-hit i-frames.
	/// </summary>
	public void SetSpawnInvulnerable(bool isInvulnerable) => _isSpawnInvulnerable = isInvulnerable;

	/// <summary>
	/// Processes an incoming hit, applying resolved damage, invulnerability FX, and knockback.
	/// </summary>
	public void TakeDamage(DamageData damageData)
	{
		// 1. Ignore hits and knockback if this entity has already fainted or died
		if (_health == null || _health.IsDead)
			return;

		// 2. Ignore hits while dashing or spawning in
		if (_isDashInvulnerable || _isSpawnInvulnerable)
			return;

		// 3. Ignore hits while invulnerable unless this is a bonus hit
		if (_invulnerabilityTimer > 0f && !damageData.IsBonusHit) return;

		// 4. Resolve and apply final damage to Shield and Health
		float finalDamage = DamageCalculator.CalculateFinalDamage(
			damageData.Amount,
			damageData.Type,
			damageData.Source,
			gameObject,
			out bool isCrit,
			damageData.CritChanceBonus,
			damageData.CritDamageBonus
			);

		_health.ApplyDamage(finalDamage, isCrit);

		// 5. Trigger hit flash, invulnerability blinking, squash-and-stretch, and hit audio on non-bonus hits
		if (!damageData.IsBonusHit)
		{
			_invulnerabilityTimer = damageData.InvulnerableTimer;

			if (_flashShader != null)
			{
				_flashShader.ApplyFlash();

				if (_invulnerabilityTimer > 0f)
					_flashShader.SetBlinking(true);
			}

			if (_squashAndStretch != null)
			{
				float squashIntensity = CombatImpactPresets.GetSquashIntensity(damageData.KnockbackTier);

				// Give critical hits a subtle extra tactile squash pop even on Light attacks
				if (isCrit)
					squashIntensity = Mathf.Max(squashIntensity, 0.2f) * 1.15f;

				if (squashIntensity > 0f)
					_squashAndStretch.SquishAndSquash(squashIntensity);
			}

			PlayHitSfx(damageData.KnockbackTier);
		}

		// 6. Apply knockback ONLY when this attack actually carries knockback (Light/None skip knockback completely)
		if (_entityMover != null && damageData.KnockbackForce > 0f && damageData.KnockbackDuration > 0f)
		{
			_entityMover.ApplyKnockback(
				damageData.Direction,
				damageData.KnockbackForce,
				damageData.KnockbackDuration,
				damageData.KnockbackHeight,
				damageData.Source
				);
		}

		// 7. Trigger directional scaled screen shake and micro hit stop when the player is involved
		bool involvesPlayer = CompareTag("Player") || (damageData.Source != null && damageData.Source.CompareTag("Player"));
		if (involvesPlayer)
		{
			TriggerDirectionalScreenShake(damageData);

			float hitStopDuration = CombatImpactPresets.GetHitStopDuration(damageData.KnockbackTier);
			if (hitStopDuration > 0f && HitstopManager.Instance != null)
				HitstopManager.Instance.TriggerHitstop(hitStopDuration);
		}

		// 8. Notify listeners
		OnDamaged?.Invoke(damageData);
	}

	#endregion

	#region HELPERS

	/// <summary>
	/// Fires a directional Cinemachine impulse scaled by CombatImpactPresets.GetScreenShakeIntensity.
	/// </summary>
	/// <param name="damageData"></param>
	private void TriggerDirectionalScreenShake(DamageData damageData)
	{
		if (_impulseSource == null)
			return;

		float shakeIntensity = CombatImpactPresets.GetScreenShakeIntensity(damageData.KnockbackTier);
		if (shakeIntensity <= 0f)
			return;

		Vector2 shakeDirection = damageData.Direction != Vector2.zero
			? damageData.Direction.normalized
			: Vector2.down;

		// Scale impulse velocity gently along the impact direction so heavy hits feel directional and light hits dont
		Vector3 velocity = new Vector3(shakeDirection.x, shakeDirection.y, 0f) * (shakeIntensity * 0.35f);
		_impulseSource.GenerateImpulseWithVelocity(velocity);
	}

	private void PlayHitSfx(KnockbackTier knockbackTier)
	{
		if (AudioManager.Instance == null)
			return;

		SoundCueSo soundCue = knockbackTier == KnockbackTier.Heavy
			? (_heavyHitSfx != null ? _heavyHitSfx : _lightHitSfx)
			: _lightHitSfx;
		if (soundCue != null)
			AudioManager.Instance.PlaySfx(soundCue);
	}

	#endregion
}
