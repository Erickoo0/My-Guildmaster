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

	#region SAVE_AND_LOAD

	public void PopulateSaveData(SaveData saveData) => saveData.GoldCurrent = _playerGold;

	public void LoadFromSaveData(SaveData saveData)
	{
		_playerGold = Mathf.Max(0, saveData.GoldCurrent);
		RefreshGoldUI();
		EventBus.NotifyGoldChanged(_playerGold);
	}

	#endregion

	#region CURRENCY_OPERATIONS

	/// <summary>
	/// Returns true if the player has at least the requested gold amount.
	/// </summary>
	public bool CanAfford(int amount) => amount <= 0 || _playerGold >= amount;

	/// <summary>
	/// Adds gold to the player's balance and updates HUD/listeners.
	/// </summary>
	public void AddGold(int amount)
	{
		if (amount <= 0)
			return;

		_playerGold += amount;
		RefreshGoldUI();
		EventBus.NotifyGoldChanged(_playerGold);
	}

	/// <summary>
	/// Attempts to deduct the specified gold amount. Returns false without modifying gold if insufficient.
	/// </summary>
	public bool TrySpendGold(int amount)
	{
		if (amount <= 0)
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

	private void RefreshGoldUI()
	{
		if (_goldText != null)
			_goldText.text = _playerGold.ToString();
	}

	#endregion
}
