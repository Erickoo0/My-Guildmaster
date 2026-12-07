using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;
/// <summary>
/// Manages the Worker Menu UI, including recruitment, hired worker roster,
/// detail panels, guild upkeep summaries, and station assignment dropdowns.
/// </summary>
public class WorkerUI : MonoBehaviour
{
	[Header("References")]
	[SerializeField] private GameObject _workerMenuPanel;
	[SerializeField] private TextMeshProUGUI _header;

	[Header("Tabs")]
	[SerializeField] private Button _recruitTabButton;
	[SerializeField] private Button _workerTabButton;
	[SerializeField] private GameObject _recruitPanel;
	[SerializeField] private GameObject _workerPanel;

	[Header("Worker Lists")]
	[SerializeField] private WorkerRecruitSlotUI _recruitSlotPrefab;
	[SerializeField] private Transform _recruitSlotContainer;
	[SerializeField] private WorkerHiredSlotUI _workerSlotPrefab;
	[SerializeField] private Transform _workerSlotContainer;

	[Header("Guild Information")]
	[FormerlySerializedAs("totalSustenanceText")]
	[SerializeField] private TextMeshProUGUI _totalSustenanceText;
	[SerializeField] private TextMeshProUGUI _dailySustenanceText;
	[SerializeField] private TextMeshProUGUI _dailySalaryText;

	[Header("Recruits Panel")]
	[SerializeField] private GameObject _recruitDetailsPanel;
	[SerializeField] private Image _recruitPortrait;
	[SerializeField] private TextMeshProUGUI _recruitName;
	[SerializeField] private TextMeshProUGUI _recruitSkillLevel;
	[SerializeField] private TextMeshProUGUI _recruitMaintenanceLevel;
	[SerializeField] private TextMeshProUGUI _recruitSalary;
	[SerializeField] private TextMeshProUGUI _recruitDescription;
	[SerializeField] private Button _hireButton;

	[Header("Workers Panel")]
	[SerializeField] private GameObject _workerDetailsPanel;
	[SerializeField] private Image _workerPortrait;
	[SerializeField] private TextMeshProUGUI _workerName;
	[SerializeField] private TextMeshProUGUI _workerSkillLevel;
	[SerializeField] private TextMeshProUGUI _workerMaintenanceLevel;
	[SerializeField] private TextMeshProUGUI _workerMorale;
	[SerializeField] private TextMeshProUGUI _workerSalary;
	[SerializeField] private Image _workerSustenanceIcon;
	[SerializeField] private TextMeshProUGUI _workerSustenance;
	[SerializeField] private TextMeshProUGUI _workerDescription;
	[SerializeField] private TextMeshProUGUI _workerAssignment;
	[SerializeField] private Button _unassignButton;
	[SerializeField] private Button _releaseButton;

	[Header("Assignment")]
	[SerializeField] private Button _assignButton;
	[SerializeField] private GameObject _stationDropdownPanel;
	[SerializeField] private Transform _stationOptionsContainer;
	[SerializeField] private WorkerAssignStationUI _assignStationPrefab;

	private readonly MenuType _menuType = MenuType.Worker;
	private UIFeedbackButton _assignButtonFeedback;
	private WorkerUITab _currentTab = WorkerUITab.Recruits;

	private UIFeedbackButton _hireButtonFeedback;
	private UISelectionGroup _recruitsContainerSelectionGroup;
	private UIFeedbackButton _releaseButtonFeedback;
	private WorkerHired _selectedWorker;
	private UIFeedbackSpawnStaggered _uiFeedbackSpawnStaggered;
	private UIFeedbackButton _unassignButtonFeedback;
	private UISelectionGroup _workerContainerSelectionGroup;

	/// <summary>
	/// Tabs available inside the Worker Menu UI.
	/// </summary>
	private enum WorkerUITab { Recruits, Workers }

	#region LIFECYCLE

