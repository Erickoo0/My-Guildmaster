using System.Collections.Generic;
using UnityEngine;
/// <summary>
/// Handles unlocking and tracking available alchemy recipes.
/// </summary>
public class AlchemyRecipeManager : MonoBehaviour, ISaveable
{
	[Header("Recipes")]
	[SerializeField] private List<ItemDataSo> defaultRecipesList = new List<ItemDataSo>();

	public static AlchemyRecipeManager Instance { get; private set; }
	public List<ItemDataSo> UnlockedRecipesList { get; private set; } = new List<ItemDataSo>();
	public int LoadPriority => 20;

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void ResetStatics()
	{
		Instance = null;
	}

	#region UNITY_LIFECYCLE

	private void Awake()
	{
		if (Instance != null && Instance != this)
		{
			Destroy(gameObject);
			return;
		}

		Instance = this;
	}

	private void Start()
	{
		foreach (ItemDataSo recipe in defaultRecipesList)
			UnlockRecipe(recipe, notifyAnnouncement: false);
	}

	private void OnDestroy()
	{
		if (Instance == this)
			Instance = null;
	}

	#endregion

	#region PUBLIC_API

	/// <summary>
	/// Unlocks an alchemy recipe if it is valid and not already unlocked.
	/// </summary>
	public bool UnlockRecipe(ItemDataSo newRecipe, bool notifyAnnouncement = true)
	{
		// 1. Skip if the recipe is already unlocked
		if (newRecipe == null || IsRecipeUnlocked(newRecipe))
			return false;

		// 2. Verify the item defines an alchemy recipe property
		if (!newRecipe.TryGetProperty<ItemPropertyAlchemyRecipe>(out _))
			return false;

		// 3. Record the unlocked recipe and notify listeners
		UnlockedRecipesList.Add(newRecipe);
		EventBus.RequestAlchemyRecipeUnlocked(newRecipe);

		// 4. Show toast notification for live gameplay unlocks
		if (notifyAnnouncement)
		{
			EventBus.RequestAnnouncement(AnnouncementRequest.Toast(
				title: "Alchemy Recipe Unlocked",
				message: newRecipe.ItemName,
				icon: newRecipe.PrimaryIcon,
				preset: AnnouncementPreset.Unlock));
		}

		return true;
	}

	/// <summary>
	/// Checks if an recipe has already been unlocked.
	/// </summary>
	public bool IsRecipeUnlocked(ItemDataSo recipe) => recipe != null && UnlockedRecipesList.Contains(recipe);

	#endregion

	#region SAVE_LOAD

	/// <summary>
	/// Serializes all unlocked alchemy recipe IDs into <paramref name="saveData"/>.
	/// </summary>
	public void PopulateSaveData(SaveData saveData)
	{
		if (saveData == null)
			return;

		// 1. Reset saved recipe list
		saveData.UnlockedAlchemyRecipeIDs.Clear();

		// 2. Serialize all unlocked alchemy recipe item IDs
		foreach (ItemDataSo recipe in UnlockedRecipesList)
		{
			if (recipe != null && !string.IsNullOrEmpty(recipe.ItemID))
				saveData.UnlockedAlchemyRecipeIDs.Add(recipe.ItemID);
		}
	}

	/// <summary>
	/// Unlocks all saved alchemy recipes from <paramref name="saveData"/>.
	/// </summary>
	public void LoadFromSaveData(SaveData saveData)
	{
		if (saveData == null || saveData.UnlockedAlchemyRecipeIDs == null)
			return;

		// 1. Resolve ItemDatabase from player storage
		ItemDatabase itemDatabase = ItemStoragePlayer.Instance != null ? ItemStoragePlayer.Instance.ItemDatabase : null;
		if (itemDatabase == null)
			return;

		// 2. Unlock every saved recipe while skipping any already unlocked
		foreach (string recipeID in saveData.UnlockedAlchemyRecipeIDs)
		{
			ItemDataSo recipeItem = itemDatabase.GetItem(recipeID);
			if (recipeItem != null)
				UnlockRecipe(recipeItem, notifyAnnouncement: false);
		}
	}

	#endregion
}
