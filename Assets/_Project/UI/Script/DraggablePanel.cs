using UnityEngine;
using UnityEngine.EventSystems;
/// <summary>
/// Allows a UI panel (or its parent panel under UIManager) to be dragged around within its parent bounds.
/// </summary>
public class DraggablePanel : MonoBehaviour, IBeginDragHandler, IDragHandler
{
	private Canvas _canvas;
	private RectTransform _panelToMove;

	#region LIFECYCLE

	private void Awake()
	{
		_canvas = GetComponentInParent<Canvas>();
		FindPanel();
	}

	#endregion

	#region PUBLIC_API

	/// <summary>
	/// Brings the dragged panel to the front of its sibling hierarchy when dragging starts.
	/// </summary>
	public void OnBeginDrag(PointerEventData eventData)
	{
		if (_panelToMove != null)
			_panelToMove.SetAsLastSibling();
	}

	/// <summary>
	/// Moves the dragged panel by the pointer delta and clamps it within its parent bounds.
	/// </summary>
	public void OnDrag(PointerEventData eventData)
	{
		if (_panelToMove == null || _canvas == null || _canvas.scaleFactor <= 0f)
			return;

		// 1. Apply resolution-independent pointer movement
		_panelToMove.anchoredPosition += eventData.delta/_canvas.scaleFactor;

		// 2. Keep the dragged panel within its parent RectTransform bounds so it cannot be lost off-screen
		ClampToParentBounds();
	}

	#endregion

	#region HELPERS

	private void FindPanel()
	{
		// 1. Find the UIManager in parent hierarchy
		UIManager manager = GetComponentInParent<UIManager>();

		if (manager == null || transform == manager.transform)
		{
			if (manager == null)
				Debug.LogWarning("DraggablePanel: No UIManager found in parents! Defaulting to self.");

			_panelToMove = GetComponent<RectTransform>();
			return;
		}

		// 2. Climb up from this transform until the direct child of UIManager is reached
		Transform current = transform;
		while (current.parent != null && current.parent.gameObject != manager.gameObject)
		{
			current = current.parent;
		}

		// 3. Cache the main panel RectTransform to move during drag events
		_panelToMove = current.GetComponent<RectTransform>();
	}

	private void ClampToParentBounds()
	{
		RectTransform parentRect = _panelToMove.parent as RectTransform;
		if (parentRect == null)
			return;

		Rect parentBounds = parentRect.rect;
		Rect panelBounds = _panelToMove.rect;
		Vector3 scale = _panelToMove.localScale;

		float minX = parentBounds.xMin - panelBounds.xMin*scale.x;
		float maxX = parentBounds.xMax - panelBounds.xMax*scale.x;
		float minY = parentBounds.yMin - panelBounds.yMin*scale.y;
		float maxY = parentBounds.yMax - panelBounds.yMax*scale.y;

		Vector3 pos = _panelToMove.localPosition;
		if (minX <= maxX)
			pos.x = Mathf.Clamp(pos.x, minX, maxX);
		if (minY <= maxY)
			pos.y = Mathf.Clamp(pos.y, minY, maxY);

		_panelToMove.localPosition = pos;
	}

	#endregion
}
