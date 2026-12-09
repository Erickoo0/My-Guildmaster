using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
/// <summary>
/// Manages the UI for a single ResearchNode in the ResearchTree.
/// </summary>
public class ResearchNodeUI : MonoBehaviour
{
	/// <summary>
	/// Visual unlock progression state of a research node.
	/// </summary>
	public enum NodeState
	{
		Locked,
		Available,
		Researching,
		Unlocked
	}

	[Header("References")]
	[SerializeField] private Button _button;
	[SerializeField] private Image _icon;
	[SerializeField] private TextMeshProUGUI _displayName;
	[SerializeField] private Image _tint;
	[SerializeField] private UIFeedbackButton _uiFeedbackButton;

	[Header("State Colors")]
	[SerializeField] private Color _colorLocked = new Color(0.45f, 0.45f, 0.45f, 0.2f);
	[SerializeField] private Color _colorAvailable = new Color(0.85f, 0.8f, 0.4f, 0.2f);
	[SerializeField] private Color _colorResearching = new Color(0.25f, 0.65f, 0.95f, 0.2f);
	[SerializeField] private Color _colorUnlocked = new Color(0.45f, 0.75f, 0.5f, 0.2f);

	private Action<ResearchNode> _onResearchNodeSelected;
	private ResearchManager _researchManager;
	private ResearchNode _researchNode;

	#region LIFECYCLE

	private void Awake()
	{
		if (_uiFeedbackButton == null)
			_uiFeedbackButton = _button != null ? _button.GetComponent<UIFeedbackButton>() : GetComponent<UIFeedbackButton>();
	}

	private void OnDestroy()
	{
		if (_button != null)
			_button.onClick.RemoveListener(HandleResearchNodeSelected);
	}

	#endregion

	#region PUBLIC_API

	/// <summary>
	/// Initializes the node UI with its data, manager reference, and selection callback.
	/// </summary>
	public void Setup(ResearchNode researchNode, ResearchManager researchManager, Action<ResearchNode> onResearchNodeSelected)
	{
		_researchNode = researchNode;
		_researchManager = researchManager;
		_onResearchNodeSelected = onResearchNodeSelected;

		if (_researchNode == null)
			return;

		// 1. Wire up button click listener without clearing unrelated inspector listeners
		if (_button != null)
		{
			_button.onClick.RemoveListener(HandleResearchNodeSelected);
			_button.onClick.AddListener(HandleResearchNodeSelected);
		}

		// 2. Populate initial node visuals
		if (_icon != null)
		{
			_icon.sprite = _researchNode.Icon;
			_icon.enabled = _researchNode.Icon != null;
		}

		if (_displayName != null)
			_displayName.text = _researchNode.DisplayName;

		RefreshUI();
	}

	/// <summary>
	/// Updates node colors and label to reflect current unlock/research state.
	/// </summary>
	public void RefreshUI()
	{
		if (_researchNode == null || _researchManager == null)
			return;

		NodeState nodeState = GetCurrentState();
		ApplyStateVisuals(nodeState);

		if (_displayName != null)
			_displayName.text = _researchNode.DisplayName;
	}

	#endregion

	#region HELPERS

	private NodeState GetCurrentState()
	{
		ResearchLedger ledger = _researchManager.ResearchLedger;

		if (ledger != null)
		{
			if (ledger.CheckResearchNodeUnlocked(_researchNode.ID))
				return NodeState.Unlocked;

			if (ledger.IsResearching && ledger.ActiveResearchNodeID == _researchNode.ID)
				return NodeState.Researching;
		}

		if (_researchManager.CanUnlockResearchNode(_researchNode.ID))
			return NodeState.Available;

		return NodeState.Locked;
	}

	private void ApplyStateVisuals(NodeState nodeState)
	{
		Color tintColor = _colorLocked;
		Color iconColor = Color.white;

		switch (nodeState)
		{
		case NodeState.Unlocked:
			tintColor = _colorUnlocked;
			break;
		case NodeState.Researching:
			tintColor = _colorResearching;
			break;
		case NodeState.Available:
			tintColor = _colorAvailable;
			break;
		case NodeState.Locked:
			tintColor = _colorLocked;
			iconColor = new Color(1f, 1f, 1f, 0.4f);
			break;
		}

		if (_tint != null)
			_tint.color = tintColor;

		if (_icon != null)
			_icon.color = iconColor;
	}

	private void HandleResearchNodeSelected()
	{
		if (_researchNode == null)
			return;

		_uiFeedbackButton?.PlaySuccessPunch(emitParticles: false);
		_onResearchNodeSelected?.Invoke(_researchNode);
	}

	#endregion
}
