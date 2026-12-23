using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
/// <summary>
/// Orchestrates the Skill Tree UI panel: cycles through the player's equipped skills,
/// spawns interactive SkillNodeUI buttons, and draws prerequisite connection lines.
/// </summary>
public class SkillTreeUI : MonoBehaviour
{
	[Header("References")]
	[SerializeField] private GameObject _skillTreePanel;
	[SerializeField] private RectTransform _skillNodeContainer;
	[SerializeField] private GameObject _skillNodeUIPrefab;
	[SerializeField] private TextMeshProUGUI _skillNameText;
	[SerializeField] private TextMeshProUGUI _totalSkillPointsText;
	[SerializeField] private Image _skillIcon;

	[Header("Loadout Navigation")]
	[Tooltip("Reference to the player skill controller to read active slots.")]
	[SerializeField] private SkillControllerPlayer _playerSkillController;
	[SerializeField] private Button _nextButton;
	[SerializeField] private Button _prevButton;

	[Header("Connection Lines")]
	[Tooltip("Prefab with a UI Image used as a line segment between nodes.")]
	[SerializeField] private RectTransform _connectionLinePrefab;

	[Header("Layout")]
	[SerializeField] private float _positionScale = 1f;

	private readonly List<RectTransform> _connectionLinesList = new List<RectTransform>();
	private readonly Dictionary<string, Vector2> _nodePositions = new Dictionary<string, Vector2>();
	private readonly List<SkillNodeUI> _skillNodesUIList = new List<SkillNodeUI>();
	private readonly List<RectTransform> _staggerTargetsBuffer = new List<RectTransform>();

	private SkillTree _currentSkillTree;
	private int _currentSlotIndex;
	private Level _playerLevel;
	private SkillTreeLedger _skillTreeLedger;
	private UIFeedbackSpawnStaggered _uiFeedbackSpawnStaggered;

	#region PUBLIC_API

	/// <summary>
	/// Input callback that toggles the skill tree panel and opens on the first equipped skill with a tree.
	/// </summary>
	public void ToggleMenu(InputAction.CallbackContext context)
	{
		if (!context.performed || _skillTreePanel == null) return;

		if (!_skillTreePanel.activeSelf)
		{
			EventBus.RequestOpenMenu(_skillTreePanel);

			_currentSlotIndex = GetFirstValidSlotIndex();
			LoadAndBuildSkillTree(_currentSlotIndex);
		} else
		{
			EventBus.RequestCloseMenu(_skillTreePanel);
		}
	}

	#endregion

	#region LIFECYCLE

	private void Awake()
	{
		_uiFeedbackSpawnStaggered = GetComponent<UIFeedbackSpawnStaggered>();
	}

	private void Start()
	{
		// 1. Bind navigation buttons (1 = Next, -1 = Previous)
		if (_nextButton != null) _nextButton.onClick.AddListener(HandleNextClicked);
		if (_prevButton != null) _prevButton.onClick.AddListener(HandlePrevClicked);

		// 2. Auto-locate player skill controller if not assigned in Inspector
		if (_playerSkillController == null)
			_playerSkillController = FindFirstObjectByType<SkillControllerPlayer>();

		if (_playerSkillController == null)
			Debug.LogWarning($"[SkillTreeUI] '{name}' has no SkillControllerPlayer assigned or found in scene.");

		// 3. Subscribe to player level-ups so available skill points stay in sync
		if (PlayerStatsManager.Instance != null && PlayerStatsManager.Instance.LevelComponent != null)
		{
			_playerLevel = PlayerStatsManager.Instance.LevelComponent;
			_playerLevel.OnLevelUpdated += HandlePlayerLevelUpdated;
		}
	}

	private void OnDisable() => ClearAllUI();

	private void OnDestroy()
	{
		if (_nextButton != null) _nextButton.onClick.RemoveListener(HandleNextClicked);
		if (_prevButton != null) _prevButton.onClick.RemoveListener(HandlePrevClicked);

		if (_playerLevel != null)
			_playerLevel.OnLevelUpdated -= HandlePlayerLevelUpdated;
	}

	#endregion

	#region EVENT_HANDLERS_AND_NAVIGATION

	private void HandleNextClicked() => CycleSkillSlot(1);

	private void HandlePrevClicked() => CycleSkillSlot(-1);

