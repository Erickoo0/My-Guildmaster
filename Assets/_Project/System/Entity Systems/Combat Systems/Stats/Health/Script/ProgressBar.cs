using TMPro;
using UnityEngine;
using UnityEngine.UI;
/// <summary>
/// Reusable UI progress bar controlling a filled Image and an optional TMP text label.
/// </summary>
public class ProgressBar : MonoBehaviour
{
	[Header("References")]
	[SerializeField] private Image barFill;
	[Tooltip("Optional secondary Filled Image layered over barFill (e.g., cyan Shield bar on HP bars). Leave empty on Mana/Cast/XP bars.")]
	[SerializeField] private Image overlayFill;
	[SerializeField] private TextMeshProUGUI barText;

	public Image BarFill => barFill;
	public Image OverlayFill => overlayFill;
	public TextMeshProUGUI BarText => barText;

	/// <summary>
	/// Updates the fill ratio (safely handling max &lt;= 0) and optional label text.
	/// </summary>
	public void SetValues(float current, float max, string label = "")
	{
		if (barFill != null)
			barFill.fillAmount = max > 0f ? Mathf.Clamp01(current / max) : 0f;

		if (barText != null)
			barText.text = label;
	}

	/// <summary>
	/// Updates the optional overlay bar (e.g., ShieldCurrent / HpMax) and automatically hides it when empty.
	/// </summary>
	public void SetOverlayValues(float current, float max)
	{
		if (overlayFill == null)
			return;

		bool hasOverlay = current > 0f && max > 0f;
		overlayFill.enabled = hasOverlay;

		if (hasOverlay)
			overlayFill.fillAmount = Mathf.Clamp01(current / max);
	}
}
