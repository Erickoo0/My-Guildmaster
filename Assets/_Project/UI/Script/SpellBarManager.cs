using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
/// <summary>
/// Manages the player's HUD spell bar icons, keybind labels, and live cooldown overlays.
/// </summary>
public class SpellBarManager : MonoBehaviour
{
	[Header("Player Reference")]
	[SerializeField] private ControllerPlayer _controllerPlayer;

	[Header("Q Slot")]
	[SerializeField] private Image _qIcon;
	[SerializeField] private TextMeshProUGUI _qText;
	[SerializeField] private Image _qCooldown;
	[SerializeField] private TextMeshProUGUI _qCooldownText;

	[Header("E Slot")]
	[SerializeField] private Image _eIcon;
	[SerializeField] private TextMeshProUGUI _eText;
	[SerializeField] private Image _eCooldown;
	[SerializeField] private TextMeshProUGUI _eCooldownText;

	[Header("R Slot")]
	[SerializeField] private Image _rIcon;
	[SerializeField] private TextMeshProUGUI _rText;
	[SerializeField] private Image _rCooldown;
	[SerializeField] private TextMeshProUGUI _rCooldownText;

	[Header("F Slot")]
	[SerializeField] private Image _fIcon;
	[SerializeField] private TextMeshProUGUI _fText;
	[SerializeField] private Image _fCooldown;
	[SerializeField] private TextMeshProUGUI _fCooldownText;

	private readonly List<TrackedSkillUI> _activeSkillSlots = new List<TrackedSkillUI>();
	private Coroutine _initRoutine;
	private bool _isInitialized;

	#region PUBLIC_API

	/// <summary>
	/// Rebuilds all HUD spell bar slots from the player's current skill slots.
	/// </summary>
	public void RefreshSlots()
	{
		_activeSkillSlots.Clear();

		if (_controllerPlayer == null || _controllerPlayer.SkillController == null || _controllerPlayer.SkillController.SkillSlots == null)
			return;

		RegisterSkillSlot(1, _qIcon, _qText, _qCooldown, _qCooldownText, "Q");
		RegisterSkillSlot(2, _eIcon, _eText, _eCooldown, _eCooldownText, "E");
		RegisterSkillSlot(3, _rIcon, _rText, _rCooldown, _rCooldownText, "R");
		RegisterSkillSlot(4, _fIcon, _fText, _fCooldown, _fCooldownText, "F");

		_isInitialized = true;
	}

	#endregion

	/// <summary>
	/// Holds runtime references and cached display state for a single bound spell slot.
	/// </summary>
	private class TrackedSkillUI
	{
		public Image CooldownImage;
		public TextMeshProUGUI CooldownText;
		public int LastDisplayedSeconds;
		public PlayerSkillStateBase PlayerSkillState;
	}

	#region LIFECYCLE

	private void OnEnable()
	{
		if (!_isInitialized)
			_initRoutine = StartCoroutine(InitializeSlotsDeferred());
	}

	private void Update()
	{
		if (PauseManager.IsGamePaused || _activeSkillSlots.Count == 0)
			return;

		if (_controllerPlayer == null || _controllerPlayer.SkillController == null)
			return;

		SkillControllerPlayer skillController = _controllerPlayer.SkillController;

		foreach (TrackedSkillUI skillUI in _activeSkillSlots)
		{
			UpdateSkillSlotCooldown(skillController, skillUI);
		}
	}

	private void OnDisable()
	{
		if (_initRoutine != null)
		{
			StopCoroutine(_initRoutine);
			_initRoutine = null;
		}
	}

	#endregion

	#region HELPERS

	private IEnumerator InitializeSlotsDeferred()
	{
		// Wait 1 frame to guarantee SkillControllerPlayer has finished its Start() setup
		yield return null;
		_initRoutine = null;

		RefreshSlots();
	}

	private void UpdateSkillSlotCooldown(SkillControllerPlayer skillController, TrackedSkillUI skillUI)
	{
		if (skillUI.PlayerSkillState?.SkillDataInstance == null)
			return;

		string skillID = skillUI.PlayerSkillState.SkillDataInstance.ID;
		float cooldown = skillUI.PlayerSkillState.SkillDataInstance.Cooldown;

		// 1. Update radial/vertical cooldown swipe fill
		if (skillUI.CooldownImage != null)
			skillUI.CooldownImage.fillAmount = skillController.GetRemainingCooldownRatio(skillID, cooldown);

		// 2. Update integer cooldown countdown text only when the displayed second changes
		if (skillUI.CooldownText != null)
		{
			float remainingCooldown = skillController.GetRemainingCooldownTime(skillID, cooldown);

			if (remainingCooldown > 0f)
			{
				int displaySeconds = Mathf.CeilToInt(remainingCooldown);
				if (skillUI.LastDisplayedSeconds != displaySeconds)
				{
					skillUI.LastDisplayedSeconds = displaySeconds;
					skillUI.CooldownText.text = displaySeconds.ToString();
				}

				skillUI.CooldownText.enabled = true;
			} else if (skillUI.LastDisplayedSeconds != 0)
			{
				skillUI.LastDisplayedSeconds = 0;
				skillUI.CooldownText.enabled = false;
			}
		}
	}

	private void RegisterSkillSlot(int slotIndex, Image slotImage, TextMeshProUGUI slotKeybindText, Image cooldownImage, TextMeshProUGUI cooldownText, string keyName)
	{
		var skillSlots = _controllerPlayer.SkillController.SkillSlots;

		// 1. Check if the slot Index exists and has valid skill data
		if (slotIndex < skillSlots.Count && skillSlots[slotIndex] != null && skillSlots[slotIndex].SkillDataInstance != null)
		{
			PlayerSkillStateBase spell = skillSlots[slotIndex];
			SkillDataInstance spellData = spell.SkillDataInstance;

			// 2. Populate active slot visuals
			if (slotImage != null)
			{
				slotImage.sprite = spellData.Icon;
				slotImage.enabled = spellData.Icon != null;
			}

			if (slotKeybindText != null)
				slotKeybindText.text = keyName;

			if (cooldownImage != null)
			{
				cooldownImage.fillAmount = 0f;
				cooldownImage.enabled = true;
			}

			if (cooldownText != null)
			{
				cooldownText.text = "";
				cooldownText.enabled = false;
			}

			// 3. Track slot so Update() refreshes cooldown overlays
			_activeSkillSlots.Add(new TrackedSkillUI
			{
				PlayerSkillState = spell,
				CooldownImage = cooldownImage,
				CooldownText = cooldownText,
				LastDisplayedSeconds = 0
			});

			return;
		}

		// 4. Hide empty slot visuals when no skill is equipped in this slot
		if (slotImage != null)
			slotImage.enabled = false;
		if (slotKeybindText != null)
			slotKeybindText.text = "";
		if (cooldownImage != null)
			cooldownImage.enabled = false;
		if (cooldownText != null)
		{
			cooldownText.text = "";
			cooldownText.enabled = false;
		}
	}

	#endregion
}
