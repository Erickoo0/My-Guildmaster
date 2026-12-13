using System;
using UnityEngine;
/// <summary>
/// Usable item effect that unlocks a crafting recipe via <see cref="CraftingRecipeManager"/>.
/// Returns false if already known so <see cref="PlayerEquipmentManager"/> does not consume the item.
/// </summary>
[Serializable]
public class EffectUnlockCraftingRecipe : Effect
{
	[SerializeField] private ItemDataSo _recipeToUnlock;

	public override bool Execute(EffectPayload payload)
	{
		if (_recipeToUnlock == null || CraftingRecipeManager.Instance == null)
			return false;

		if (CraftingRecipeManager.Instance.IsRecipeUnlocked(_recipeToUnlock))
		{
			EventBus.RequestAnnouncement(AnnouncementRequest.Toast("Recipe Already Unlocked", _recipeToUnlock.ItemName, _recipeToUnlock.PrimaryIcon));
			return false;
		}

		return CraftingRecipeManager.Instance.UnlockRecipe(_recipeToUnlock, notifyAnnouncement: true);
	}

	public override Effect Clone() => new EffectUnlockCraftingRecipe
	{
		_recipeToUnlock = _recipeToUnlock
	};
}
