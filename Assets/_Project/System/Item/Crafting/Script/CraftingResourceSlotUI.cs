using TMPro;
using UnityEngine;
using UnityEngine.UI;
/// <summary>
/// Displays a single required crafting resource slot in the crafting menu and supplies hover tooltip data.
/// </summary>
public class CraftingResourceSlotUI : MonoBehaviour, ITooltipTarget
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

		if (_icon != null)
			_icon.sprite = itemData.PrimaryIcon;

		if (_name != null)
			_name.text = itemData.ItemName;

		if (_amount != null)
		{
			string colorTag = currentAmount >= requiredAmount ? "<color=#ffffff>" : "<color=#ff4444>";
			_amount.text = $"{colorTag}{currentAmount} / {requiredAmount}</color>";
		}
	}
}
