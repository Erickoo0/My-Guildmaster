using TMPro;
using UnityEngine;
/// <summary>
/// Binds a Health component to a screen-space or spawned world-space ProgressBar and optional text label.
/// </summary>
public class HealthUI : MonoBehaviour
{
	[Header("References")]
	[Tooltip("If blank, default to parent object")]
	[SerializeField] private Health hpComponent;
	[SerializeField] private GameObject healthBarPrefab;

	[Header("Settings")]
	[SerializeField] private Vector3 offset = new Vector3(0f, 2f, 0f);
	[SerializeField] private bool showText;

	[Header("UI")]
	[SerializeField] private ProgressBar progressBarRef;
	[SerializeField] private TextMeshProUGUI hpText;

	private SpriteRenderer _spriteRenderer;

	#region EVENT_HANDLERS

	private void HandleHpUpdated() => UpdateHpUI();

	#endregion

	#region LIFECYCLE

	private void Awake()
	{
		// 1. Resolve sprite renderer for world-space health bar anchoring
		_spriteRenderer = GetComponentInChildren<SpriteRenderer>();
		if (_spriteRenderer == null) _spriteRenderer = GetComponent<SpriteRenderer>();

		// 2. Fallback to local or parent Health component if none was assigned
		if (hpComponent == null) hpComponent = GetComponentInParent<Health>();
		if (hpComponent == null) hpComponent = GetComponent<Health>();

		// 3. Instantiate world-space health bar prefab if no UI bar reference is assigned
		if (progressBarRef == null && healthBarPrefab != null)
			SpawnHealthBar();
	}

	private void OnEnable()
	{
		if (hpComponent == null)
		{
			Debug.LogWarning("[HealthUI] Health target is null.", this);
			return;
		}

		hpComponent.OnHpUpdated += HandleHpUpdated;
		hpComponent.OnShieldUpdated += HandleHpUpdated;
		UpdateHpUI();
	}

	private void OnDisable()
	{
		if (hpComponent != null)
		{
			hpComponent.OnHpUpdated -= HandleHpUpdated;
			hpComponent.OnShieldUpdated -= HandleHpUpdated;
		}
	}

	#endregion

	#region HELPERS

	private void SpawnHealthBar()
	{
		Transform parentTransform = _spriteRenderer != null ? _spriteRenderer.transform : transform;
		GameObject healthBarInstance = Instantiate(healthBarPrefab, parentTransform);
		healthBarInstance.transform.localPosition = offset;

		progressBarRef = healthBarInstance.GetComponent<ProgressBar>();
		if (progressBarRef == null)
			Debug.LogWarning($"[HealthUI] Health bar prefab '{healthBarPrefab.name}' is missing a ProgressBar component.", this);
	}

	private void UpdateHpUI()
	{
		if (hpComponent == null) return;

		string label = string.Empty;
		if (showText)
		{
			string shieldSuffix = hpComponent.ShieldCurrent > 0f ? $" (+{hpComponent.ShieldCurrent:F0})" : string.Empty;
			label = $"HP: {hpComponent.HpCurrent:F0}/{hpComponent.HpMax:F0}{shieldSuffix}";
		}

		if (progressBarRef != null)
		{
			progressBarRef.SetValues(hpComponent.HpCurrent, hpComponent.HpMax, label);
			progressBarRef.SetOverlayValues(hpComponent.ShieldCurrent, hpComponent.HpMax);
		}

		if (hpText != null)
			hpText.text = label;
	}

	#endregion
}
