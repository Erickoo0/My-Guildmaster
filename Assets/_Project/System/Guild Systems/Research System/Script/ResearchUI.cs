using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
/// <summary>
/// Manages the Research System UI.
/// Spawns ResearchNodes, draws prerequisite connection lines, displays node details, and routes input to ResearchManager.
/// </summary>
public class ResearchUI : MonoBehaviour
{
	[Header("References")]
	[SerializeField] private GameObject _researchMenu;
	[SerializeField] private GameObject _researchNodePrefab;
	[SerializeField] private RectTransform _researchNodeContainer;

	[Header("Node Details")]
	[SerializeField] private Image _researchNodeIcon;
	[SerializeField] private TextMeshProUGUI _researchNodeName;
	[SerializeField] private TextMeshProUGUI _researchNodeDescription;
	[SerializeField] private Button _researchNodeButton;
	[SerializeField] private TextMeshProUGUI _researchNodeButtonText;
	[SerializeField] private Image _progressBarFill;

	[Header("Connection Lines")]
	[SerializeField] private RectTransform _connectionLinePrefab;

	private readonly List<RectTransform> _connectionLinesList = new List<RectTransform>();
	private readonly Dictionary<string, Vector2> _researchNodePositionsList = new Dictionary<string, Vector2>();
	private readonly List<ResearchNodeUI> _researchNodeUIList = new List<ResearchNodeUI>();
	private readonly List<RectTransform> _staggerTargetsBuffer = new List<RectTransform>();
	private bool _isTreeBuilt;
	private UISelectionGroup _nodeSelectionGroup;
	private UIFeedbackButton _researchButtonFeedback;

	private ResearchNode _selectedResearchNode;
	private UIFeedbackSpawnStaggered _uiFeedbackSpawnStaggered;

	#region LIFECYCLE

	private void Awake()
	{
		if (_researchNodeButton != null)
			_researchButtonFeedback = _researchNodeButton.GetComponent<UIFeedbackButton>();

		if (_researchNodeContainer != null)
			_nodeSelectionGroup = _researchNodeContainer.GetComponent<UISelectionGroup>();

		_uiFeedbackSpawnStaggered = GetComponent<UIFeedbackSpawnStaggered>();
	}

	private void OnEnable()
	{
		EventBus.OnResearchChanged += HandleResearchChanged;
		EventBus.OnMenuToggleRequested += HandleMenuToggleRequested;

		if (_researchNodeButton != null)
			_researchNodeButton.onClick.AddListener(HandleResearchButtonClicked);
	}

	private void Start()
	{
		BuildResearchTree();
	}

	private void Update()
	{
		// Only update progress fill while unpaused and the research menu is open
		if (PauseManager.IsGamePaused || _researchMenu == null || !_researchMenu.activeSelf)
			return;

		RefreshResearchProgress();
	}

	private void OnDisable()
	{
		EventBus.OnResearchChanged -= HandleResearchChanged;
		EventBus.OnMenuToggleRequested -= HandleMenuToggleRequested;

		if (_researchNodeButton != null)
			_researchNodeButton.onClick.RemoveListener(HandleResearchButtonClicked);
	}

	private void OnDestroy()
	{
		ClearUI();
	}

	#endregion

	#region EVENT_HANDLERS

	private void HandleResearchChanged() => RefreshUI();

	private void HandleMenuToggleRequested(MenuType menuType)
	{
		if (menuType != MenuType.Research || _researchMenu == null)
			return;

		if (!_researchMenu.activeSelf)
			OpenMenu();
		else
			CloseMenu();
	}

	private void HandleResearchNodeSelected(ResearchNode researchNode)
	{
		_selectedResearchNode = researchNode;
		RefreshUI();
	}

	private void HandleResearchButtonClicked()
	{
		// 1. Reject clicks when no node is selected or ResearchManager is missing
		if (_selectedResearchNode == null || ResearchManager.Instance == null)
		{
			_researchButtonFeedback?.PlayErrorShake(emitParticles: true);
			return;
		}

		// 2. Attempt to start research and play matching tactile + particle feedback
		// TryStartResearch notifies EventBus.OnResearchChanged on success, which triggers RefreshUI
		bool started = ResearchManager.Instance.TryStartResearch(_selectedResearchNode.ID);
		if (started)
			_researchButtonFeedback?.PlaySuccessPunch(emitParticles: true);
		else
			_researchButtonFeedback?.PlayErrorShake(emitParticles: true);
	}

