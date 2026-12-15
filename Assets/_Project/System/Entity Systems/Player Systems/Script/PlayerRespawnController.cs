using System.Collections;
using System.Collections.Generic;
using UnityEngine;
/// <summary>
/// Orchestrates player fainting: ends active dungeon runs, displays the faint banner,
/// opens Dungeon Rewards UI, fades to the city respawn point, restores 100% HP/MP silently,
/// and drops any overflow reward items safely at the player's feet in the city.
/// </summary>
public class PlayerRespawnController : MonoBehaviour
{
	[Header("City Respawn Destination")]
	[SerializeField] private PointOfInterest _cityRespawnPoint;

	[Header("Faint Sequence Settings")]
	[SerializeField] private string _faintBannerTitle = "You Have Fainted";
	[SerializeField] private string _dungeonConfirmButtonText = "Return to City";
	[SerializeField, Min(0f)] private float _faintBannerDelay = 2.0f;

	private ControllerPlayer _controllerPlayer;
	private bool _isHandlingDeath;
	private Health _playerHealth;
	private Mana _playerMana;

	#region UNITY_LIFECYCLE

	private void Start()
	{
		GameObject player = GameObject.FindGameObjectWithTag("Player");
		if (player != null)
			_controllerPlayer = player.GetComponent<ControllerPlayer>();

		if (PlayerStatsManager.Instance != null)
		{
			if (PlayerStatsManager.Instance.HealthComponent != null)
			{
				_playerHealth = PlayerStatsManager.Instance.HealthComponent;
				_playerHealth.OnDeath += HandlePlayerFainted;
			}

			_playerMana = PlayerStatsManager.Instance.ManaComponent;
		}
	}

	private void OnDestroy()
	{
		if (_playerHealth != null)
		{
			_playerHealth.OnDeath -= HandlePlayerFainted;
			_playerHealth = null;
		}

		_playerMana = null;
	}

	#endregion

	#region FAINT_AND_RESPAWN_FLOW

	private void HandlePlayerFainted()
	{
		if (_isHandlingDeath)
			return;

		_isHandlingDeath = true;
		StartCoroutine(FaintSequenceRoutine());
	}

	private IEnumerator FaintSequenceRoutine()
	{
		// 1. Close any open gameplay menus, snapshot & clear active dungeon immediately, and lock controls
		EventBus.RequestCloseAllMenus();
		LockPlayerControls();

		DungeonData endedDungeon = null;
		int roundReached = 0;
		bool wasInDungeon = DungeonController.Instance != null
			&& DungeonController.Instance.EndRunForFaint(out endedDungeon, out roundReached);

		// Wait one frame so UIManager finishes menu-close restoration before locking controls cleanly
		yield return null;
		LockPlayerControls();

		// 2. Show faint banner (runs AFTER EndRunForFaint clears any active round banner)
		EventBus.RequestAnnouncement(AnnouncementRequest.Banner(
			title: _faintBannerTitle,
			preset: AnnouncementPreset.Danger,
			interruptCurrent: true));

		if (_faintBannerDelay > 0f)
			yield return new WaitForSeconds(_faintBannerDelay);

		// 3. Present Dungeon Rewards modal if fainting ended an active dungeon run
		List<ItemInstance> deferredOverflow = null;
		if (wasInDungeon && endedDungeon != null)
		{
			List<Reward> dungeonRewards = DungeonRewardGenerator.GenerateRewards(endedDungeon, roundReached);
			string modalTitle = !string.IsNullOrWhiteSpace(endedDungeon.RewardSettings?.RewardMenuTitle)
				? endedDungeon.RewardSettings.RewardMenuTitle
				: "Dungeon Rewards";

			bool modalClosed = false;
			deferredOverflow = RewardService.Grant(
				rewards: dungeonRewards,
				showRewardMenu: true,
				modalTitle: modalTitle,
				modalSubtitle: $"Reached Round {roundReached}",
				confirmButtonText: _dungeonConfirmButtonText,
				onModalClosed: () => modalClosed = true,
				deferOverflowDrop: true,
				showModalEvenIfEmpty: true);

			// Wait until player clicks "Return to City" or presses ESC
			while (!modalClosed)
				yield return null;

			// Wait one frame so UIManager finishes menu cleanup before locking for the fade transition
			yield return null;
		}

		// 4. Fade out, teleport to city, restore 100% HP/MP silently, and fade back in
		yield return StartCoroutine(RespawnInCityRoutine(deferredOverflow));
		_isHandlingDeath = false;
	}

