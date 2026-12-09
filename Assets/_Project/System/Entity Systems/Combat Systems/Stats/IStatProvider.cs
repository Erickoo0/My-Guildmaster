/// <summary>
/// Provides unified access to an entity's Health, Mana, Level, and EntityStats components.
/// </summary>
public interface IStatProvider
{
	Health EntityHealth { get; }
	Mana EntityMana { get; }
	Level EntityLevel { get; }
	EntityStats EntityStats { get; }
}
