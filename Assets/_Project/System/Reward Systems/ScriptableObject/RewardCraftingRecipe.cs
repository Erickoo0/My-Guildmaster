using System;
using UnityEngine;
/// <summary>
/// Reward that unlocks a crafting recipe via <see cref="CraftingRecipeManager"/>.
/// </summary>
[Serializable]
public class RewardCraftingRecipe : Reward
{
	[SerializeField] private ItemDataSo _recipe;

	public override bool IsReapplicableOnLoad => true;

	public override bool TryApply(RewardGrantContext context, out RewardDisplayEntry displayEntry)
	{
		displayEntry = default;
		if (_recipe == null || CraftingRecipeManager.Instance == null)
			return false;

		// 1. Suppress toast notification during silent loads or when RewardUI displays this recipe
		bool notifyToast = context == null || (!context.IsSilentLoad && !context.SuppressUnlockToasts);

		// 2. Try to unlock the recipe
		if (!CraftingRecipeManager.Instance.UnlockRecipe(_recipe, notifyToast))
			return false;

		displayEntry = new RewardDisplayEntry
		{
			Category = RewardDisplayCategory.Recipe,
			Title = "Crafting Recipe Unlocked:",
			AmountText = _recipe.ItemName,
			Icon = _recipe.PrimaryIcon
		};

		return true;
	}
}
