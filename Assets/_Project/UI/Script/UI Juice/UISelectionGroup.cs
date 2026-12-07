using UnityEngine;
/// <summary>
/// Coordinates exclusive selection across child <see cref="UIFeedbackHighlight"/> components.
/// Place on the slot container GameObject.
/// </summary>
public class UISelectionGroup : MonoBehaviour
{
	private UIFeedbackHighlight _currentlySelectedSlot;

	public UIFeedbackHighlight CurrentlySelectedSlot => _currentlySelectedSlot;

	#region PUBLIC_API

	/// <summary>
	/// Sets a slot as selected and highlights it.
	/// </summary>
	public void SelectSlot(UIFeedbackHighlight targetSlot, bool instant = false)
	{
		// 1. Clear selection if the requested slot is null
		if (targetSlot == null)
		{
			ClearSelection(instant);
			return;
		}

		// 2. Keep the slot highlighted if it is already selected
		if (_currentlySelectedSlot == targetSlot)
		{
			if (instant)
				_currentlySelectedSlot.SetSelected(true, true);
			return;
		}

		// 3. Unhighlight the previously selected slot
		if (_currentlySelectedSlot != null)
			_currentlySelectedSlot.SetSelected(false, instant);

		// 4. Highlight the newly selected slot
		_currentlySelectedSlot = targetSlot;
		_currentlySelectedSlot.SetSelected(true, instant);
	}

	/// <summary>
	/// Unhighlights the currently selected slot and clears the selection.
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
	/// Clears the cached reference when the currently selected slot is destroyed.
	/// </summary>
	public void NotifySlotDestroyed(UIFeedbackHighlight targetSlot)
	{
		if (_currentlySelectedSlot == targetSlot)
			_currentlySelectedSlot = null;
	}

	#endregion
}
