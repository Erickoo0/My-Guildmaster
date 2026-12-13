using System;
using System.Collections.Generic;
using UnityEngine;
/// <summary>
/// Visual category used by <see cref="RewardUI"/> to pick a fallback icon when a reward doesn't have its own sprite.
/// </summary>
public enum RewardDisplayCategory
{
	Item,
	Gold,
	Xp,
	Recipe
}

/// <summary>
/// Standardized UI-ready entry displayed by <see cref="RewardSlotUI"/>,
/// </summary>
public struct RewardDisplayEntry
{
	public RewardDisplayCategory Category;
	public string Title;
	public string AmountText;
	public Sprite Icon;
}

/// <summary>
/// Execution context passed into <see cref="Reward.TryApply"/> during a grant batch.
/// </summary>
public class RewardGrantContext
{
	public bool IsSilentLoad;
	public bool SuppressUnlockToasts;
	public List<ItemInstance> OverflowItems { get; } = new List<ItemInstance>();
}

/// <summary>
/// Polymorphic base class for all rewards.
/// Used by Quests, Research nodes, NPC Dialogue Actions, and Dungeon RewardBundle.
/// </summary>
[Serializable]
public abstract class Reward
{
	/// <summary>
	/// RewardBundle safe to reapply on Research save load without duplicating consumables
	/// </summary>
	public virtual bool IsReapplicableOnLoad => false;

	/// <summary>
	/// True when this reward should appear as a visible slot in <see cref="RewardUI"/>
	/// </summary>
	public virtual bool ShowInUI => true;

	/// <summary>
	/// Applies this reward's gameplay effect and outputs a display entry if successful
	/// </summary>
	public abstract bool TryApply(RewardGrantContext context, out RewardDisplayEntry displayEntry);
}
