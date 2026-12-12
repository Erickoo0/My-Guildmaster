using System;
using TMPro;
using UnityEngine;
using UnityEngine.Serialization;
/// <summary>
/// Manages player gold currency, persistence, and HUD display.
/// </summary>
public class GoldManager : MonoBehaviour, ISaveable
{
	[Header("References")]
	[FormerlySerializedAs("goldText")]
	[SerializeField] private TextMeshProUGUI _goldText;

	private int _playerGold;

	public static GoldManager Instance { get; private set; }
	public int CurrentGold => _playerGold;
	public int LoadPriority => 20;

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void ResetStatics()
	{
		Instance = null;
	}

	#region PRIVATE_HELPERS

	private void RefreshGoldUI()
	{
		if (_goldText != null)
			_goldText.text = _playerGold.ToString();
	}

	#endregion

	#region UNITY_LIFECYCLE

	private void Awake()
	{
		if (Instance != null && Instance != this)
		{
			Destroy(gameObject);
			return;
		}

		Instance = this;
		RefreshGoldUI();
	}

	private void OnDestroy()
	{
		if (Instance == this)
			Instance = null;
	}

	#endregion

	#region SAVE_LOAD

	/// <summary>
	/// Stores the player's current gold balance in <paramref name="saveData"/>.
	/// </summary>
	public void PopulateSaveData(SaveData saveData)
	{
		if (saveData == null)
			return;

		saveData.GoldCurrent = _playerGold;
	}

	/// <summary>
	/// Restores the player's gold balance from <paramref name="saveData"/> and refreshes listeners.
	/// </summary>
	public void LoadFromSaveData(SaveData saveData)
	{
		if (saveData == null)
			return;

		_playerGold = Mathf.Max(0, saveData.GoldCurrent);
		RefreshGoldUI();
		EventBus.NotifyGoldChanged(_playerGold);
	}

	#endregion

	#region CURRENCY_OPERATIONS

	/// <summary>
	/// Returns true if <paramref name="amount"/> is non-negative and the player has at least that much gold.
	/// </summary>
	public bool CanAfford(int amount)
	{
		if (amount < 0)
			return false;

		return _playerGold >= amount;
	}

	/// <summary>
	/// Adds gold to the player's balance (clamped to <see cref="int.MaxValue"/>) and updates HUD/listeners.
	/// </summary>
	public void AddGold(int amount)
	{
		if (amount <= 0)
			return;

		_playerGold = (int)Math.Min(int.MaxValue, (long)_playerGold + amount);
		RefreshGoldUI();
		EventBus.NotifyGoldChanged(_playerGold);
	}

	/// <summary>
	/// Attempts to deduct the specified gold amount. Returns false without modifying gold if negative or insufficient.
	/// </summary>
	public bool TrySpendGold(int amount)
	{
		if (amount < 0)
			return false;

		if (amount == 0)
			return true;

		if (!CanAfford(amount))
			return false;

		_playerGold -= amount;
		RefreshGoldUI();
		EventBus.NotifyGoldChanged(_playerGold);
		return true;
	}

	/// <summary>
	/// Removes gold from the player's balance, clamping at zero.
	/// </summary>
	public void RemoveGold(int amount)
	{
		if (amount <= 0)
			return;

		_playerGold = Mathf.Max(0, _playerGold - amount);
		RefreshGoldUI();
		EventBus.NotifyGoldChanged(_playerGold);
	}

	#endregion
}
