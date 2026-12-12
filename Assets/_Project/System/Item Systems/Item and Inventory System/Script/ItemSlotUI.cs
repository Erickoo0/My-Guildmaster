using TMPro;
using UnityEngine;
using UnityEngine.UI;
/// <summary>
/// Displays a single inventory or container slot's icon, name, and stack count.
/// </summary>
public class ItemSlotUI : MonoBehaviour, IItemSlotUI, ITooltipTarget
{
	[Header("UI References")]
	[SerializeField] private Image _itemIcon;
	[SerializeField] private TextMeshProUGUI _itemName;
	[SerializeField] private TextMeshProUGUI _itemStack;

	private bool _isBeingDragged;

	#region UNITY_LIFECYCLE

	private void Update()
	{
		if (_itemIcon == null || _isBeingDragged)
			return;

		ItemInstance currentItem = itemInstance;
		if (currentItem?.DataSo == null || !currentItem.DataSo.IsAnimated)
			return;

		_itemIcon.sprite = GlobalHelper.GetAnimatedSprite(currentItem.DataSo);
	}

	#endregion

	public int SlotIndex { get; private set; }
	public IItemStorage ItemStorage { get; private set; }
	public ItemInstance itemInstance => ItemStorage?.GetItem(SlotIndex);
	public bool HasTooltipData => itemInstance?.DataSo != null;
	public string TooltipTitle => itemInstance?.DataSo != null ? itemInstance.DataSo.ItemName : string.Empty;
	public string TooltipDescription => itemInstance?.DataSo != null ? itemInstance.DataSo.ItemDescription : string.Empty;

	#region PUBLIC_API

	/// <summary>
	/// Initializes this slot with its backing storage container and slot Index.
	/// </summary>
	public void Setup(IItemStorage storage, int index)
	{
		ItemStorage = storage;
		SlotIndex = index;
		RefreshSlotUI();
	}

	/// <summary>
	/// Updates the slot's icon, name, and stack count to match its current item and drag state.
	/// </summary>
	public void RefreshSlotUI()
	{
		ItemInstance item = itemInstance;
		bool hasItem = item?.DataSo != null;
		bool shouldShow = hasItem && !_isBeingDragged;

		if (_itemName != null)
			_itemName.text = shouldShow ? item.DataSo.ItemName : string.Empty;

		if (_itemStack != null)
			_itemStack.text = shouldShow ? item.stackSize.ToString() : string.Empty;

		if (_itemIcon != null)
		{
			_itemIcon.sprite = shouldShow ? item.DataSo.PrimaryIcon : null;
			_itemIcon.enabled = shouldShow && _itemIcon.sprite != null;
		}
	}

	/// <summary>
	/// Toggles drag-state hiding for this slot and refreshes its visuals.
	/// </summary>
	public void SetDraggingState(bool isDragging)
	{
		_isBeingDragged = isDragging;
		RefreshSlotUI();
	}

	#endregion
}
