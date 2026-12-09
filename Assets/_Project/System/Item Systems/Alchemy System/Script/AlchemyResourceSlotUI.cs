using TMPro;
using UnityEngine;
using UnityEngine.UI;
/// <summary>
/// Displays a single required ingredient slot in the alchemy station menu and supplies hover tooltip data.
/// </summary>
public class AlchemyResourceSlotUI : MonoBehaviour, ITooltipTarget
{
	[Header("References")]
	[SerializeField] private Image _icon;
	[SerializeField] private TextMeshProUGUI _name;
	[SerializeField] private TextMeshProUGUI _amount;

	public ItemDataSo ResourceData { get; private set; }
	public bool HasTooltipData => ResourceData != null;
	public string TooltipTitle => ResourceData != null ? ResourceData.ItemName : string.Empty;
	public string TooltipDescription => ResourceData != null ? ResourceData.ItemDescription : string.Empty;

	/// <summary>
	/// Populates the required ingredient's icon, name, and owned/required count.
	/// </summary>
	public void Setup(ItemDataSo itemData, int requiredAmount, int currentAmount)
	{
		ResourceData = itemData;
		if (itemData == null)
			return;

		// 1. Apply the ingredient icon and display name
		if (_icon != null)
			_icon.sprite = itemData.PrimaryIcon;

		if (_name != null)
		{
			_name.text = itemData.ItemName;
			// Force TextMeshPro to calculate the updated text bounds before rebuilding layout
			_name.ForceMeshUpdate();
		}

		// 2. Format the owned versus required count with availability color coding
		if (_amount != null)
		{
			string colorTag = currentAmount >= requiredAmount ? "<color=#ffffff>" : "<color=#ff4444>";
			_amount.text = $"{colorTag}{currentAmount} / {requiredAmount}</color>";
		}

		// 3. Rebuild layout immediately so dynamic text bounds take effect
		if (TryGetComponent(out RectTransform rectTransform))
			LayoutRebuilder.ForceRebuildLayoutImmediate(rectTransform);
	}
}