	private void Start()
	{
		// 1. Resolve optional UI juice components on containers and action buttons
		if (_recruitsContainerSelectionGroup == null && _recruitSlotContainer != null)
			_recruitsContainerSelectionGroup = _recruitSlotContainer.GetComponent<UISelectionGroup>();

		if (_workerContainerSelectionGroup == null && _workerSlotContainer != null)
			_workerContainerSelectionGroup = _workerSlotContainer.GetComponent<UISelectionGroup>();

		if (_uiFeedbackSpawnStaggered == null)
			_uiFeedbackSpawnStaggered = GetComponent<UIFeedbackSpawnStaggered>();

		if (_hireButton != null)
			_hireButtonFeedback = _hireButton.GetComponent<UIFeedbackButton>();

		if (_unassignButton != null)
			_unassignButtonFeedback = _unassignButton.GetComponent<UIFeedbackButton>();

		if (_releaseButton != null)
			_releaseButtonFeedback = _releaseButton.GetComponent<UIFeedbackButton>();

		if (_assignButton != null)
			_assignButtonFeedback = _assignButton.GetComponent<UIFeedbackButton>();

		// 2. Subscribe to EventBus notifications
		EventBus.OnMenuToggleRequested += HandleMenuToggle;
		EventBus.OnTotalSustenanceChanged += HandleTotalSustenanceChanged;
		EventBus.OnWorkerDataChanged += HandleWorkerDataChanged;
		EventBus.OnWorkerStationRegistryChanged += HandleStationRegistryChanged;
		EventBus.OnGoldChanged += HandleGoldChanged;

		// 3. Wire up menu buttons
		_hireButton.onClick.AddListener(HireWorker);
		_unassignButton.onClick.AddListener(UnassignWorker);
		_assignButton.onClick.AddListener(ToggleStationDropdown);
		_releaseButton.onClick.AddListener(ReleaseWorker);
		_recruitTabButton.onClick.AddListener(() => SwitchTab(WorkerUITab.Recruits));
		_workerTabButton.onClick.AddListener(() => SwitchTab(WorkerUITab.Workers));

		// 4. Initialize displayed guild info and default tab
		if (WorkerManager.Instance != null)
			UpdateSustenanceDisplay(WorkerManager.Instance.CurrentSustenance);

		RefreshUI();
		SwitchTab(WorkerUITab.Recruits);
	}

	private void OnDestroy()
	{
		// 1. Unsubscribe from EventBus notifications
		EventBus.OnMenuToggleRequested -= HandleMenuToggle;
		EventBus.OnTotalSustenanceChanged -= HandleTotalSustenanceChanged;
		EventBus.OnWorkerDataChanged -= HandleWorkerDataChanged;
		EventBus.OnWorkerStationRegistryChanged -= HandleStationRegistryChanged;
		EventBus.OnGoldChanged -= HandleGoldChanged;

		// 2. Remove UI button listeners safely
		if (_hireButton != null) _hireButton.onClick.RemoveListener(HireWorker);
		if (_unassignButton != null) _unassignButton.onClick.RemoveListener(UnassignWorker);
		if (_assignButton != null) _assignButton.onClick.RemoveListener(ToggleStationDropdown);
		if (_releaseButton != null) _releaseButton.onClick.RemoveListener(ReleaseWorker);
		if (_recruitTabButton != null) _recruitTabButton.onClick.RemoveAllListeners();
		if (_workerTabButton != null) _workerTabButton.onClick.RemoveAllListeners();
	}

	#endregion

	#region EVENT_HANDLERS

	private void HandleMenuToggle(MenuType requestedMenu)
	{
		if (requestedMenu != _menuType || _workerMenuPanel == null)
			return;

		if (!_workerMenuPanel.activeSelf)
		{
			EventBus.RequestOpenMenu(_workerMenuPanel);

			if (WorkerManager.Instance != null)
				UpdateSustenanceDisplay(WorkerManager.Instance.CurrentSustenance);

			RefreshUI();
			SwitchTab(_currentTab);
		} else
		{
			EventBus.RequestCloseMenu(_workerMenuPanel);
			CloseStationDropdown();
		}
	}

	private void HandleTotalSustenanceChanged(int totalSustenance) => UpdateSustenanceDisplay(totalSustenance);

	private void HandleWorkerDataChanged() => RefreshUI();

	private void HandleStationRegistryChanged()
	{
		if (_stationDropdownPanel != null && _stationDropdownPanel.activeSelf)
			PopulateStationDropdown();
	}

	private void HandleGoldChanged(int _) => UpdateHireButtonInteractable();

