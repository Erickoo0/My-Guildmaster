using System;
using UnityEngine;
/// <summary>
/// Tracks an entity's current and maximum MP for casting skills.
/// </summary>
public class Mana : MonoBehaviour
{
	[Header("MP Settings")]
	[SerializeField] private float _mpBase = 100f;
	[SerializeField] private float _mpPerLvl = 10f;

	[Header("References")]
	[Tooltip("The actual object the mana component belongs to")]
	[SerializeField] private GameObject entityRoot;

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

	#region LIFECYCLE

	private void Awake()
	{
		if (entityRoot == null) entityRoot = gameObject;

		MpMax = Mathf.Max(0f, _mpBase);
		_mpCurrent = MpMax;
	}

	#endregion

	public event Action OnMpUpdated;

	#region MANA_OPERATIONS

	/// <summary>
	/// Recalculates maximum MP from the entity's level.
	/// Pass refillToMax = false (e.g., on save load) to preserve current MP clamped to the new maximum.
	/// </summary>
	public void RecalculateMaxMp(int currentLevel, bool refillToMax = true)
	{
		int levelBonus = Mathf.Max(0, currentLevel - 1);
		MpMax = Mathf.Max(0f, _mpBase + (levelBonus*_mpPerLvl));

		_mpCurrent = refillToMax ? MpMax : Mathf.Clamp(_mpCurrent, 0f, MpMax);
		OnMpUpdated?.Invoke();
	}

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
		if (!HasEnoughMp(mpCost)) return;
		MpCurrent -= mpCost;
	}

	#endregion
}
