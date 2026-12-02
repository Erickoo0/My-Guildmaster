using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
/// <summary>
/// Manages the Alchemy Station UI, dynamically binding its recipe view, output slot,
/// and assigned workers panel to whichever local AlchemyStationManager was interacted with.
/// </summary>
public class AlchemyStationUI : MonoBehaviour
{
	[Header("References")]
	[SerializeField] private GameObject _menuPanel;
	[SerializeField] private GameObject _recipeSlotPrefab;
	[SerializeField] private Transform _recipeSlotContainer;
	[SerializeField] private GameObject _resourceSlotPrefab;
	[SerializeField] private Transform[] _resourceSlotContainers;
	[SerializeField] private ItemSlotUI _itemSlotUI;
	[SerializeField] private WorkerAssignedPanelUI _workerAssignedPanelUI;

	[Header("Item Detail")]
	[SerializeField] private TextMeshProUGUI _itemName;
	[SerializeField] private TextMeshProUGUI _itemDescription;
	[SerializeField] private Image _itemIcon;

	[Header("Brewing")]
	[SerializeField] private GameObject _brewingProgressBar;
	[SerializeField] private Image _brewingProgressBarFill;
	[SerializeField] private Button _brewButton;

	private readonly List<GameObject> _activeResourceSlotsList = new List<GameObject>();
	private readonly List<AlchemyRecipeSlotUI> _recipeSlotsList = new List<AlchemyRecipeSlotUI>();

	private AlchemyStationManager _currentAlchemyStation;
	private ItemDataSo _selectedRecipe;

	private void Start()
	{
		// 1. Subscribe to EventBus, inventory, and button events
		EventBus.OnAlchemyStationOpenRequested += HandleStationOpened;
		EventBus.OnMenuClosed += HandleMenuClosed;
		EventBus.OnAlchemyRecipeUnlocked += CreateRecipeSlotUI;

		if (ItemStoragePlayer.Instance != null)
			ItemStoragePlayer.Instance.OnSlotUpdated += HandleInventoryUpdated;

		if (_brewButton != null)
			_brewButton.onClick.AddListener(OnBrewButtonClicked);

		// 2. Populate initially unlocked alchemy recipes
		if (AlchemyRecipeManager.Instance != null)
		{
			foreach (ItemDataSo recipe in AlchemyRecipeManager.Instance.UnlockedRecipesList)
				CreateRecipeSlotUI(recipe);
		}

		// 3. Reset item detail display
		ClearItemDetails();
	}

	private void Update()
	{
		// 1. Only update progress bar while the menu is open and bound to a station
		if (_menuPanel == null || !_menuPanel.activeSelf || _currentAlchemyStation == null)
			return;

		// 2. Sync brewing progress bar and disable brew button while brewing
		if (_currentAlchemyStation.IsBrewing)
		{
			_brewingProgressBarFill.fillAmount = _currentAlchemyStation.BrewProgress;
			_brewButton.interactable = false;
		}
	}

	private void OnDestroy()
	{
		// 1. Unsubscribe from global and inventory events safely
		EventBus.OnAlchemyStationOpenRequested -= HandleStationOpened;
		EventBus.OnMenuClosed -= HandleMenuClosed;
		EventBus.OnAlchemyRecipeUnlocked -= CreateRecipeSlotUI;

		if (ItemStoragePlayer.Instance != null)
			ItemStoragePlayer.Instance.OnSlotUpdated -= HandleInventoryUpdated;

		if (_brewButton != null)
			_brewButton.onClick.RemoveListener(OnBrewButtonClicked);

		// 2. Unsubscribe from recipe slots and any currently bound station
		foreach (AlchemyRecipeSlotUI slotUI in _recipeSlotsList)
		{
			if (slotUI != null)
				slotUI.OnRecipeSelected -= HandleRecipeSelected;
		}

		if (_currentAlchemyStation != null)
			_currentAlchemyStation.OnSlotUpdated -= HandleStationUpdated;
	}

	#region UI_CONSTRUCTION

	private void CreateRecipeSlotUI(ItemDataSo newRecipe)
	{
		// 1. Instantiate recipe slot prefab
		GameObject newRecipeSlot = Instantiate(_recipeSlotPrefab, _recipeSlotContainer);

		// 2. Configure recipe slot and listen for selection
		if (newRecipeSlot.TryGetComponent(out AlchemyRecipeSlotUI slotUI))
		{
			slotUI.Setup(newRecipe);
			slotUI.OnRecipeSelected += HandleRecipeSelected;
			_recipeSlotsList.Add(slotUI);
		}
	}