	private void HandlePlayerLevelUpdated()
	{
		if (_skillTreePanel != null && _skillTreePanel.activeSelf)
			RefreshAllNodesUI();
	}

	/// <summary>
	/// Computes the total skill points available for each skill tree (1 point per player level).
	/// Future Guild Research / Station bonus points can be added here in one place.
	/// </summary>
	private int GetSkillPointBudget()
	{
		Level levelComponent = _playerLevel != null
			? _playerLevel
			: PlayerStatsManager.Instance?.LevelComponent;

		int levelPoints = levelComponent != null ? levelComponent.LvlCurrent : 1;
		return Mathf.Max(1, levelPoints);
	}

	/// <summary>
	/// Cycles left (-1) or right (1) through the player's equipped skill slots,
	/// skipping empty slots or skills without a configured SkillTree.
	/// </summary>
	private void CycleSkillSlot(int direction)
	{
		if (_playerSkillController?.SkillSlots == null || _playerSkillController.SkillSlots.Count == 0)
			return;

		int maxSlots = _playerSkillController.SkillSlots.Count;

		for (int i = 1; i <= maxSlots; i++)
		{
			int checkIndex = (_currentSlotIndex + (i * direction) + maxSlots) % maxSlots;
			PlayerSkillStateBase candidateSkill = _playerSkillController.SkillSlots[checkIndex];

			if (candidateSkill != null && candidateSkill.SkillTreeInstance != null)
			{
				_currentSlotIndex = checkIndex;
				LoadAndBuildSkillTree(_currentSlotIndex);
				return;
			}
		}
	}

	private int GetFirstValidSlotIndex()
	{
		if (_playerSkillController?.SkillSlots == null) return 0;

		for (int i = 0; i < _playerSkillController.SkillSlots.Count; i++)
		{
			PlayerSkillStateBase skill = _playerSkillController.SkillSlots[i];
			if (skill != null && skill.SkillTreeInstance != null)
				return i;
		}

		return 0;
	}

	#endregion

	#region UI_CONSTRUCTION

	/// <summary>
	/// Loads the skill tree for the requested loadout slot, spawns all node buttons,
	/// draws prerequisite lines, and refreshes header/rank displays.
	/// </summary>
	private void LoadAndBuildSkillTree(int slotIndex)
	{
		ClearAllUI();

		// 1. Validate controller and slot bounds
		if (_playerSkillController?.SkillSlots == null || slotIndex < 0 || slotIndex >= _playerSkillController.SkillSlots.Count)
			return;

		PlayerSkillStateBase activeSkillState = _playerSkillController.SkillSlots[slotIndex];

		// 2. Display placeholder header if the slot is empty or lacks a SkillTree
		if (activeSkillState == null || activeSkillState.SkillTreeInstance == null)
		{
			DisplayEmptySlotHeader(activeSkillState);
			return;
		}

		// 3. Cache active tree and player ledger, then update header UI
		_currentSkillTree = activeSkillState.SkillTreeInstance;
		_skillTreeLedger = SkillTreeCompiler.GetOrCreateSkillTreeLedger(_currentSkillTree);
		UpdateActiveSkillHeader();

		// 4. Spawn node buttons, draw prerequisite connections, and refresh states
		SpawnSkillNodes();
		DrawPrerequisiteConnections();
		RefreshAllNodesUI();

		// 5. Stagger only node RectTransforms so prerequisite connection lines are not animated
		if (_uiFeedbackSpawnStaggered != null)
		{
			_staggerTargetsBuffer.Clear();
			for (int i = 0; i < _skillNodesUIList.Count; i++)
			{
				if (_skillNodesUIList[i] != null && _skillNodesUIList[i].transform is RectTransform nodeRect)
					_staggerTargetsBuffer.Add(nodeRect);
			}

			_uiFeedbackSpawnStaggered.PlayEntrance(_staggerTargetsBuffer);
		}
	}

	private void DisplayEmptySlotHeader(PlayerSkillStateBase activeSkillState)
	{
		_currentSkillTree = null;
		_skillTreeLedger = null;

		if (_skillNameText != null)
		{
			_skillNameText.text = activeSkillState == null
				? "Empty Slot"
				: $"{activeSkillState.SkillDataInstance?.Name ?? "Unknown"} (No Tree)";
		}

		if (_skillIcon != null)
		{
			_skillIcon.sprite = null;
			_skillIcon.enabled = false;
		}

		if (_totalSkillPointsText != null)
			_totalSkillPointsText.text = string.Empty;
	}

