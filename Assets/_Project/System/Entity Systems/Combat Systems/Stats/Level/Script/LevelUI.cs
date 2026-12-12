using TMPro;
using UnityEngine;
/// <summary>
/// Binds a Level component to an experience ProgressBar and optional level/EXP text labels.
/// </summary>
public class LevelUI : MonoBehaviour
{
	[Header("References")]
	[Tooltip("If blank, default to parent object")]
	[SerializeField] private Level lvlTarget;
	[SerializeField] private GameObject levelBarPrefab;

	[Header("Settings")]
	[SerializeField] private Vector3 offset = new Vector3(-1f, 1f, 0f);
	[SerializeField] private bool showLvlText;
	[SerializeField] private bool showExpText;

	[Header("UI")]
	[SerializeField] private ProgressBar progressBarRef;
	[SerializeField] private TextMeshProUGUI lvlText;
	[SerializeField] private TextMeshProUGUI expText;

	#region EVENT_HANDLERS

	private void HandleLevelOrExpUpdated() => UpdateLvlUI();

	#endregion

	#region HELPERS

	private void UpdateLvlUI()
	{
		if (lvlTarget == null) return;

		// 1. Update level text
		if (lvlText != null)
			lvlText.text = showLvlText ? $"Level: {lvlTarget.LvlCurrent}" : string.Empty;

		// 2. Build EXP label and bar values (display a full bar at max level instead of dividing by 0)
		bool isMaxLevel = lvlTarget.LvlCurrent >= lvlTarget.LvlMax;
		string expLabel = showExpText
			? (isMaxLevel ? "Exp: MAX" : $"Exp: {lvlTarget.ExpCurrent}/{lvlTarget.ExpToNextLvl}")
			: string.Empty;

		if (progressBarRef != null)
		{
			if (isMaxLevel)
				progressBarRef.SetValues(1f, 1f, expLabel);
			else
				progressBarRef.SetValues(lvlTarget.ExpCurrent, lvlTarget.ExpToNextLvl, expLabel);
		}

		if (expText != null)
			expText.text = expLabel;
	}

	#endregion

	#region LIFECYCLE

	private void Awake()
	{
		if (lvlTarget == null) lvlTarget = GetComponentInParent<Level>();
	}

	private void OnEnable()
	{
		if (lvlTarget == null)
		{
			Debug.LogWarning("[LevelUI] Level target is null.", this);
			return;
		}

		lvlTarget.OnLevelUpdated += HandleLevelOrExpUpdated;
		lvlTarget.OnExperienceGained += HandleLevelOrExpUpdated;
		UpdateLvlUI();
	}

	private void OnDisable()
	{
		if (lvlTarget == null) return;

		lvlTarget.OnLevelUpdated -= HandleLevelOrExpUpdated;
		lvlTarget.OnExperienceGained -= HandleLevelOrExpUpdated;
	}

	#endregion
}