	private void HandleStationOptionSelected(IWorkerStation station)
	{
		if (_selectedWorker == null || station == null)
			return;

		EventBus.RequestWorkerAssign(_selectedWorker, station);
		CloseStationDropdown();
		_assignButtonFeedback?.PlaySuccessPunch(emitParticles: true);
	}

	#endregion

	#region UI_REFRESH

	private void SwitchTab(WorkerUITab tab)
	{
		// 1. Reset any currently selected worker before changing views
		ClearWorkerDetails();

		// 2. Toggle list panels, detail panels, tab buttons, and header text
		bool isShowingRecruits = tab == WorkerUITab.Recruits;

		_recruitPanel.SetActive(isShowingRecruits);
		_workerPanel.SetActive(!isShowingRecruits);

		_recruitDetailsPanel.SetActive(isShowingRecruits);
		_workerDetailsPanel.SetActive(!isShowingRecruits);

		_recruitTabButton.interactable = !isShowingRecruits;
		_workerTabButton.interactable = isShowingRecruits;
		_header.text = isShowingRecruits ? "Recruits" : "Workers";

		_currentTab = tab;

		// 3. Play spawn animation
		Transform activeContainer = isShowingRecruits ? _recruitSlotContainer : _workerSlotContainer;
		_uiFeedbackSpawnStaggered?.PlayEntranceFromContainer(activeContainer);



	}

	private void UpdateSustenanceDisplay(int totalSustenance)
	{
		if (_totalSustenanceText != null)
			_totalSustenanceText.text = $"{totalSustenance}";
	}

	private void RefreshUI()
	{
		if (WorkerManager.Instance == null)
			return;

		// 1. Rebuild worker list panels
		RefreshRecruitSlots();
		RefreshHiredWorkerSlots();

		// 2. Update daily guild upkeep summaries
		_dailySustenanceText.text = $"Daily Sustenance: {WorkerManager.Instance.GetTotalDailySustenance()}";
		_dailySalaryText.text = $"Daily Salary: {WorkerManager.Instance.GetTotalDailySalary()}";

		// 3. Re-display selected worker if they still exist in the active tab, otherwise clear stale details
		if (_selectedWorker != null)
		{
			if (IsWorkerInActiveTab(_selectedWorker))
				SelectWorker(_selectedWorker);
			else
				ClearWorkerDetails();
		}
	}

	private bool IsWorkerInActiveTab(WorkerHired worker)
	{
		IReadOnlyList<WorkerHired> activeList = _currentTab == WorkerUITab.Recruits
			? WorkerManager.Instance.RecruitPoolList
			: WorkerManager.Instance.HiredWorkersList;

		for (int i = 0; i < activeList.Count; i++)
		{
			if (activeList[i] == worker)
				return true;
		}

		return false;
	}

	private void RefreshRecruitSlots()
	{
		if (_recruitSlotContainer == null || _recruitSlotPrefab == null)
			return;

		_recruitsContainerSelectionGroup?.ClearSelection(instant: true);
		ClearSlots(_recruitSlotContainer);

		foreach (WorkerHired workerData in WorkerManager.Instance.RecruitPoolList)
		{
			WorkerRecruitSlotUI recruitSlotUI = Instantiate(_recruitSlotPrefab, _recruitSlotContainer);
			recruitSlotUI.Setup(workerData, SelectWorker);

			// Restore slot highlight silently if this recruit was selected before refresh
			if (_currentTab == WorkerUITab.Recruits && workerData == _selectedWorker)
				recruitSlotUI.SelectVisual(true);
		}
	}

	private void RefreshHiredWorkerSlots()
	{
		if (_workerSlotContainer == null || _workerSlotPrefab == null)
			return;

		_workerContainerSelectionGroup?.ClearSelection(true);
		ClearSlots(_workerSlotContainer);

		foreach (WorkerHired workerData in WorkerManager.Instance.HiredWorkersList)
		{
			WorkerHiredSlotUI workerSlotUI = Instantiate(_workerSlotPrefab, _workerSlotContainer);
			workerSlotUI.Setup(workerData, SelectWorker);

			if (_currentTab == WorkerUITab.Workers && workerData == _selectedWorker)
				workerSlotUI.SelectVisual(true);
		}
	}

