using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
/// <summary>
/// View and input controller for a single SkillNode button inside SkillTreeUI.
/// Displays node rank/state visuals and routes allocation/refund actions to the SkillTree.
/// </summary>
public class SkillNodeUI : MonoBehaviour, ITooltipTarget
{
	/// <summary>
	/// Visual unlock and allocation state of a SkillNodeUI button.
	/// </summary>
	public enum NodeState
	{
		Locked,
		Available,
		Allocated,
		Maxed
	}

	[Header("References")]
	[SerializeField] private Button _button;
	[SerializeField] private Image _icon;
	[SerializeField] private Image _background;
	[SerializeField] private TextMeshProUGUI _rankText;
	[SerializeField] private TextMeshProUGUI _nameText;
	[SerializeField] private UIFeedbackButton _uiFeedbackButton;

	[Header("State Colors")]
	[SerializeField] private Color _colorLocked = new Color(0.45f, 0.45f, 0.45f, 0.4f);
	[SerializeField] private Color _colorAvailable = new Color(0.85f, 0.8f, 0.4f, 0.6f);
	[SerializeField] private Color _colorAllocated = new Color(0.45f, 0.75f, 0.5f, 0.75f);
	[SerializeField] private Color _colorMaxed = new Color(0.45f, 0.65f, 0.85f, 0.85f);

	private Func<int> _getSkillPointBudget;
	private Action _onSkillNodeChanged;
	private SkillNode _skillNode;
	private SkillTree _skillTree;
	private SkillTreeLedger _skillTreeLedger;

	public bool HasTooltipData => _skillNode != null;
	public string TooltipTitle => _skillNode != null ? _skillNode.DisplayName : "Unknown SkillNode";

	public string TooltipDescription
	{
		get
		{
			if (_skillNode == null) return string.Empty;

			int allocatedPoints = _skillTreeLedger != null ? _skillTreeLedger.GetAllocatedSkillPoints(_skillNode.ID) : 0;
			string tooltip = $"{_skillNode.Description}\n\n<color=#a0a0a0>Rank: {allocatedPoints} / {_skillNode.SkillPointsMax}</color>";

			// Show a clear notice when prerequisites are met but 0 skill points remain
			if (_skillTreeLedger != null
				&& allocatedPoints < _skillNode.SkillPointsMax
				&& _skillNode.CheckPrerequisitesMet(_skillTreeLedger)
				&& _skillTreeLedger.GetTotalAllocatedSkillPoints() >= GetCurrentBudget())
			{
				tooltip += "\n<color=#e06c75>No Skill Points available (Level up to earn more)</color>";
			}

			return tooltip;
		}
	}

	#region LIFECYCLE

	private void Awake()
	{
		if (_uiFeedbackButton == null)
			_uiFeedbackButton = _button != null ? _button.GetComponent<UIFeedbackButton>() : GetComponent<UIFeedbackButton>();
	}

	private void OnDestroy()
	{
		if (_button != null)
			_button.onClick.RemoveListener(HandleAllocateRequested);
	}

	#endregion

	#region PUBLIC_API

	/// <summary>
	/// Binds this UI element to a SkillNode, SkillTree, player ledger, and optional point-budget callback, then refreshes visuals.
	/// </summary>
	public void Setup(
		SkillNode skillNode,
		SkillTree skillTree,
		SkillTreeLedger skillTreeLedger,
		Action onSkillNodeChanged,
		Func<int> getSkillPointBudget = null
	)
	{
		// 1. Cache model references and bind button click listener
		_skillNode = skillNode;
		_skillTree = skillTree;
		_skillTreeLedger = skillTreeLedger;
		_onSkillNodeChanged = onSkillNodeChanged;
		_getSkillPointBudget = getSkillPointBudget;

		if (_button != null)
		{
			_button.onClick.RemoveAllListeners();
			_button.onClick.AddListener(HandleAllocateRequested);
		}

		// 2. Apply static node icon and hierarchy name
		if (_icon != null && _skillNode != null)
		{
			_icon.sprite = _skillNode.Icon;
			_icon.enabled = _skillNode.Icon != null;
		}

		if (_skillNode != null)
			name = $"skillNodeUI_{_skillNode.ID}";

		// 3. Populate dynamic state colors and labels
		RefreshUI();
	}

