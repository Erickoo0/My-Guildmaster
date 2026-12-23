using System;
using UnityEngine;
/// <summary>
/// Tracks an entity's current and maximum MP for casting skills.
/// </summary>
public class Mana : MonoBehaviour
{
	[Header("References")]
	[Tooltip("The actual object the mana component belongs to")]
	[SerializeField] private GameObject entityRoot;

	[Header("MP Scaling Settings")]
	[SerializeField, Min(0f)] private float _mpLvl1 = 100f;
	[SerializeField, Min(0f)] private float _mpLvl100 = 500f;

	private EntityStats _entityStats;
	private int _lastCalculatedLevel = 1;
	private float _mpCurrent;

	public float MpMax { get; private set; }
	public float MpCurrent
	{
		get => _mpCurrent;
		set
		{
			float mpPrevious = _mpCurrent;
			_mpCurrent = Mathf.Clamp(value, 0f, MpMax);

			if (!Mathf.Approximately(_mpCurrent, mpPrevious))
				OnMpUpdated?.Invoke();
		}
	}

	public event Action OnMpUpdated;

	#region HELPERS

	private void HandleStatsRecalculated()
	{
		RecalculateMaxMp(_lastCalculatedLevel, refillToMax: false);
	}

	#endregion


	#region UNITY_LIFECYCLE

	private void Awake()
	{
		if (entityRoot == null)
			entityRoot = gameObject;

		_entityStats = GetComponent<EntityStats>();

		MpMax = Mathf.Max(0f, _mpLvl1);
		_mpCurrent = MpMax;
	}

	private void OnEnable()
	{
		if (_entityStats != null)
			_entityStats.OnStatsRecalculated += HandleStatsRecalculated;
	}

	private void OnDisable()
	{
		if (_entityStats != null)
			_entityStats.OnStatsRecalculated -= HandleStatsRecalculated;
	}

	#endregion

	#region PUBLIC_API

	/// <summary>
	/// Recalculates maximum MP linearly (100 -> 500) plus any <see cref="EntityStatType.MaxMp"/> modifiers.
	/// Pass refillToMax = false (e.g., on save load or gear swap) to preserve current MP clamped to the new maximum.
	/// </summary>
	public void RecalculateMaxMp(int currentLevel, bool refillToMax = true)
	{
		_lastCalculatedLevel = Mathf.Max(1, currentLevel);

		// 1. Evaluate linear base MaxMP
		float levelBaseMaxMp = ProgressionFormulas.CalculateLinearStat(_mpLvl1, _mpLvl100, _lastCalculatedLevel);

		// 2. Apply any Flat/Percent modifiers
		float modifiedMaxMp = _entityStats != null ? _entityStats.EvaluateModifiedStat(EntityStatType.MaxMp, levelBaseMaxMp) : levelBaseMaxMp;

		// 3. Update Mp values
		MpMax = Mathf.Max(0f, Mathf.Round(modifiedMaxMp));
		_mpCurrent = refillToMax ? MpMax : Mathf.Clamp(_mpCurrent, 0f, MpMax);
		OnMpUpdated?.Invoke();
	}

	/// <summary>
	/// Restores MP to 100% max.
	/// </summary>
	public void RestoreFull() => MpCurrent = MpMax;

	/// <summary>
	/// Sets current MP directly and notifies UI listeners (used for save/load restoration).
	/// </summary>
	public void SetMpSilent(float mpAmount)
	{
		_mpCurrent = Mathf.Clamp(mpAmount, 0f, MpMax);
		OnMpUpdated?.Invoke();
	}

	/// <summary>
	/// Restores MP immediately by the given amount.
	/// </summary>
	public void MpHealInstant(float mpHealAmount)
	{
		MpCurrent += mpHealAmount;
	}

	/// <summary>
	/// Returns true when the entity has at least the requested amount of MP available.
	/// </summary>
	public bool HasEnoughMp(float mpCost)
	{
		return MpCurrent >= mpCost;
	}

	/// <summary>
	/// Spends the given MP cost when enough MP is available.
	/// </summary>
	public void ConsumeMp(float mpCost)
	{
		if (!HasEnoughMp(mpCost))
			return;

		MpCurrent -= mpCost;
	}

	#endregion
}