	private IEnumerator RespawnInCityRoutine(List<ItemInstance> deferredOverflow)
	{
		// 1. Keep controls locked during fade-out
		LockPlayerControls();

		if (FadeController.Instance != null)
			yield return FadeController.Instance.FadeOut();

		// 2. Move player and PlayerStatsManager to the city respawn POI
		Vector3 respawnPosition = _cityRespawnPoint != null
			? _cityRespawnPoint.transform.position
			: (_controllerPlayer != null ? _controllerPlayer.transform.position : Vector3.zero);

		if (_controllerPlayer != null)
			_controllerPlayer.transform.position = respawnPosition;

		if (PlayerStatsManager.Instance != null)
			PlayerStatsManager.Instance.transform.position = respawnPosition;

		// 3. Update active location (updates CameraManager bounds/zoom and confirms dungeon reset)
		GameLocationSo respawnLocation = _cityRespawnPoint != null ? _cityRespawnPoint.Location : null;
		if (LocationManager.Instance != null && respawnLocation != null)
			LocationManager.Instance.UpdateLocation(respawnLocation);

		// 4. Orient sprite and silently restore 100% HP & MP (no floating heal numbers)
		if (_cityRespawnPoint != null && _controllerPlayer != null && _controllerPlayer.EntityAnimator != null)
			_controllerPlayer.EntityAnimator.FaceDirection(_cityRespawnPoint.lookDirection);

		RestoreVitalsSilent();
		EventBus.RequestClearAnnouncement();

		// 5. Brief settle delay for Cinemachine, then fade in
		yield return new WaitForSeconds(0.1f);

		if (FadeController.Instance != null)
			yield return FadeController.Instance.FadeIn();

		// 6. Drop any full-inventory overflow items safely at the player's feet in the city
		if (deferredOverflow != null && deferredOverflow.Count > 0)
			RewardService.DropOverflowItems(deferredOverflow, respawnPosition);

		// 7. Restore player input & announce city arrival
		UnlockPlayerControls();

		if (respawnLocation != null)
			EventBus.RequestAnnouncement(respawnLocation.DisplayName);
	}

	#endregion

	#region HELPERS

	private void LockPlayerControls()
	{
		if (_controllerPlayer != null)
		{
			_controllerPlayer.SetCanMove(false);

			if (_controllerPlayer.StateMachine != null && _controllerPlayer.IdleState != null)
				_controllerPlayer.StateMachine.ChangeState(_controllerPlayer.IdleState);
		}

		if (PlayerInputManager.Instance != null && PlayerInputManager.Instance.PlayerInput != null)
			PlayerInputManager.Instance.PlayerInput.SwitchCurrentActionMap("UI");
	}

	private void UnlockPlayerControls()
	{
		if (_controllerPlayer != null)
			_controllerPlayer.SetCanMove(true);

		if (PlayerInputManager.Instance != null && PlayerInputManager.Instance.PlayerInput != null)
			PlayerInputManager.Instance.PlayerInput.SwitchCurrentActionMap("Player");
	}

	private void RestoreVitalsSilent()
	{
		if (_playerHealth != null)
			_playerHealth.SetHpSilent(_playerHealth.HpMax);

		if (_playerMana != null)
			_playerMana.SetMpSilent(_playerMana.MpMax);
	}

	#endregion
}
