public interface ISaveable
{
	/// <summary>
	/// Controls order in which systems load.
	/// Lower values load earlier.
	/// 0: Global prerequisites (GameFlagManager, WorldTime, LocationManager)
	/// 10: Structural spawners (PlacementManager)
	/// 20: Default gameplay systems (Player, Gold, Skill Trees, Inventory, Recipes)
	/// 25: Post-recipe progression systems (ResearchManager)
	/// 30: Dependent or runtime-spawned systems (Quests, Containers, Alchemy Stations)
	/// 35: Systems depending on restored stations (WorkerManager)
	/// </summary>
	int LoadPriority => 20;

	// Passes the SaveData box to the script so it can put its data inside
	void PopulateSaveData(SaveData saveData);

	// Passes the filled SaveData box back to the script so it can extract its data
	void LoadFromSaveData(SaveData saveData);
}