	#endregion

	#region MENU

	private void OpenMenu()
	{
		// 1. Ensure the tree is constructed before displaying the menu
		if (!_isTreeBuilt)
			BuildResearchTree();

		// 2. Open menu and synchronize current research visuals
		EventBus.RequestOpenMenu(_researchMenu);
		RefreshUI();

		// 3. Stagger only node RectTransforms so prerequisite connection lines are not animated
		if (_uiFeedbackSpawnStaggered != null)
		{
			_staggerTargetsBuffer.Clear();
			for (int i = 0; i < _researchNodeUIList.Count; i++)
			{
				if (_researchNodeUIList[i] != null && _researchNodeUIList[i].transform is RectTransform nodeRect)
					_staggerTargetsBuffer.Add(nodeRect);
			}

			_uiFeedbackSpawnStaggered.PlayEntrance(_staggerTargetsBuffer);
		}
	}

	private void CloseMenu() => EventBus.RequestCloseMenu(_researchMenu);

	#endregion

	#region UI_CONSTRUCTION

	private void BuildResearchTree()
	{
		ClearUI();

		// 1. Validate required references
		if (ResearchManager.Instance == null || ResearchManager.Instance.ResearchTree == null)
			return;

		if (_researchNodePrefab == null || _researchNodeContainer == null)
		{
			Debug.LogWarning("ResearchUI: Missing node prefab or container reference.");
			return;
		}

		ResearchTree researchTree = ResearchManager.Instance.ResearchTree;
		if (researchTree.ResearchNodesList == null)
			return;

		// 2. Instantiate and Position each ResearchNode in the tree
		foreach (ResearchNode researchNode in researchTree.ResearchNodesList)
		{
			if (researchNode == null)
				continue;

			// 3. Instantiate prefab and record anchored Position
			GameObject researchNodeObj = Instantiate(_researchNodePrefab, _researchNodeContainer);
			RectTransform rectTransform = researchNodeObj.GetComponent<RectTransform>();
			if (rectTransform != null)
			{
				rectTransform.anchoredPosition = researchNode.Position;
				if (!string.IsNullOrWhiteSpace(researchNode.ID))
					_researchNodePositionsList[researchNode.ID] = rectTransform.anchoredPosition;
			}

			// 4. Initialize node UI and track it
			ResearchNodeUI researchNodeUI = researchNodeObj.GetComponent<ResearchNodeUI>();
			if (researchNodeUI != null)
			{
				researchNodeUI.Setup(researchNode, ResearchManager.Instance, HandleResearchNodeSelected);
				_researchNodeUIList.Add(researchNodeUI);
			}
		}

		// 5. Draw prerequisite lines and refresh visual state
		DrawPrerequisiteLines();
		_isTreeBuilt = true;
		RefreshUI();
	}

