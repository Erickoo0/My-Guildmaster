using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
/// <summary>
/// Modal UI controller for major reward presentations (Dungeon loot, Quest completions).
/// Integrates with <see cref="UIManager"/> and ensures closing via button click or ESC
/// always fires the completion callback exactly once.
/// </summary>
public class RewardUI : MonoBehaviour
{
	[Header("References")]
	[SerializeField] private GameObject _rewardsMenuPanel;
	[SerializeField] private TextMeshProUGUI _titleText;
	[SerializeField] private TextMeshProUGUI _subtitleText;
	[SerializeField] private Transform _rewardsSlotContainer;
	[SerializeField] private RewardSlotUI _rewardSlotPrefab;

	[Header("Confirm Button")]
	[SerializeField] private Button _confirmButton;
	[SerializeField] private TextMeshProUGUI _confirmButtonText;

	[Header("Default Icons")]
	[SerializeField] private Sprite _goldIcon;
	[SerializeField] private Sprite _xpIcon;
	[SerializeField] private Sprite _defaultIcon;

	[Header("Audio")]
	[SerializeField] private SoundCueSo _rewardOpenSfx;
	private readonly List<GameObject> _spawnedSlots = new List<GameObject>();
	private Action _activeOnClosed;
	private bool _isOpen;

	private UIFeedbackSpawnStaggered _uiFeedbackSpawnStaggered;

	#region UNITY_LIFECYCLE

	private void Awake()
	{
		_uiFeedbackSpawnStaggered = GetComponent<UIFeedbackSpawnStaggered>();
		if (_rewardsMenuPanel != null)
			_rewardsMenuPanel.SetActive(false);
	}

	private void OnEnable()
	{
		EventBus.OnRewardMenuRequested += HandleRewardMenuRequested;
		EventBus.OnMenuClosed += HandleMenuClosed;

		if (_confirmButton != null)
			_confirmButton.onClick.AddListener(HandleConfirmClicked);
	}

	private void OnDisable()
	{
		EventBus.OnRewardMenuRequested -= HandleRewardMenuRequested;
		EventBus.OnMenuClosed -= HandleMenuClosed;

		if (_confirmButton != null)
			_confirmButton.onClick.RemoveListener(HandleConfirmClicked);
	}

	private void OnDestroy() => ClearSlots();

	#endregion

	#region EVENT_HANDLERS

	private void HandleRewardMenuRequested(RewardMenuRequest request)
	{
		if (_rewardsMenuPanel == null)
		{
			request.OnClosed?.Invoke();
			return;
		}

		// If another reward modal was somehow already open, finish its callback so waiters never hang
		if (_isOpen && _activeOnClosed != null)
		{
			Action previousCallback = _activeOnClosed;
			_activeOnClosed = null;
			previousCallback.Invoke();
		}

		_isOpen = true;
		_activeOnClosed = request.OnClosed;

		// 1. Populate UI elements
		if (_titleText != null)
			_titleText.text = !string.IsNullOrWhiteSpace(request.Title) ? request.Title : "Rewards";

		if (_subtitleText != null)
		{
			bool hasSubtitle = !string.IsNullOrWhiteSpace(request.Subtitle);
			_subtitleText.gameObject.SetActive(hasSubtitle);
			_subtitleText.text = hasSubtitle ? request.Subtitle : string.Empty;
		}

		if (_confirmButtonText != null)
			_confirmButtonText.text = !string.IsNullOrWhiteSpace(request.ConfirmButtonText) ? request.ConfirmButtonText : "Continue";

		// 2. Spawn reward slots
		PopulateSlots(request.Entries);

		// 3. Open panel via UIManager / EventBus
		EventBus.RequestOpenMenu(_rewardsMenuPanel);

		// 4. Play optional SoundCue and staggered slot entrance
		if (_rewardOpenSfx != null && AudioManager.Instance != null)
			AudioManager.Instance.PlaySfx(_rewardOpenSfx);

		if (_uiFeedbackSpawnStaggered != null && _rewardsSlotContainer != null)
			_uiFeedbackSpawnStaggered.PlayEntranceFromContainer(_rewardsSlotContainer);
	}

	private void HandleConfirmClicked()
	{
		if (_isOpen && _rewardsMenuPanel != null)
			EventBus.RequestCloseMenu(_rewardsMenuPanel);
	}

	private void HandleMenuClosed(GameObject closedMenu)
	{
		if (!_isOpen || closedMenu != _rewardsMenuPanel)
			return;

		_isOpen = false;
		Action callback = _activeOnClosed;
		_activeOnClosed = null;
		ClearSlots();

		callback?.Invoke();
	}

	#endregion

	#region HELPERS

	private void PopulateSlots(List<RewardDisplayEntry> entries)
	{
		ClearSlots();

		if (entries == null || _rewardSlotPrefab == null || _rewardsSlotContainer == null)
			return;

		for (int i = 0; i < entries.Count; i++)
		{
			RewardSlotUI slot = Instantiate(_rewardSlotPrefab, _rewardsSlotContainer);
			slot.Setup(entries[i], ResolveFallbackIcon(entries[i].Category));
			_spawnedSlots.Add(slot.gameObject);
		}
	}

	private void ClearSlots()
	{
		for (int i = 0; i < _spawnedSlots.Count; i++)
		{
			if (_spawnedSlots[i] != null)
			{
				_spawnedSlots[i].SetActive(false);
				Destroy(_spawnedSlots[i]);
			}
		}
		_spawnedSlots.Clear();
	}

	private Sprite ResolveFallbackIcon(RewardDisplayCategory category)
	{
		return category switch
		{
			RewardDisplayCategory.Gold => _goldIcon != null ? _goldIcon : _defaultIcon,
			RewardDisplayCategory.Xp => _xpIcon != null ? _xpIcon : _defaultIcon,
			_ => _defaultIcon
		};
	}

	#endregion
}
