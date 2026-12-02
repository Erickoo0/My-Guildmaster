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

	private ResearchLedger _researchLedger;
	private ResearchNode _selectedResearchNode;

	private void Start()
	{
		if (ResearchManager.Instance == null)
			return;

		_researchLedger = ResearchManager.Instance.ResearchLedger;
		BuildResearchTree();
	}

	private void Update()
	{
		// Only update progress fill while the research menu is open
		if (_researchMenu == null || !_researchMenu.activeSelf)
			return;

		RefreshResearchProgress();
	}

	private void OnEnable()
	{
		EventBus.OnResearchChanged += RefreshUI;
		EventBus.OnMenuToggleRequested += OnMenuToggleRequested;

		if (_researchNodeButton != null)
			_researchNodeButton.onClick.AddListener(OnResearchButtonClicked);
	}

	private void OnDisable()
	{
		EventBus.OnResearchChanged -= RefreshUI;
		EventBus.OnMenuToggleRequested -= OnMenuToggleRequested;

		if (_researchNodeButton != null)
			_researchNodeButton.onClick.RemoveListener(OnResearchButtonClicked);

		ClearUI();
	}

	#region MENU

	private void OnMenuToggleRequested(MenuType menuType)
	{
		if (menuType != MenuType.Research || _researchMenu == null)
			return;

		if (!_researchMenu.activeSelf)
			OpenMenu();
		else
			CloseMenu();
	}

	private void OpenMenu()
	{
		EventBus.RequestOpenMenu(_researchMenu);
		RefreshUI();
	}

	private void CloseMenu() => EventBus.RequestCloseMenu(_researchMenu);

	#endregion

	#region UI_CONSTRUCTION

	/// <summary>
	/// Generates visual research nodes, draws prerequisite lines, and refreshes details.
	/// </summary>
	private void BuildResearchTree()
	{
		ClearUI();

		// 1. Validate ResearchTree reference
		if (ResearchManager.Instance == null || ResearchManager.Instance.ResearchTree == null)
			return;

		ResearchTree researchTree = ResearchManager.Instance.ResearchTree;

		// 2. Instantiate and position each ResearchNode in the tree
		foreach (ResearchNode researchNode in researchTree.ResearchNodesList)
		{
			if (researchNode == null)
				continue;

			// 3. Instantiate prefab and record anchored position
			GameObject researchNodePrefab = Instantiate(_researchNodePrefab, _researchNodeContainer);
			RectTransform rectTransform = researchNodePrefab.GetComponent<RectTransform>();
			rectTransform.anchoredPosition = researchNode.Position;
			_researchNodePositionsList[researchNode.ID] = rectTransform.anchoredPosition;

			// 4. Initialize node UI and track it
			ResearchNodeUI researchNodeUI = researchNodePrefab.GetComponent<ResearchNodeUI>();
			if (researchNodeUI != null)
			{
				researchNodeUI.Setup(researchNode, ResearchManager.Instance, OnResearchNodeSelected);
				_researchNodeUIList.Add(researchNodeUI);
			}
		}

		// 5. Draw prerequisite lines and refresh visual state
		DrawPrerequisiteLines();
		RefreshUI();
	}

	private void DrawPrerequisiteLines()
	{
		if (ResearchManager.Instance == null || ResearchManager.Instance.ResearchTree == null)
			return;

		foreach (ResearchNode researchNode in ResearchManager.Instance.ResearchTree.ResearchNodesList)
		{
			if (researchNode?.PrerequisitesList == null)
				continue;

			// 1. Loop through all prerequisites of the current node
			foreach (ResearchNodePrerequisite prerequisite in researchNode.PrerequisitesList)
			{
				// 2. Verify that both current node and prerequisite have positioned UI elements
				if (prerequisite == null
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
			_researchNodeIcon.sprite = null;
			_researchNodeIcon.enabled = false;
			_researchNodeName.text = "Select Research";
			_researchNodeDescription.text = "";
			_researchNodeButton.interactable = false;
			_progressBarFill.fillAmount = 0f;
			_researchNodeButtonText.text = "Research";

			RefreshResearchProgress();
			return;
		}

		// 3. Populate selected research node details
		_researchNodeIcon.sprite = _selectedResearchNode.Icon;
		_researchNodeIcon.enabled = _selectedResearchNode.Icon != null;
		_researchNodeName.text = _selectedResearchNode.DisplayName;
		_researchNodeDescription.text = _selectedResearchNode.Description;

		// 4. Update action button state based on unlock and active research status
		if (_researchLedger != null && _researchLedger.CheckResearchNodeUnlocked(_selectedResearchNode.ID))
		{
			_researchNodeButtonText.text = "Unlocked";
			_researchNodeButton.interactable = false;
		} else if (_researchLedger != null && _researchLedger.ActiveResearchNodeID == _selectedResearchNode.ID)
		{
			_researchNodeButtonText.text = "Researching";
			_researchNodeButton.interactable = false;
		} else
		{
			_researchNodeButtonText.text = "Research";
			bool canUnlock = ResearchManager.Instance != null && ResearchManager.Instance.CanUnlockResearchNode(_selectedResearchNode.ID);
			bool isBusy = _researchLedger != null && _researchLedger.IsResearching;
			_researchNodeButton.interactable = canUnlock && !isBusy;
		}

		RefreshResearchProgress();
	}

	private void RefreshResearchProgress()
	{
		// 1. Reset progress bar when nothing is actively being researched
		if (_researchLedger == null || !_researchLedger.IsResearching || ResearchManager.Instance == null || ResearchManager.Instance.ResearchTree == null)
		{
			_progressBarFill.fillAmount = 0f;
			return;
		}

		// 2. Look up the active research node to get its required duration
		ResearchNode activeResearchNode = ResearchManager.Instance.ResearchTree.GetResearchNodeByID(_researchLedger.ActiveResearchNodeID);
		if (activeResearchNode == null)
		{
			_progressBarFill.fillAmount = 0f;
			return;
		}

		// 3. Update progress fill ratio
		float totalTime = activeResearchNode.ResearchTime;
		_progressBarFill.fillAmount = totalTime > 0f ? (_researchLedger.CurrentResearchProgress/totalTime) : 1f;
	}

	private void ClearUI()
	{
		// 1. Destroy all instantiated node UIs
		foreach (ResearchNodeUI researchNodeUI in _researchNodeUIList)
		{
			if (researchNodeUI != null)
				Destroy(researchNodeUI.gameObject);
		}

		// 2. Destroy all instantiated prerequisite connection lines
		foreach (RectTransform connectionLine in _connectionLinesList)
		{
			if (connectionLine != null)
				Destroy(connectionLine.gameObject);
		}

		// 3. Clear cached collections and reset selection
		_researchNodeUIList.Clear();
		_researchNodePositionsList.Clear();
		_connectionLinesList.Clear();
		_selectedResearchNode = null;
		RefreshUI();
	}

	#endregion

	#region PLAYER_INPUT

	private void OnResearchNodeSelected(ResearchNode researchNode)
	{
		_selectedResearchNode = researchNode;
		RefreshUI();
	}

	private void OnResearchButtonClicked()
	{
		if (_selectedResearchNode == null || ResearchManager.Instance == null)
			return;

		bool started = ResearchManager.Instance.TryStartResearch(_selectedResearchNode.ID);
		if (started)
			RefreshUI();
	}

	#endregion
}