	private void DrawPrerequisiteLines()
	{
		if (_connectionLinePrefab == null || _researchNodeContainer == null)
			return;

		if (ResearchManager.Instance == null || ResearchManager.Instance.ResearchTree == null)
			return;

		foreach (ResearchNode researchNode in ResearchManager.Instance.ResearchTree.ResearchNodesList)
		{
			if (researchNode?.PrerequisitesList == null || string.IsNullOrWhiteSpace(researchNode.ID))
				continue;

			// 1. Loop through all prerequisites of the current node
			foreach (ResearchNodePrerequisite prerequisite in researchNode.PrerequisitesList)
			{
				// 2. Verify that both current node and prerequisite have positioned UI elements
				if (prerequisite == null
					|| string.IsNullOrWhiteSpace(prerequisite.RequiredResearchNodeID)
					|| !_researchNodePositionsList.TryGetValue(researchNode.ID, out Vector2 toPosition)
					|| !_researchNodePositionsList.TryGetValue(prerequisite.RequiredResearchNodeID, out Vector2 fromPosition))
					continue;

				// 3. Spawn and orient the connection line behind the nodes
				RectTransform connectionLine = Instantiate(_connectionLinePrefab, _researchNodeContainer);
				connectionLine.SetAsFirstSibling();
				Vector2 delta = toPosition - fromPosition;
				connectionLine.sizeDelta = new Vector2(delta.magnitude, connectionLine.sizeDelta.y);
				connectionLine.anchoredPosition = fromPosition;
				connectionLine.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(delta.y, delta.x)*Mathf.Rad2Deg);

				_connectionLinesList.Add(connectionLine);
			}
		}
	}

	private void RefreshUI()
	{
		// 1. Refresh all instantiated ResearchNodeUI elements
		foreach (ResearchNodeUI researchNodeUI in _researchNodeUIList)
		{
			if (researchNodeUI != null)
				researchNodeUI.RefreshUI();
		}

		// 2. Reset detail panel if no node is currently selected
		if (_selectedResearchNode == null)
		{
			if (_researchNodeIcon != null)
			{
				_researchNodeIcon.sprite = null;
				_researchNodeIcon.enabled = false;
			}

			if (_researchNodeName != null)
				_researchNodeName.text = "Select Research";

			if (_researchNodeDescription != null)
				_researchNodeDescription.text = "";

			if (_researchNodeButton != null)
				_researchNodeButton.interactable = false;

			if (_researchNodeButtonText != null)
				_researchNodeButtonText.text = "Research";

			RefreshResearchProgress();
			return;
		}

		// 3. Populate selected research node details
		if (_researchNodeIcon != null)
		{
			_researchNodeIcon.sprite = _selectedResearchNode.Icon;
			_researchNodeIcon.enabled = _selectedResearchNode.Icon != null;
		}

		if (_researchNodeName != null)
			_researchNodeName.text = _selectedResearchNode.DisplayName;

		if (_researchNodeDescription != null)
			_researchNodeDescription.text = _selectedResearchNode.Description;

		// 4. Update action button state based on live unlock and active research status
		ResearchLedger ledger = ResearchManager.Instance != null ? ResearchManager.Instance.ResearchLedger : null;
		if (ledger != null && ledger.CheckResearchNodeUnlocked(_selectedResearchNode.ID))
		{
			if (_researchNodeButtonText != null)
				_researchNodeButtonText.text = "Unlocked";

			if (_researchNodeButton != null)
				_researchNodeButton.interactable = false;
		} else if (ledger != null && ledger.IsResearching && ledger.ActiveResearchNodeID == _selectedResearchNode.ID)
		{
			if (_researchNodeButtonText != null)
				_researchNodeButtonText.text = "Researching";

			if (_researchNodeButton != null)
				_researchNodeButton.interactable = false;
		} else
		{
			if (_researchNodeButtonText != null)
				_researchNodeButtonText.text = "Research";

			bool canUnlock = ResearchManager.Instance != null && ResearchManager.Instance.CanUnlockResearchNode(_selectedResearchNode.ID);
			bool isBusy = ledger != null && ledger.IsResearching;

			if (_researchNodeButton != null)
				_researchNodeButton.interactable = canUnlock && !isBusy;
		}

		RefreshResearchProgress();
	}

	private void RefreshResearchProgress()
	{
		if (_progressBarFill == null)
			return;

		// 1. Reset progress bar when nothing is actively being researched
		ResearchLedger ledger = ResearchManager.Instance != null ? ResearchManager.Instance.ResearchLedger : null;
		ResearchNode activeResearchNode = ResearchManager.Instance != null ? ResearchManager.Instance.ActiveResearchNode : null;
		if (ledger == null || !ledger.IsResearching || activeResearchNode == null)
		{
			_progressBarFill.fillAmount = 0f;
			return;
		}

		// 2. Update progress fill ratio
		float totalTime = activeResearchNode.ResearchTime;
		_progressBarFill.fillAmount = totalTime > 0f
			? Mathf.Clamp01(ledger.CurrentResearchProgress/totalTime)
			: 1f;
	}

	private void ClearUI()
	{
		// 1. Clear active selection highlight before destroying nodes
		_nodeSelectionGroup?.ClearSelection(instant: true);

		// 2. Deactivate and destroy all instantiated node UIs
		foreach (ResearchNodeUI researchNodeUI in _researchNodeUIList)
		{
			if (researchNodeUI != null)
			{
				researchNodeUI.gameObject.SetActive(false);
				Destroy(researchNodeUI.gameObject);
			}
		}

		// 3. Deactivate and destroy all instantiated prerequisite connection lines
		foreach (RectTransform connectionLine in _connectionLinesList)
		{
			if (connectionLine != null)
			{
				connectionLine.gameObject.SetActive(false);
				Destroy(connectionLine.gameObject);
			}
		}

		// 4. Clear cached collections and reset selection
		_researchNodeUIList.Clear();
		_researchNodePositionsList.Clear();
		_connectionLinesList.Clear();
		_selectedResearchNode = null;
		_isTreeBuilt = false;
	}

	#endregion
}
