using System;
using UnityEngine;
using UnityEngine.UI;
/// <summary>
/// Handles brewing of alchemy recipes on an individual alchemy station prop.
/// Composes a WorkerStationProp component for local worker assignment and per-station speed scaling.
/// </summary>
[RequireComponent(typeof(WorkerStationProp))]
public class AlchemyStationManager : MonoBehaviour, IItemStorage, IInteractable
{

	[Header("References")]
	[SerializeField] private WorkerStationProp _workerStationProp;
	[SerializeField] private GameObject _brewingProgressBar;
	[SerializeField] private Image _brewingProgressBarFill;

	[Header("Settings")]
	[SerializeField] private bool _interactable = true;

	private readonly ItemInstance[] _itemSlot = new ItemInstance[1];
	private float _brewDuration;
	private float _brewTimer;
	private ItemDataSo _brewingItem;

	public IWorkerStation WorkerStation => _workerStationProp;
	public bool IsBrewing { get; private set; }
	public float BrewProgress => IsBrewing && _brewDuration > 0f ? _brewTimer/_brewDuration : 0f;
	public event Action<int> OnSlotUpdated;
	public int StorageCapacity => 1;
	public bool CanDropToWorld => false;

	#region UNITY_LIFECYCLE

	private void Awake()
	{
		if (_workerStationProp == null)
			_workerStationProp = GetComponent<WorkerStationProp>();

		if (_workerStationProp == null)
			Debug.LogWarning($"AlchemyStationManager ({name}): Missing WorkerStationProp component.");
	}

	private void Start()
	{
		if (_brewingProgressBar != null)
			_brewingProgressBar.SetActive(false);
	}

	private void Update()
	{
		if (PauseManager.IsGamePaused)
			return;

		BrewUpdate();
	}

	#endregion

	#region INTERACTION_LOGIC

	public bool CanInteract() => _interactable;

	/// <summary>
	/// Opens the alchemy station UI bound to this station instance.
	/// </summary>
	public void Interact(ControllerPlayer player = null)
	{
		if (!CanInteract())
			return;

		EventBus.RequestOpenAlchemyStation(this);
	}

	#endregion

	#region ITEM_STORAGE

	public ItemInstance GetItem(int index) => _itemSlot[0];

	/// <summary>
	/// Assigns an item to the station output slot and notifies storage listeners.
	/// </summary>
	public void SetItem(int index, ItemInstance item)
	{
		_itemSlot[0] = item;
		RefreshSlot(0);
	}

	public void SwapItems(int indexA, int indexB)
	{
		// Single output slot; swapping is not applicable
	}

	/// <summary>
	/// Spawns the output slot item into the world at <paramref name="spawnPosition"/> and clears the slot.
	/// </summary>
	public void DropItems(int index, Vector3 spawnPosition)
	{
		// 1. Check if output slot is empty
		if (_itemSlot[0] == null)
			return;

		// 2. Resolve world item prefab to spawn
		GameObject prefabToSpawn = _itemSlot[0].DataSo.ItemObject != null
			? _itemSlot[0].DataSo.ItemObject
			: ItemStoragePlayer.Instance.DefaultItemObjectPrefab;

		// 3. Instantiate world item and transfer ItemInstance data
		GameObject droppedItem = Instantiate(prefabToSpawn, spawnPosition, Quaternion.identity);
		if (droppedItem.TryGetComponent(out ItemObject itemObject))
			itemObject.SetItemObject(_itemSlot[0]);

		// 4. Clear the output slot and notify storage listeners
		_itemSlot[0] = null;
		RefreshSlot(0);
	}

	public void RefreshSlot(int index) => OnSlotUpdated?.Invoke(index);

	#endregion

	#region BREWING_API

