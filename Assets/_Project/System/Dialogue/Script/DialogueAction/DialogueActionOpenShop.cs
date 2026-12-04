using System;
/// <summary>
/// Dialogue action that opens the shop UI for the active speaker if they implement <see cref="IShopKeeper"/>.
/// </summary>
[Serializable]
public class DialogueActionOpenShop : DialogueAction
{
	/// <summary>
	/// Opens the shop UI using the current speaker's shop inventory.
	/// </summary>
	public override void Execute()
	{
		if (DialogueManager.Instance == null || ShopManager.Instance == null) return;

		if (DialogueManager.Instance.CurrentSpeaker is IShopKeeper shopKeeper)
			ShopManager.Instance.SetupShop(shopKeeper.ShopList);
	}
}
