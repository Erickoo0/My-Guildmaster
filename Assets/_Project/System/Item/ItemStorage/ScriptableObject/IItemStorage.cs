using System;
using UnityEngine;
/// <summary>
/// Contract for slot-based item storage containers (player inventory, chests, crafting/alchemy slots).
/// </summary>
public interface IItemStorage
{
	int StorageCapacity { get; }

	bool CanDropToWorld { get; }

	event Action<int> OnSlotUpdated;

	/// <summary>
	/// Returns the <see cref="ItemInstance"/> stored at <paramref name="index"/>, or null if empty or out of bounds.
	/// </summary>
	ItemInstance GetItem(int index);

	/// <summary>
	/// Assigns <paramref name="item"/> to the slot at <paramref name="index"/> and notifies slot listeners.
	/// </summary>
	void SetItem(int index, ItemInstance item);

	/// <summary>
	/// Swaps the items stored at <paramref name="indexA"/> and <paramref name="indexB"/>.
	/// </summary>
	void SwapItems(int indexA, int indexB);

	/// <summary>
	/// Notifies listeners to refresh the slot at <paramref name="index"/>.
	/// </summary>
	void RefreshSlot(int index);

	/// <summary>
	/// Drops the item at <paramref name="index"/> into the world at <paramref name="spawnPosition"/>.
	/// </summary>
	void DropItems(int index, Vector3 spawnPosition);
}
