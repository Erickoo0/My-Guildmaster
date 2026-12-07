using UnityEngine;
/// <summary>
/// Cordinates exclusive selection across child <see cref"UiFeedbackHighlight"/> components.
/// Place on the slot container game object.
/// </summary>
public class UISelectionGroup : MonoBehaviour
{
	private UIFeedbackHighlight _currentlySelectedSlot;

	public UIFeedbackHighlight CurrentlySelectedSlot => _currentlySelectedSlot;

	/// <summary>
	/// Sets a slot as selected, and highlight it.
	/// </summary>
	public void SelectSlot(UIFeedbackHighlight targetSlot, bool instant = false)
	{
		// 1. Clear invalid targetSlots.
		if (targetSlot == null)
		{
			ClearSelection(instant);
			return;
		}

		// 2. If clicking on an already selected slot, keep it highlighted
		if (_currentlySelectedSlot == targetSlot)
		{
			if (instant)
				_currentlySelectedSlot.SetSelected(true, true);
			return;
		}

		// 3. Unhighlight the previously selected slots
		if (_currentlySelectedSlot != null)
		{
			_currentlySelectedSlot.SetSelected(false, instant);
		}

		// 4. Highlight selected slot
		_currentlySelectedSlot = targetSlot;
		_currentlySelectedSlot.SetSelected(true, instant);
	}

	/// <summary>
	/// Unhighlights selected slot and then unselect it.
	/// </summary>
	public void ClearSelection(bool instant = false)
	{
		if (_currentlySelectedSlot != null)
		{
			_currentlySelectedSlot.SetSelected(false, instant);
			_currentlySelectedSlot = null;
		}
	}

	/// <summary>
	/// Unselects current selected slot.
	/// </summary>
	public void NotifySlotDestroyed(UIFeedbackHighlight targetSlot)
	{
		if (_currentlySelectedSlot == targetSlot)
			_currentlySelectedSlot = null;
	}
}
