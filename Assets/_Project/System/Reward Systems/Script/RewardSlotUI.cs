using TMPro;
using UnityEngine;
using UnityEngine.UI;
/// <summary>
/// Displays a single reward entry inside <see cref="RewardUI"/> (icon, title, and quantity/label).
/// </summary>
public class RewardSlotUI : MonoBehaviour
{
	[Header("References")]
	[SerializeField] private Image _iconImage;
	[SerializeField] private TextMeshProUGUI _titleText;
	[SerializeField] private TextMeshProUGUI _amountText;

	public void Setup(RewardDisplayEntry entry, Sprite fallbackIcon)
	{
		if (_iconImage != null)
		{
			Sprite resolvedIcon = entry.Icon != null ? entry.Icon : fallbackIcon;
			_iconImage.sprite = resolvedIcon;
			_iconImage.enabled = resolvedIcon != null;
		}

		if (_titleText != null)
			_titleText.text = entry.Title;

		if (_amountText != null)
		{
			bool hasAmount = !string.IsNullOrWhiteSpace(entry.AmountText);
			_amountText.gameObject.SetActive(hasAmount);
			_amountText.text = hasAmount ? entry.AmountText : string.Empty;
		}
	}
}