	/// <summary>
	/// Updates node state colors, rank indicator, and title label from the current ledger state.
	/// </summary>
	public void RefreshUI()
	{
		if (_skillNode == null || _skillTreeLedger == null) return;

		// 1. Update background and icon colors for the current state
		NodeState nodeState = GetCurrentState();
		ApplyStateVisuals(nodeState);

		// 2. Update rank and name labels
		int allocated = _skillTreeLedger.GetAllocatedSkillPoints(_skillNode.ID);
		if (_rankText != null)
		{
			_rankText.text = _skillNode.SkillPointsMax > 1
				? $"{allocated}/{_skillNode.SkillPointsMax}"
				: (allocated > 0 ? "✓" : string.Empty);
		}

		if (_nameText != null)
			_nameText.text = _skillNode.DisplayName;
	}

	/// <summary>
	/// Attempts to refund one point from this node (typically triggered by right-click UI handler).
	/// </summary>
	public void OnRefundRequested()
	{
		// 1. Validate required skill tree references
		if (_skillNode == null || _skillTree == null || _skillTreeLedger == null)
		{
			_uiFeedbackButton?.PlayErrorShake(emitParticles: true);
			return;
		}

		// 2. Attempt refund and play matching tactile + particle feedback
		if (_skillTree.TryRefundSkillPoint(_skillNode.ID, _skillTreeLedger))
		{
			_uiFeedbackButton?.PlaySuccessPunch(emitParticles: true);
			_onSkillNodeChanged?.Invoke();
		} else
		{
			_uiFeedbackButton?.PlayErrorShake(emitParticles: true);
		}
	}

	#endregion

	#region EVENT_HANDLERS_AND_HELPERS

	private void HandleAllocateRequested()
	{
		// 1. Validate required skill tree references
		if (_skillNode == null || _skillTree == null || _skillTreeLedger == null)
		{
			_uiFeedbackButton?.PlayErrorShake(emitParticles: true);
			return;
		}

		// 2. Attempt allocation within current point budget and play matching tactile + particle feedback
		if (_skillTree.TryAllocateSkillPoint(_skillNode.ID, _skillTreeLedger, GetCurrentBudget()))
		{
			_uiFeedbackButton?.PlaySuccessPunch(emitParticles: true);
			_onSkillNodeChanged?.Invoke();
		} else
		{
			_uiFeedbackButton?.PlayErrorShake(emitParticles: true);
		}
	}

	private NodeState GetCurrentState()
	{
		int allocated = _skillTreeLedger.GetAllocatedSkillPoints(_skillNode.ID);

		if (allocated >= _skillNode.SkillPointsMax)
			return NodeState.Maxed;

		if (allocated > 0)
			return NodeState.Allocated;

		if (_skillTree != null && _skillTree.CanAllocateSkillPoint(_skillNode.ID, _skillTreeLedger, GetCurrentBudget()))
			return NodeState.Available;

		return NodeState.Locked;
	}

	private int GetCurrentBudget() => _getSkillPointBudget != null ? _getSkillPointBudget() : int.MaxValue;

	private void ApplyStateVisuals(NodeState nodeState)
	{
		Color backgroundColor = _colorLocked;
		Color iconColor = Color.white;

		switch (nodeState)
		{
		case NodeState.Maxed:
			backgroundColor = _colorMaxed;
			break;
		case NodeState.Allocated:
			backgroundColor = _colorAllocated;
			break;
		case NodeState.Available:
			backgroundColor = _colorAvailable;
			break;
		case NodeState.Locked:
			backgroundColor = _colorLocked;
			iconColor = new Color(1f, 1f, 1f, 0.4f);
			break;
		}

		if (_background != null) _background.color = backgroundColor;
		if (_icon != null) _icon.color = iconColor;
	}

	#endregion
}
