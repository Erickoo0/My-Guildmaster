using System;
using UnityEngine;
/// <summary>
/// Tracks an entity's current and maximum HP, floating combat text notifications, and death handling.
/// </summary>
public class Health : MonoBehaviour
{

	[Header("References")]
	[Tooltip("The actual object the health component belongs to")]
	[SerializeField] private GameObject entityRoot;

	[Header("HP Settings")]
	[SerializeField] private float hpBase = 100f;
	[SerializeField] private float hpPerLvl = 10f;

	[Header("Behavior Settings")]
	[SerializeField] private bool destroyOnDeath = true;

	[Header("Audio Settings")]
	[SerializeField] private SoundCueSo _deathSfx;
	[SerializeField] private bool _useDefaultDeathSfx = true;

	[HideInInspector] public float HpMax;
	private float _hpCurrent;
	private bool _isDead;

	public bool IsDead => _isDead;

	public float HpCurrent
	{
		get => _hpCurrent;
		set
		{
			// 1. Clamp the new HP and reset death state if restored above zero
			float hpPrevious = _hpCurrent;
			_hpCurrent = Mathf.Clamp(value, 0f, HpMax);

			if (_hpCurrent > 0f)
				_isDead = false;

			// 2. Emit floating combat text and notify listeners when HP changes
			if (!Mathf.Approximately(_hpCurrent, hpPrevious))
			{
				int differenceRounded = Mathf.RoundToInt(_hpCurrent - hpPrevious);
				if (differenceRounded != 0)
					EventBus.RequestFloatingText(differenceRounded, transform.position);

				OnHpUpdated?.Invoke();
			}

			// 3. Trigger death once when HP reaches zero
			if (_hpCurrent <= 0f && !_isDead)
				SetDead();
		}
	}

	#region LIFECYCLE

	private void Awake()
	{
		if (entityRoot == null) entityRoot = gameObject;

		// Assign directly so spawning an entity does not emit floating heal text
		HpMax = Mathf.Max(0f, hpBase);
		_hpCurrent = HpMax;
		_isDead = false;
	}

	#endregion
	public event Action OnHpUpdated;
	public event Action OnDeath;

	#region HELPERS

	private void SetDead()
	{
		_isDead = true;
		OnDeath?.Invoke();
		EventBus.RequestEntityDeathUpdate(entityRoot);

		if (AudioManager.Instance != null)
		{
			SoundCueSo cueToPlay = _deathSfx != null
				? _deathSfx
				: (_useDefaultDeathSfx ? AudioManager.Instance.DefaultDeathSfx : null);
			AudioManager.Instance.PlaySfx(cueToPlay);
		}

		if (destroyOnDeath)
			Destroy(entityRoot);
	}

	#endregion

	#region PUBLIC_API

	/// <summary>
	/// Recalculates maximum HP from the entity's level.
	/// Pass refillToMax = false (e.g., on save load) to preserve current HP clamped to the new maximum.
	/// </summary>
	public void RecalculateMaxHp(int currentLevel, bool refillToMax = true)
	{
		int levelBonus = Mathf.Max(0, currentLevel - 1);
		HpMax = Mathf.Max(0f, hpBase + (levelBonus*hpPerLvl));

		_hpCurrent = refillToMax ? HpMax : Mathf.Clamp(_hpCurrent, 0f, HpMax);
		if (_hpCurrent > 0f)
			_isDead = false;

		OnHpUpdated?.Invoke();
	}

	/// <summary>
	/// Sets current HP directly without emitting floating combat text (used for save/load and initialization).
	/// </summary>
	public void SetHpSilent(float hpAmount)
	{
		_hpCurrent = Mathf.Clamp(hpAmount, 0f, HpMax);
		_isDead = _hpCurrent <= 0f;
		OnHpUpdated?.Invoke();
	}

	/// <summary>
	/// Heals the entity immediately by the given amount, triggering floating text and UI updates.
	/// </summary>
	public void HpHealInstant(float hpHealAmount)
	{
		HpCurrent += hpHealAmount;
	}

	#endregion
}