	private void RefreshItemDetails()
	{
		_itemIcon.color = Color.white;

		// 1. Clear previous ingredient requirement slots
		foreach (GameObject resourceSlotUI in _activeResourceSlotsList)
		{
			if (resourceSlotUI != null)
				Destroy(resourceSlotUI);
		}
		_activeResourceSlotsList.Clear();

		// 2. Validate selected recipe and bound station
		if (_selectedRecipe == null
			|| _currentAlchemyStation == null
			|| !_selectedRecipe.TryGetProperty(out ItemPropertyAlchemyRecipe recipe))
		{
			_brewButton.interactable = false;
			return;
		}

		// 3. Spawn ingredient slots and populate player inventory counts
		int containerIndex = 0;
		foreach (ItemPropertyAlchemyRecipe.ResourceRequirement requirement in recipe.RequiredResourcesList)
		{
			if (containerIndex >= _resourceSlotContainers.Length)
			{
				Debug.LogWarning("AlchemyStationUI: Not enough resource slot containers for all required resources.");
				break;
			}

			int totalFound = 0;

			// 4. Count matching ingredients in player inventory
			if (ItemStoragePlayer.Instance != null)
			{
				for (int i = 0; i < ItemStoragePlayer.Instance.StorageCapacity; i++)
				{
					ItemInstance item = ItemStoragePlayer.Instance.GetItem(i);
					if (item != null && item.DataSo == requirement.ItemDataSo)
						totalFound += item.stackSize;
				}
			}

			// 5. Instantiate resource slot UI inside its designated container
			Transform targetContainer = _resourceSlotContainers[containerIndex];
			GameObject resourceSlotUI = Instantiate(_resourceSlotPrefab, targetContainer);
			_activeResourceSlotsList.Add(resourceSlotUI);
			containerIndex++;

			// 6. Populate resource slot visuals and counts
			if (resourceSlotUI.TryGetComponent(out AlchemyResourceSlotUI resourceSlot))
				resourceSlot.Setup(requirement.ItemDataSo, requirement.Amount, totalFound);
		}

		// 7. Evaluate whether brewing can start on this station
		bool hasResources = _currentAlchemyStation.HasResources(recipe);
		bool itemSlotEmpty = _currentAlchemyStation.GetItem(0) == null;
		bool isBrewing = _currentAlchemyStation.IsBrewing;
		_brewButton.interactable = hasResources && itemSlotEmpty && !isBrewing;

		// 8. Sync progress bar with the currently opened station's brew progress
		_brewingProgressBarFill.fillAmount = isBrewing ? _currentAlchemyStation.BrewProgress : 0f;
	}

	private void ClearItemDetails()
	{
		_selectedRecipe = null;
		_itemIcon.color = Color.clear;
		_itemName.text = "";
		_itemDescription.text = "";
		_brewButton.interactable = false;
	}

	private void UnbindCurrentStation()
	{
		if (_currentAlchemyStation != null)
		{
			_currentAlchemyStation.OnSlotUpdated -= HandleStationUpdated;
			_currentAlchemyStation = null;
		}

		if (_workerAssignedPanelUI != null)
			_workerAssignedPanelUI.UnbindStation();

		ClearItemDetails();
	}

	#endregion

	#region EVENT_HANDLERS

	private void HandleInventoryUpdated(int _) => RefreshItemDetails();

	private void HandleStationUpdated(int _)
	{
		_itemSlotUI.RefreshSlotUI();
		RefreshItemDetails();
	}

	private void HandleRecipeSelected(AlchemyRecipeSlotUI selectedSlot, ItemDataSo selectedRecipe)
	{
		// 1. Display selected recipe metadata
		_selectedRecipe = selectedRecipe;
		_itemName.text = selectedRecipe.ItemName;
		_itemDescription.text = selectedRecipe.ItemDescription;
		_itemIcon.sprite = selectedRecipe.ItemIcon[0];

		// 2. Refresh ingredient counts and brew button interactability
		RefreshItemDetails();
	}

	private void HandleStationOpened(AlchemyStationManager station)
	{
		if (station == null)
			return;

		// 1. Toggle menu closed if the player interacted with the already-open station
		if (_menuPanel.activeSelf && _currentAlchemyStation == station)
		{
			EventBus.RequestCloseMenu(_menuPanel);
			UnbindCurrentStation();
			return;
		}

		// 2. Unsubscribe from any previously opened alchemy station
		if (_currentAlchemyStation != null)
			_currentAlchemyStation.OnSlotUpdated -= HandleStationUpdated;

		// 3. Bind to the newly accessed local alchemy station
		_currentAlchemyStation = station;
		_currentAlchemyStation.OnSlotUpdated += HandleStationUpdated;
		_itemSlotUI.Setup(_currentAlchemyStation, 0);

		// 4. Bind the assigned workers panel to this specific station's WorkerStationProp
		if (_workerAssignedPanelUI != null)
			_workerAssignedPanelUI.BindStation(_currentAlchemyStation.WorkerStation);

		// 5. Open the menu and refresh recipe details
		if (!_menuPanel.activeSelf)
			EventBus.RequestOpenMenu(_menuPanel);

		RefreshItemDetails();
	}

	private void HandleMenuClosed(GameObject closedMenu)
	{
		if (closedMenu == _menuPanel)
			UnbindCurrentStation();
	}

	private void OnBrewButtonClicked()
	{
		if (_selectedRecipe != null && _currentAlchemyStation != null)
			_currentAlchemyStation.TryBrew(_selectedRecipe);
	}

	#endregion
}
