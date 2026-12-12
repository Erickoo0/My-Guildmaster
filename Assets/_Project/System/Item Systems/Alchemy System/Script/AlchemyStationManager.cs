using System;
using UnityEngine;
using UnityEngine.UI;
/// <summary>
/// Handles brewing of alchemy recipes on an individual alchemy station prop.
/// Composes a WorkerStationProp component for local worker assignment and per-station speed scaling,
/// and persists output slot and active brewing state via <see cref="ISaveable"/>.
/// </summary>
[RequireComponent(typeof(WorkerStationProp))]
public class AlchemyStationManager : MonoBehaviour, IItemStorage, IInteractable, ISaveable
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
	public float BrewProgress => IsBrewing && _brewDuration > 0f ? Mathf.Clamp01(_brewTimer/_brewDuration) : 0f;

	private string StationID => _workerStationProp != null ? _workerStationProp.StationID : string.Empty;
	public event Action<int> OnSlotUpdated;
	public int StorageCapacity => 1;
	public bool CanDropToWorld => false;
	public int LoadPriority => 30;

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
		// Sync progress bar visibility with IsBrewing so runtime-spawned stations restored
		// during LoadGame() do not get their progress bar hidden on the following frame.
		SyncProgressBarVisuals();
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
		if (_itemSlot[0]?.DataSo == null)
			return;

		// 2. Resolve world item prefab to spawn
		GameObject defaultPrefab = ItemStoragePlayer.Instance != null ? ItemStoragePlayer.Instance.DefaultItemObjectPrefab : null;
		GameObject prefabToSpawn = _itemSlot[0].DataSo.ItemObject != null ? _itemSlot[0].DataSo.ItemObject : defaultPrefab;
		if (prefabToSpawn == null)
			return;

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
		SyncProgressBarVisuals();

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

	#region SAVE_LOAD

	/// <summary>
	/// Serializes this station's output item and active brewing progress into <paramref name="saveData"/>.
	/// </summary>
	public void PopulateSaveData(SaveData saveData)
	{
		if (saveData == null)
			return;

		// 1. Skip idle stations with an empty output slot
		bool hasOutput = _itemSlot[0]?.DataSo != null && _itemSlot[0].stackSize > 0;
		if (!IsBrewing && !hasOutput)
			return;

		string id = StationID;
		if (string.IsNullOrEmpty(id))
			return;

		// 2. Append serialized snapshot of output slot and active brewing timer
		saveData.SavedAlchemyStationsList.Add(new SavedAlchemyStation
		{
			StationID = id,
			OutputItemID = hasOutput ? _itemSlot[0].DataSo.ItemID : string.Empty,
			OutputItemStackSize = hasOutput ? _itemSlot[0].stackSize : 0,
			IsBrewing = IsBrewing && _brewingItem != null,
			BrewingItemID = IsBrewing && _brewingItem != null ? _brewingItem.ItemID : string.Empty,
			BrewDuration = IsBrewing ? _brewDuration : 0f,
			BrewTimer = IsBrewing ? _brewTimer : 0f
		});
	}

	/// <summary>
	/// Restores this station's output item and active brewing progress from <paramref name="saveData"/>.
	/// </summary>
	public void LoadFromSaveData(SaveData saveData)
	{
		if (saveData == null)
			return;

		// 1. Reset current runtime state cleanly before applying saved data
		ResetStationState();

		string id = StationID;
		if (string.IsNullOrEmpty(id) || saveData.SavedAlchemyStationsList == null)
			return;

		int savedIndex = saveData.SavedAlchemyStationsList.FindIndex(s => s.StationID == id);
		if (savedIndex < 0)
			return;

		SavedAlchemyStation savedStation = saveData.SavedAlchemyStationsList[savedIndex];

		// 2. Resolve ItemDatabase from player storage to reconstruct items
		ItemDatabase itemDatabase = ItemStoragePlayer.Instance != null ? ItemStoragePlayer.Instance.ItemDatabase : null;
		if (itemDatabase == null)
		{
			Debug.LogWarning($"[AlchemyStationManager] ({name}) Cannot restore station state: ItemDatabase not available.");
			return;
		}

		// 3. Restore finished item in output slot if present
		if (!string.IsNullOrEmpty(savedStation.OutputItemID) && savedStation.OutputItemStackSize > 0)
		{
			ItemDataSo outputItem = itemDatabase.GetItem(savedStation.OutputItemID);
			if (outputItem != null)
			{
				int clampedStack = Mathf.Clamp(savedStation.OutputItemStackSize, 1, Mathf.Max(1, outputItem.MaxStackSize));
				SetItem(0, new ItemInstance(outputItem, clampedStack));
			}
		}

		// 4. Restore active brewing progress and progress bar visuals
		if (savedStation.IsBrewing && !string.IsNullOrEmpty(savedStation.BrewingItemID))
		{
			ItemDataSo brewingItem = itemDatabase.GetItem(savedStation.BrewingItemID);
			if (brewingItem != null)
			{
				float duration = savedStation.BrewDuration;
				if (duration <= 0f && brewingItem.TryGetProperty(out ItemPropertyAlchemyRecipe recipe))
					duration = recipe.BrewingTime;

				_brewingItem = brewingItem;
				_brewDuration = Mathf.Max(0f, duration);
				_brewTimer = Mathf.Clamp(savedStation.BrewTimer, 0f, _brewDuration);
				IsBrewing = true;
				SyncProgressBarVisuals();
			}
		}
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
		_brewDuration = 0f;
		_brewTimer = 0f;
		SyncProgressBarVisuals();
	}

	private void ResetStationState()
	{
		IsBrewing = false;
		_brewingItem = null;
		_brewDuration = 0f;
		_brewTimer = 0f;
		SetItem(0, null);
		SyncProgressBarVisuals();
	}

	private void SyncProgressBarVisuals()
	{
		if (_brewingProgressBar != null)
			_brewingProgressBar.SetActive(IsBrewing);

		if (_brewingProgressBarFill != null)
			_brewingProgressBarFill.fillAmount = IsBrewing ? BrewProgress : 0f;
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
