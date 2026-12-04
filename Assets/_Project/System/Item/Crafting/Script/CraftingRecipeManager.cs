using System.Collections.Generic;
using UnityEngine;
/// <summary>
/// Handles unlocking and tracking available crafting recipes.
/// </summary>
public class CraftingRecipeManager : MonoBehaviour
{
	[Header("Recipes")]
	[SerializeField] private List<ItemDataSo> defaultRecipesList = new List<ItemDataSo>();

	public static CraftingRecipeManager Instance { get; private set; }
	public List<ItemDataSo> UnlockedRecipesList { get; private set; } = new List<ItemDataSo>();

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
			UnlockRecipe(recipe);
	}

	/// <summary>
	/// Unlocks a crafting recipe if it is valid and not already unlocked.
	/// </summary>
	public void UnlockRecipe(ItemDataSo newRecipe)
	{
		// 1. Skip if the recipe is already unlocked
		if (UnlockedRecipesList.Contains(newRecipe))
			return;

		// 2. Verify the item defines a crafting recipe property
		if (!newRecipe.TryGetProperty<ItemPropertyCraftingRecipe>(out _))
			return;

		// 3. Record the unlocked recipe and notify listeners
		UnlockedRecipesList.Add(newRecipe);
		EventBus.RequestCraftingRecipeUnlocked(newRecipe);
		Debug.Log($"CraftingRecipeManager: Unlocked {newRecipe.ItemName} recipe");
	}
}