	private void UpdateActiveSkillHeader()
	{
		if (_skillNameText != null)
			_skillNameText.text = _currentSkillTree.SkillData != null ? _currentSkillTree.SkillData.Name : _currentSkillTree.name;

		if (_skillIcon != null)
		{
			_skillIcon.sprite = _currentSkillTree.SkillData != null ? _currentSkillTree.SkillData.Icon : null;
			_skillIcon.enabled = _skillIcon.sprite != null;
		}
	}

	private void SpawnSkillNodes()
	{
		if (_skillNodeUIPrefab == null || _skillNodeContainer == null) return;

		foreach (SkillNode node in _currentSkillTree.SkillNodes)
		{
			if (node == null) continue;

			GameObject nodeObject = Instantiate(_skillNodeUIPrefab, _skillNodeContainer);
			Vector2 nodePosition = node.UIPosition * _positionScale;

			if (nodeObject.TryGetComponent(out RectTransform nodeRectTransform))
				nodeRectTransform.anchoredPosition = nodePosition;

			if (!string.IsNullOrWhiteSpace(node.ID))
				_nodePositions[node.ID] = nodePosition;

			if (nodeObject.TryGetComponent(out SkillNodeUI nodeUI))
			{
				nodeUI.Setup(node, _currentSkillTree, _skillTreeLedger, RefreshAllNodesUI, GetSkillPointBudget);
				_skillNodesUIList.Add(nodeUI);
			} else
			{
				Debug.LogError($"[SkillTreeUI] Prefab '{_skillNodeUIPrefab.name}' does not have a SkillNodeUI component.");
				Destroy(nodeObject);
			}
		}
	}

	private void DrawPrerequisiteConnections()
	{
		if (_connectionLinePrefab == null || _skillNodeContainer == null || _currentSkillTree == null)
			return;

		foreach (SkillNode node in _currentSkillTree.SkillNodes)
		{
			if (node?.Prerequisites == null || string.IsNullOrWhiteSpace(node.ID)) continue;

			foreach (SkillNodePrerequisite prerequisite in node.Prerequisites)
			{
				if (prerequisite == null || string.IsNullOrWhiteSpace(prerequisite.RequiredSkillNodeID))
					continue;

				if (!_nodePositions.TryGetValue(node.ID, out Vector2 toPosition) ||
					!_nodePositions.TryGetValue(prerequisite.RequiredSkillNodeID, out Vector2 fromPosition))
					continue;

				RectTransform line = Instantiate(_connectionLinePrefab, _skillNodeContainer);
				line.SetAsFirstSibling(); // Render behind node buttons

				Vector2 delta = toPosition - fromPosition;
				line.sizeDelta = new Vector2(delta.magnitude, line.sizeDelta.y);
				line.anchoredPosition = fromPosition;
				line.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg);

				_connectionLinesList.Add(line);
			}
		}
	}

	/// <summary>
	/// Refreshes every spawned SkillNodeUI button and updates the total points spent label.
	/// </summary>
	private void RefreshAllNodesUI()
	{
		foreach (SkillNodeUI nodeUI in _skillNodesUIList)
		{
			if (nodeUI != null)
				nodeUI.RefreshUI();
		}

		if (_totalSkillPointsText != null && _skillTreeLedger != null)
		{
			int budget = GetSkillPointBudget();
			int spent = _skillTreeLedger.GetTotalAllocatedSkillPoints();
			int remaining = Mathf.Max(0, budget - spent);
			_totalSkillPointsText.text = $"Skill Points: {remaining} / {budget}";
		}
	}

	private void ClearAllUI()
	{
		foreach (SkillNodeUI nodeUI in _skillNodesUIList)
		{
			if (nodeUI != null)
			{
				nodeUI.gameObject.SetActive(false);
				Destroy(nodeUI.gameObject);
			}
		}

		foreach (RectTransform line in _connectionLinesList)
		{
			if (line != null)
			{
				line.gameObject.SetActive(false);
				Destroy(line.gameObject);
			}
		}

		_skillNodesUIList.Clear();
		_connectionLinesList.Clear();
		_nodePositions.Clear();
	}

	#endregion
}
