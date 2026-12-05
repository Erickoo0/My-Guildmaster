using UnityEngine;
/// <summary>
/// Binds a Mana component to a ProgressBar UI display.
/// </summary>
public class ManaUI : MonoBehaviour
{
	[Header("References")]
	[Tooltip("If blank, default to parent object")]
	[SerializeField] private Mana mpComponent;

	[Header("Settings")]
	[SerializeField] private bool showText;

	[Header("UI")]
	[SerializeField] private ProgressBar progressBarRef;

	#region EVENT_HANDLERS

	private void HandleMpUpdated() => UpdateMpUI();

	#endregion

	#region HELPERS

	private void UpdateMpUI()
	{
		if (mpComponent == null || progressBarRef == null) return;

		string label = showText ? $"MP: {mpComponent.MpCurrent:F0}/{mpComponent.MpMax:F0}" : string.Empty;
		progressBarRef.SetValues(mpComponent.MpCurrent, mpComponent.MpMax, label);
	}

	#endregion

	#region LIFECYCLE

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

		mpComponent.OnMpUpdated += HandleMpUpdated;
		UpdateMpUI();
	}

	private void OnDisable()
	{
		if (mpComponent != null)
			mpComponent.OnMpUpdated -= HandleMpUpdated;
	}

	#endregion
}
