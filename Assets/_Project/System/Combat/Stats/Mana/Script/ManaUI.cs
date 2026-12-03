using UnityEngine;
/// <summary>
/// Binds a Mana component to a ProgressBar UI display.
/// </summary>
public class ManaUI : MonoBehaviour
{
	[Header("UI")]
	[Tooltip("If blank, default to parent object")]
	[SerializeField] private Mana mpComponent;
	[SerializeField] private ProgressBar progressBarRef;
	[SerializeField] private bool showText;

	private void Awake()
	{
		if (mpComponent == null) mpComponent = GetComponentInParent<Mana>();
	}

	private void OnEnable()
	{
		if (mpComponent == null)
		{
			Debug.LogWarning("[ManaUI] Mana target is null.", this);
			return;
		}

		mpComponent.OnMpUpdated += UpdateMpUI;
		UpdateMpUI();
	}

	private void OnDisable()
	{
		if (mpComponent != null)
			mpComponent.OnMpUpdated -= UpdateMpUI;
	}

	private void UpdateMpUI()
	{
		if (mpComponent == null || progressBarRef == null) return;

		string label = showText ? $"MP: {mpComponent.MpCurrent:F0}/{mpComponent.MpMax:F0}" : string.Empty;
		progressBarRef.SetValues(mpComponent.MpCurrent, mpComponent.MpMax, label);
	}
}
