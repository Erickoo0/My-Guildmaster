using System;
using UnityEngine;
/// <summary>
/// Usable item effect that unlocks an alchemy recipe via <see cref="AlchemyRecipeManager"/>.
/// Returns false if already known so <see cref="PlayerEquipmentManager"/> does not consume the item.
/// </summary>
[Serializable]
public class EffectUnlockAlchemyRecipe : Effect
{
	[SerializeField] private ItemDataSo _recipeToUnlock;

	public override bool Execute(EffectPayload payload)
	{
		if (_recipeToUnlock == null || AlchemyRecipeManager.Instance == null)
			return false;

		if (AlchemyRecipeManager.Instance.IsRecipeUnlocked(_recipeToUnlock))
		{
			EventBus.RequestAnnouncement(AnnouncementRequest.Toast("Recipe Already Unlocked", _recipeToUnlock.ItemName, _recipeToUnlock.PrimaryIcon));
			return false;
		}

		return AlchemyRecipeManager.Instance.UnlockRecipe(_recipeToUnlock, notifyAnnouncement: true);
	}

	public override Effect Clone() => new EffectUnlockAlchemyRecipe
	{
		_recipeToUnlock = _recipeToUnlock
	};
}