	private void ClearSlots(Transform container)
	{
		if (container == null)
			return;

		for (int i = container.childCount - 1; i >= 0; i--)
		{
			// Disable immediately so any active entrance tweens stop before Destroy runs at end of frame
			GameObject child = container.GetChild(i).gameObject;
			child.SetActive(false);
			Destroy(child);
		}
	}

	private void SelectWorker(WorkerHired worker)
	{
		if (worker == null)
		{
			ClearWorkerDetails();
			return;
		}

		_selectedWorker = worker;

		if (_currentTab == WorkerUITab.Recruits)
			PopulateRecruitDetails(_selectedWorker);
		else if (_currentTab == WorkerUITab.Workers)
			PopulateHiredWorkerDetails(_selectedWorker);
	}

	private void PopulateRecruitDetails(WorkerHired recruit)
	{
		_recruitPortrait.sprite = recruit.WorkerPortrait;
		_recruitPortrait.enabled = recruit.WorkerPortrait != null;
		_recruitName.text = recruit.WorkerName;
		_recruitSkillLevel.text = $"<color=#F6D475><b>Skill Level:</b></color> <size=135%>{recruit.SkillLevel}</size>";
		_recruitMaintenanceLevel.text = $"<color=#F6D475><b>Maintenance Level:</b></color> <size=135%>{recruit.MaintenanceLevel}</size>";
		_recruitSalary.text = $"<color=#F6D475><b>Hire:</b></color> <size=135%>{recruit.HireCost}g</size> | <color=#F6D475><b>Daily:</b></color> <size=135%>{recruit.Salary}g</size>";
		_recruitDescription.text = FormatSpecialtyDescription(recruit);

		UpdateHireButtonInteractable();
	}

	private void PopulateHiredWorkerDetails(WorkerHired worker)
	{
		// 1. Populate worker identity, stats, morale, and upkeep labels
		_workerPortrait.sprite = worker.WorkerPortrait;
		_workerPortrait.enabled = worker.WorkerPortrait != null;
		_workerName.text = worker.WorkerName;
		_workerSkillLevel.text = $"<color=#F6D475><b>Skill Level:</b></color> <size=135%>{worker.SkillLevel}</size>";
		_workerMaintenanceLevel.text = $"<color=#F6D475><b>Maintenance Level:</b></color> <size=135%>{worker.MaintenanceLevel}</size>";
		_workerSalary.text = $"<color=#F6D475><b>Salary:</b></color> <size=135%>{worker.Salary}g/day</size>";
		_workerMorale.text = $"{worker.GetMoraleString()}";
		_workerSustenanceIcon.enabled = true;
		_workerSustenance.text = $"{worker.SustenanceRequiredPerDay}";
		_workerDescription.text = FormatSpecialtyDescription(worker);

		// 2. Populate current station assignment and update action buttons
		string stationName = worker.CurrentStation != null ? worker.CurrentStation.StationDisplayName : "None";
		_workerAssignment.text = $"Assigned: {stationName}";

		_unassignButton.interactable = worker.AssignmentType != WorkerAssignmentType.None;
		_assignButton.interactable = true;
		_releaseButton.interactable = true;

		// 3. Close any open assignment dropdown when switching selected workers
		CloseStationDropdown();
	}

	private string FormatSpecialtyDescription(WorkerHired worker)
	{
		if (worker == null || worker.Specialty == null)
			return "Specialty: None";

		WorkerSpecialtySo specialty = worker.Specialty;
		int bonusPercent = Mathf.RoundToInt(specialty.WorkBonus*100f);

		return $"Specialty: {specialty.DisplayName}\n"
			+ $"(+{bonusPercent}% at {specialty.TargetStationType})\n"
			+ $"{specialty.Description}";
	}

	private void UpdateHireButtonInteractable()
	{
		if (_hireButton == null)
			return;

		bool canHire = _currentTab == WorkerUITab.Recruits
			&& _selectedWorker != null
			&& (GoldManager.Instance == null || GoldManager.Instance.CanAfford(_selectedWorker.HireCost));

		_hireButton.interactable = canHire;
	}

