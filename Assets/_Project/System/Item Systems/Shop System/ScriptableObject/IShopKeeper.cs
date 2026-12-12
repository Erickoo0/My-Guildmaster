/// <summary>
/// Marks an entity or prop as a merchant that supplies an item catalog to <see cref="ShopManager"/>.
/// </summary>
public interface IShopKeeper
{
	ItemDataSo[] ShopList { get; }
}
