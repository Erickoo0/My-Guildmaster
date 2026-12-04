using System;
using UnityEngine;
using UnityEngine.UI;
/// <summary>
/// Displays an individual unlocked alchemy recipe button and supplies hover tooltip data.
/// </summary>
public class AlchemyRecipeSlotUI : MonoBehaviour, ITooltipTarget
{
	[Header("References")]
	[SerializeField] private Image _itemIcon;
	[SerializeField] private Button _recipeButton;

	public ItemDataSo RecipeData { get; private set; }

	public bool HasTooltipData => RecipeData != null;
	public string TooltipTitle => RecipeData != null ? RecipeData.ItemName : string.Empty;
	public string TooltipDescription => RecipeData != null ? RecipeData.ItemDescription : string.Empty;

	public event Action<AlchemyRecipeSlotUI, ItemDataSo> OnRecipeSelected;

	/// <summary>
	/// Binds the recipe slot icon and click handler to <paramref name="recipeData"/>.
	/// </summary>
	public void Setup(ItemDataSo recipeData)
	{
		RecipeData = recipeData;
		if (recipeData == null)
			return;

		// 1. Verify the item defines an alchemy recipe property
		if (recipeData.TryGetProperty<ItemPropertyAlchemyRecipe>(out _))
		{
			// 2. Apply the recipe icon
			if (_itemIcon != null)
				_itemIcon.sprite = recipeData.PrimaryIcon;

			// 3. Hook up the recipe selection click listener
			if (_recipeButton != null)
			{
				_recipeButton.onClick.RemoveAllListeners();
				_recipeButton.onClick.AddListener(() => OnRecipeSelected?.Invoke(this, RecipeData));
			}
		}
	}
}
