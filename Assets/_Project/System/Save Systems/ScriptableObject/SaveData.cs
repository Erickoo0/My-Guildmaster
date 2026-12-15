using System;
using System.Collections.Generic;
using UnityEngine;
/// <summary>
/// Holds information of all Saved Data
/// </summary>
[Serializable]
public class SaveData
{
	//----SkillControllerPlayer Variables----
	public Vector3 PlayerPosition;
	public float HpMax;
	public float HpCurrent;
	public float MpMax;
	public float MpCurrent;
	public int LvlCurrent;
	public int ExpCurrent;
	public int GoldCurrent;

	//----Skill Tree Variables----
	public List<SkillTreeLedger> SkillTreeLedgers = new List<SkillTreeLedger>();

	//----Inventory Variables----
	public List<SavedSlot> SavedSlotList = new List<SavedSlot>();
	public int PlayerActiveSlotIndex;

	//----Recipe Variables----
	public List<string> UnlockedCraftingRecipeIDs = new List<string>();
	public List<string> UnlockedAlchemyRecipeIDs = new List<string>();

	//----Research Variables----
	public ResearchLedger SavedResearchLedger;

	//----Location Variables----
	public string LocationCurrent;

	//----Environment Variables----
	public List<SavedPlacedProp> SavedPlacedPropsList = new List<SavedPlacedProp>();
	public List<SavedContainer> SavedContainersList = new List<SavedContainer>();
	public List<string> BrokenContainersIDList = new List<string>();
	public List<SavedAlchemyStation> SavedAlchemyStationsList = new List<SavedAlchemyStation>();

	//----Worker Variables----
	public int StoredSustenanceSurplus;
	public List<SavedWorker> SavedHiredWorkersList = new List<SavedWorker>();
	public List<SavedWorker> SavedRecruitsList = new List<SavedWorker>();

	//----NPC Variables----
	public List<SavedNpc> SavedNpcsList = new List<SavedNpc>();

	//----Quest Variables----
	public List<SavedQuest> SavedQuestsList = new List<SavedQuest>();
	public List<string> CompletedQuestsList = new List<string>();

	//----GameFlagManager Variables----
	public List<SavedFlag> SavedFlagsList = new List<SavedFlag>();
	public List<SavedStat> SavedStatsList = new List<SavedStat>();

	//----WorldTime Variables----
	public long WorldTimeTicks;
	public float WorldTimeMinuteAccumulator;
}

/// <summary>
/// Holds the information of one inventory or container slot.
/// </summary>
[Serializable]
public struct SavedSlot
{
	public int Index; // Slot index within the storage container
	public string ItemID;
	public int ItemStackSize;
}

/// <summary>
/// Holds the serialized progress and completion state of one active quest.
/// </summary>
[Serializable]
public struct SavedQuest
{
	public string QuestID;
	public int[] ObjectiveProgress;
	public bool IsCompleted;
}

/// <summary>
/// Holds one boolean entry from GameFlagManager.
/// </summary>
[Serializable]
public struct SavedFlag
{
	public string FlagID;
	public bool Value;
}

/// <summary>
/// Holds one integer stat entry from GameFlagManager.
/// </summary>
[Serializable]
public struct SavedStat
{
	public string StatID;
	public int Value;
}

/// <summary>
/// Holds the serialized identity, item type, and world Position of a player placed prop.
/// </summary>
[Serializable]
public struct SavedPlacedProp
{
	public string PropInstanceID;
	public string ItemID;
	public Vector3 Position;
}

/// <summary>
/// Holds the serialized container state and stored items.
/// </summary>
[Serializable]
public struct SavedContainer
{
	public string ContainerID;
	public bool IsOpened;
	public List<SavedSlot> StoredItems;
}

/// <summary>
/// Holds the serialized output slot and active brewing state of one AlchemyStationManager.
/// </summary>
[Serializable]
public struct SavedAlchemyStation
{
	public string StationID;
	public string OutputItemID;
	public int OutputItemStackSize;
	public bool IsBrewing;
	public string BrewingItemID;
	public float BrewDuration;
	public float BrewTimer;
}

/// <summary>
/// Holds the serialized identity, stats, upkeep state, and station assignment of one WorkerHired.
/// </summary>
[Serializable]
public struct SavedWorker
{
	public string WorkerID;
	public string WorkerName;
	public string PortraitName;
	public int SkillLevel;
	public int MaintenanceLevel;
	public int HireCost;
	public int Salary;
	public int SustenanceRequiredPerDay;
	public string SpecialtyID;
	public float Morale;
	public float MaxMorale;
	public WorkerStatus Status;
	public bool IsHungry;
	public bool IsUnpaid;
	public string AssignedStationID;
}

/// <summary>
/// Holds identity, world position, and active location id of one scene NPC
/// </summary>
[Serializable]
public struct SavedNpc
{
	public string NpcID;
	public Vector3 Position;
	public string LocationID;
}