	/// <summary>
	/// Validates station state, output slot, and ingredients, consumes resources, and starts brewing the recipe.
	/// Returns true if brewing started; otherwise false.
	/// </summary>
	public bool TryBrew(ItemDataSo itemToBrew)
	{
		// 1. Prevent starting while the station is already brewing
		if (IsBrewing)
		{
			Debug.Log("AlchemyStationManager: Station is already brewing.");
			return false;
		}

		// 2. Verify the item has an Alchemy Recipe property
		if (itemToBrew == null || !itemToBrew.TryGetProperty(out ItemPropertyAlchemyRecipe recipe))
			return false;

		// 3. Prevent starting if the output slot already holds a brewed item
		if (_itemSlot[0] != null)
		{
			Debug.Log("AlchemyStationManager: Output slot is already full.");
			return false;
		}

		// 4. Prevent starting if the player lacks required ingredients
		if (!HasResources(recipe))
		{
			Debug.Log($"AlchemyStationManager: Not enough resources to brew {itemToBrew.ItemName}.");
			return false;
		}

		// 5. Consume ingredients from player inventory
		ConsumeResources(recipe);

		// 6. Initialize brewing state and show progress bar
		_brewingItem = itemToBrew;
		_brewDuration = recipe.BrewingTime;
		_brewTimer = 0f;
		IsBrewing = true;

		if (_brewingProgressBar != null)
			_brewingProgressBar.SetActive(true);

		Debug.Log($"AlchemyStationManager: Started brewing {itemToBrew.ItemName}. Takes {_brewDuration} seconds.");
		return true;
	}

	/// <summary>
	/// Checks whether the player's inventory contains enough ingredients for the given recipe.
	/// </summary>
	public bool HasResources(ItemPropertyAlchemyRecipe recipe)
	{
		if (ItemStoragePlayer.Instance == null || recipe == null)
			return false;

		// 1. Loop through all required resources in the recipe
		foreach (ItemPropertyAlchemyRecipe.ResourceRequirement requiredResource in recipe.RequiredResourcesList)
		{
			int totalFound = 0;

			// 2. Count matching items across all player inventory slots
			for (int i = 0; i < ItemStoragePlayer.Instance.StorageCapacity; i++)
			{
				ItemInstance item = ItemStoragePlayer.Instance.GetItem(i);
				if (item != null && item.DataSo == requiredResource.ItemDataSo)
					totalFound += item.stackSize;
			}

			// 3. Fail early if any required ingredient is short
			if (totalFound < requiredResource.Amount)
				return false;
		}

		return true;
	}

	#endregion

	#region BREWING_HELPERS

	private void BrewUpdate()
	{
		if (!IsBrewing)
			return;

		// 1. Tick brew timer scaled by workers assigned to this specific alchemy station
		float brewWorkMultiplier = _workerStationProp != null ? _workerStationProp.GetWorkMultiplier() : 1f;
		_brewTimer += Time.deltaTime*brewWorkMultiplier;

		// 2. Update world-space progress bar
		if (_brewingProgressBar != null && _brewingProgressBarFill != null)
			_brewingProgressBarFill.fillAmount = BrewProgress;

		// 3. Complete brewing once duration is reached
		if (_brewTimer >= _brewDuration)
			FinishBrewing();
	}

	private void FinishBrewing()
	{
		// 1. Place finished item in the output slot
		IsBrewing = false;
		SetItem(0, new ItemInstance(_brewingItem, 1));
		Debug.Log($"AlchemyStationManager: Finished brewing {_brewingItem.ItemName}");

		// 2. Reset active brewing references and hide world-space progress bar
		_brewingItem = null;
		if (_brewingProgressBar != null)
			_brewingProgressBar.SetActive(false);
	}

	private void ConsumeResources(ItemPropertyAlchemyRecipe recipe)
	{
		if (ItemStoragePlayer.Instance == null || recipe == null)
			return;

		// 1. Loop through each required ingredient
		foreach (ItemPropertyAlchemyRecipe.ResourceRequirement requiredResource in recipe.RequiredResourcesList)
		{
			int amountLeftToConsume = requiredResource.Amount;

			// 2. Drain matching stacks across player inventory slots until requirement is met
			for (int i = 0; i < ItemStoragePlayer.Instance.StorageCapacity; i++)
			{
				ItemInstance item = ItemStoragePlayer.Instance.GetItem(i);
				if (item == null || item.DataSo != requiredResource.ItemDataSo)
					continue;

				if (item.stackSize > amountLeftToConsume)
				{
					item.stackSize -= amountLeftToConsume;
					amountLeftToConsume = 0;
					ItemStoragePlayer.Instance.SetItem(i, item);
					break;
				} else
				{
					amountLeftToConsume -= item.stackSize;
					ItemStoragePlayer.Instance.SetItem(i, null);
				}

				if (amountLeftToConsume <= 0)
					break;
			}
		}
	}

	#endregion
}
