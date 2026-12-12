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
	[SerializeField] private TextMeshProUGUI barText;

	public Image BarFill => barFill;
	public TextMeshProUGUI BarText => barText;

	/// <summary>
	/// Updates the fill ratio (safely handling max &lt;= 0) and optional label text.
	/// </summary>
	public void SetValues(float current, float max, string label = "")
	{
		if (barFill != null)
			barFill.fillAmount = max > 0f ? Mathf.Clamp01(current/max) : 0f;

		if (barText != null)
			barText.text = label;
	}
}
