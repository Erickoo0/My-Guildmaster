using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
/// <summary>
/// Manages displaying the crafting station UI, recipe ingredients, and crafting triggers.
/// </summary>
public class CraftingStationUI : MonoBehaviour
{
	[Header("References")]
	[SerializeField] private GameObject _menuPanel;
	[SerializeField] private GameObject _recipeSlotPrefab;
	[SerializeField] private Transform _recipeSlotContainer;
	[SerializeField] private GameObject _reosurceSlotPrefab;
	[SerializeField] private Transform _resourceSlotContainer;

	[Header("Item Detail & Crafting")]
	[SerializeField] private TextMeshProUGUI _itemName;
	[SerializeField] private TextMeshProUGUI _itemDescription;
	[SerializeField] private Image _itemIcon;
	[SerializeField] private Button _craftButton;

	private readonly List<GameObject> _activeResourceSlotsList = new List<GameObject>();
	private readonly List<CraftingRecipeSlotUI> _recipeSlotsList = new List<CraftingRecipeSlotUI>();
	private ItemDataSo _selectedRecipe;

	#region PUBLIC_API

	/// <summary>
	/// Toggles the crafting menu open or closed in response to player input.
	/// </summary>
	public void ToggleMenu(InputAction.CallbackContext context)
	{
		if (!context.performed)
			return;

		if (!_menuPanel.activeSelf)
			EventBus.RequestOpenMenu(_menuPanel);
		else
			EventBus.RequestCloseMenu(_menuPanel);
	}

	#endregion

	#region UNITY_LIFECYCLE

	private void Start()
	{
		// 1. Subscribe to recipe, inventory, and craft button events
		EventBus.OnCraftingRecipeUnlocked += HandleRecipeUnlocked;
		ItemStoragePlayer.Instance.OnSlotUpdated += HandleInventoryUpdated;
		_craftButton.onClick.AddListener(HandleCraftButtonClicked);

		// 2. Spawn slots for all initially unlocked crafting recipes
		foreach (ItemDataSo recipe in CraftingRecipeManager.Instance.UnlockedRecipesList)
			CreateRecipeSlotUI(recipe);

		// 3. Reset item detail display
		ClearItemDetails();
	}

	private void OnDestroy()
	{
		EventBus.OnCraftingRecipeUnlocked -= HandleRecipeUnlocked;
		if (ItemStoragePlayer.Instance != null)
			ItemStoragePlayer.Instance.OnSlotUpdated -= HandleInventoryUpdated;
	}

	#endregion

	#region EVENT_HANDLERS

	private void HandleRecipeUnlocked(ItemDataSo newRecipe) => CreateRecipeSlotUI(newRecipe);

	private void HandleInventoryUpdated(int _) => RefreshItemDetails();

	private void HandleRecipeSelected(CraftingRecipeSlotUI selectedSlot, ItemDataSo recipe)
	{
		// 1. Update selected recipe metadata
		_selectedRecipe = recipe;
		_itemName.text = recipe.ItemName;
		_itemDescription.text = recipe.ItemDescription;
		_itemIcon.sprite = recipe.ItemIcon[0];

		// 2. Refresh ingredient counts and craft button interactability
		RefreshItemDetails();
	}

	private void HandleCraftButtonClicked()
	{
		if (_selectedRecipe != null)
			EventBus.RequestCraftItem(_selectedRecipe);
	}

	#endregion

	#region UI_CONSTRUCTION

	private void CreateRecipeSlotUI(ItemDataSo newRecipe)
	{
		// 1. Instantiate recipe slot prefab
		GameObject newRecipeSlot = Instantiate(_recipeSlotPrefab, _recipeSlotContainer);

		// 2. Configure recipe slot and listen for selection
		if (newRecipeSlot.TryGetComponent(out CraftingRecipeSlotUI slotUI))
		{
			slotUI.Setup(newRecipe);
			slotUI.OnRecipeSelected += HandleRecipeSelected;
			_recipeSlotsList.Add(slotUI);
		}
	}

	private void RefreshItemDetails()
	{
		_itemIcon.color = Color.white;

		// 1. Clear old resource slot prefabs
		foreach (GameObject resourceSlotUI in _activeResourceSlotsList)
			Destroy(resourceSlotUI);
		_activeResourceSlotsList.Clear();

		// 2. Validate selected recipe
		if (_selectedRecipe == null || !_selectedRecipe.TryGetProperty(out ItemPropertyCraftingRecipe recipe))
		{
			_craftButton.interactable = false;
			return;
		}

		// 3. Spawn ingredient slots and populate player inventory counts
		foreach (ItemPropertyCraftingRecipe.ResourceRequirement requirement in recipe.RequiredResourcesList)
		{
			int totalFound = 0;

			// 4. Count matching ingredients in player inventory
			for (int i = 0; i < ItemStoragePlayer.Instance.StorageCapacity; i++)
			{
				ItemInstance item = ItemStoragePlayer.Instance.GetItem(i);
				if (item != null && item.DataSo == requirement.ItemDataSo)
					totalFound += item.stackSize;
			}

			// 5. Instantiate resource slot UI and track it
			GameObject resourceSlotUI = Instantiate(_reosurceSlotPrefab, _resourceSlotContainer);
			_activeResourceSlotsList.Add(resourceSlotUI);

			// 6. Populate resource slot visuals and counts
			if (resourceSlotUI.TryGetComponent(out CraftingResourceSlotUI resourceSlot))
				resourceSlot.Setup(requirement.ItemDataSo, requirement.Amount, totalFound);

			// 7. Update craft button interactability
			_craftButton.interactable = CraftingStationManager.Instance.HasResources(recipe);
		}
	}

	private void ClearItemDetails()
	{
		_selectedRecipe = null;
		_itemIcon.color = Color.clear;
		_itemName.text = "";
		_itemDescription.text = "";
		_craftButton.interactable = false;
	}

	#endregion
}
