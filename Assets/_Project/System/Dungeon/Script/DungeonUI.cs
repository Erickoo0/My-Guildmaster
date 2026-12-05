using TMPro;
using UnityEngine;
/// <summary>
/// Displays dungeon-specific HUD elements (round number and total enemies remaining)
/// and forwards round announcements to the generic announcement banner via EventBus.
/// </summary>
public class DungeonUI : MonoBehaviour
{
	[Header("HUD")]
	[SerializeField] private TextMeshProUGUI roundText;
	[SerializeField] private TextMeshProUGUI enemiesRemainingText;

	private DungeonController _dungeonController;

	#region LIFECYCLE

	private void Awake()
	{
		_dungeonController = GetComponent<DungeonController>();

		// Hide dungeon HUD elements until a dungeon becomes active
		SetHudVisible(false);
	}

	private void OnEnable()
	{
		if (_dungeonController == null)
			return;

		_dungeonController.OnDungeonStarted += HandleDungeonStarted;
		_dungeonController.OnDungeonEnded += HandleDungeonEnded;
		_dungeonController.OnRoundStarted += HandleRoundStarted;
		_dungeonController.OnEnemiesRemainingChanged += HandleEnemiesRemainingChanged;
	}

	private void OnDisable()
	{
		if (_dungeonController == null)
			return;

		_dungeonController.OnDungeonStarted -= HandleDungeonStarted;
		_dungeonController.OnDungeonEnded -= HandleDungeonEnded;
		_dungeonController.OnRoundStarted -= HandleRoundStarted;
		_dungeonController.OnEnemiesRemainingChanged -= HandleEnemiesRemainingChanged;
	}

	#endregion

	#region HUD_UPDATES

	private void HandleDungeonStarted()
	{
		SetHudVisible(true);
	}

	private void HandleDungeonEnded()
	{
		SetHudVisible(false);
		EventBus.RequestClearAnnouncement();
	}

	private void HandleRoundStarted(int roundNumber)
	{
		if (roundText != null)
			roundText.text = $"Round: {roundNumber}";

		EventBus.RequestAnnouncement($"Round {roundNumber} Started!");
	}

	private void HandleEnemiesRemainingChanged(int enemyCount)
	{
		if (enemiesRemainingText != null)
			enemiesRemainingText.text = $"Enemies Remaining: {enemyCount}";
	}

	private void SetHudVisible(bool isVisible)
	{
		if (roundText != null)
			roundText.gameObject.SetActive(isVisible);

		if (enemiesRemainingText != null)
			enemiesRemainingText.gameObject.SetActive(isVisible);
	}

	#endregion
}
