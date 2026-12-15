using UnityEngine;
using UnityEngine.EventSystems;
/// <summary>
/// Clears EventSystem keyboard selection when the pointer hovers over a dialogue option button
/// so keyboard selection and mouse hover are never highlighted at the same time.
/// </summary>
public class DialogueOptionHoverHandler : MonoBehaviour, IPointerEnterHandler
{
	public void OnPointerEnter(PointerEventData eventData)
	{
		if (EventSystem.current != null && EventSystem.current.currentSelectedGameObject != null)
			EventSystem.current.SetSelectedGameObject(null);
	}
}