	private void ClearWorkerDetails()
	{
		_selectedWorker = null;
		_recruitsContainerSelectionGroup?.ClearSelection(true);
		_workerContainerSelectionGroup?.ClearSelection(true);

		// 1. Reset recruit details panel
		_recruitPortrait.sprite = null;
		_recruitPortrait.enabled = false;
		_recruitName.text = "Select a recruit";
		_recruitSkillLevel.text = "";
		_recruitMaintenanceLevel.text = "";
		_recruitSalary.text = "";
		_recruitDescription.text = "";
		_hireButton.interactable = false;

		// 2. Reset hired worker details panel
		_workerPortrait.sprite = null;
		_workerPortrait.enabled = false;
		_workerName.text = "Select a worker";
		_workerSkillLevel.text = "";
		_workerMaintenanceLevel.text = "";
		_workerMorale.text = "";
		_workerSalary.text = "";
		_workerSustenance.text = "";
		_workerSustenanceIcon.enabled = false;
		_workerDescription.text = "";
		_workerAssignment.text = "";
		_unassignButton.interactable = false;
		_assignButton.interactable = false;
		_releaseButton.interactable = false;

		// 3. Close station assignment dropdown
		CloseStationDropdown();
	}

	#endregion

	#region WORKER_ACTIONS

	private void HireWorker()
	{
		// 1. Validate selection and gold affordability
		if (_selectedWorker == null)
		{
			_hireButtonFeedback?.PlayErrorShake(emitParticles: true);
			return;
		}

		if (GoldManager.Instance != null && !GoldManager.Instance.CanAfford(_selectedWorker.HireCost))
		{
			UpdateHireButtonInteractable();
			_hireButtonFeedback?.PlayErrorShake(emitParticles: true);
			return;
		}

		// 2. Clear selection before requesting so RefreshUI does not re-render the removed recruit
		WorkerHired workerToHire = _selectedWorker;
		ClearWorkerDetails();
		EventBus.RequestWorkerHire(workerToHire);

		// 3. Play celebratory feedback on the Hire button
		_hireButtonFeedback?.PlaySuccessPunch(emitParticles: true);
	}

	private void UnassignWorker()
	{
		// 1. Validate that the selected worker is currently assigned to a station
		if (_selectedWorker == null || _selectedWorker.AssignmentType == WorkerAssignmentType.None)
		{
			_unassignButtonFeedback?.PlayErrorShake(emitParticles: true);
			return;
		}

		// 2. Clear assignment and play confirmation feedback
		CloseStationDropdown();
		EventBus.RequestWorkerAssign(_selectedWorker, null);
		_unassignButtonFeedback?.PlaySuccessPunch(emitParticles: true);
	}

	private void ReleaseWorker()
	{
		// 1. Validate worker selection
		if (_selectedWorker == null)
		{
			_releaseButtonFeedback?.PlayErrorShake(emitParticles: true);
			return;
		}

		// 2. Clear selection before requesting so RefreshUI does not re-render the released worker
		WorkerHired workerToRelease = _selectedWorker;
		ClearWorkerDetails();
		EventBus.RequestWorkerRelease(workerToRelease);

		// 3. Play confirmation feedback on the Release button
		_releaseButtonFeedback?.PlaySuccessPunch(emitParticles: true);
	}

	#endregion

	#region STATION_DROPDOWN

	private void ToggleStationDropdown()
	{
		if (_selectedWorker == null)
			return;

		if (_stationDropdownPanel.activeSelf)
		{
			CloseStationDropdown();
		} else
		{
			_stationDropdownPanel.SetActive(true);
			PopulateStationDropdown();
		}
	}

	private void CloseStationDropdown()
	{
		if (_stationDropdownPanel != null)
			_stationDropdownPanel.SetActive(false);
	}

	private void PopulateStationDropdown()
	{
		ClearSlots(_stationOptionsContainer);

		if (WorkerStationRegistry.Instance == null || _assignStationPrefab == null)
			return;

		foreach (IWorkerStation station in WorkerStationRegistry.Instance.ActiveStationsList)
		{
			WorkerAssignStationUI stationOptionUI = Instantiate(_assignStationPrefab, _stationOptionsContainer);
			bool isAlreadyAssigned = _selectedWorker != null && _selectedWorker.CurrentStation == station;
			stationOptionUI.Setup(station, isAlreadyAssigned, HandleStationOptionSelected);
		}

		// Play spawn animation
		_uiFeedbackSpawnStaggered?.PlayEntranceFromContainer(_stationOptionsContainer);
	}

	#endregion
}
