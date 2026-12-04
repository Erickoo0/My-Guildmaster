using System;
/// <summary>
/// Legacy enum keys replaced by <see cref="GameFlagSo"/> and <see cref="GameStatSo"/> ScriptableObjects.
/// Safe to delete from Unity once existing Dialogue, Quest, Research, and NPC assets are re-wired.
/// </summary>
[Obsolete("Migrated to GameFlagSo and GameStatSo ScriptableObjects. Safe to delete once assets are re-wired.")]
public static class FlagKeys
{
	/// <summary>
	/// Legacy boolean world and progression flag keys.
	/// </summary>
	public enum GameFlag
	{
		// NPC & DIALOGUE
		NPC_Met_Mai,
		NPC_Met_Edwin,
		NPC_Met_Stob,
		NPC_Met_Jane,
		NPC_Met_Eric,

		// SPELLS
		Spell_Unlocked_Fireball,
		Spell_Unlocked_Lightning_Orb,
		Spell_Unlocked_Ice_Wall,
		Spell_Unlocked_Heal,

		// WORLD & TIME
		Event_Bridge_Repaired,
		Season_First_Winter_Reached,
	}

	/// <summary>
	/// Legacy integer progression and world stat keys.
	/// </summary>
	public enum GameStat
	{
		// NPC & DIALOGUE
		Npcs_Met,

		// QUESTS
		Quest_Tutorial,

		// WORLD
		SkyTower_HighestFloorReached,

		// STATS
		Player_CurrentLevel
	}
}
