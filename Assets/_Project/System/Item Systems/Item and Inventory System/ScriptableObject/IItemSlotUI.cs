/// <summary>
/// Contract for a UI slot bound to an Index within an <see cref="IItemStorage"/>.
/// </summary>
public interface IItemSlotUI
{
	/// <summary>
	/// Storage container this slot represents.
	/// </summary>
	IItemStorage ItemStorage { get; }

	/// <summary>
	/// Item currently stored in this slot.
	/// </summary>
	ItemInstance itemInstance { get; }

	/// <summary>
	/// Slot Index within <see cref="ItemStorage"/>.
	/// </summary>
	int SlotIndex { get; }

	/// <summary>
	/// Binds this UI slot to <paramref name="storage"/> at <paramref name="index"/> and refreshes its visuals.
	/// </summary>
	void Setup(IItemStorage storage, int index);

	/// <summary>
	/// Refreshes the displayed icon, name, and stack count for this slot.
	/// </summary>
	void RefreshSlotUI();

	/// <summary>
	/// Toggles drag-state visuals while the item in this slot is being dragged.
	/// </summary>
	void SetDraggingState(bool isDragging);
}
