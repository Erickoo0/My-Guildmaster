using System;
using System.Collections.Generic;
using UnityEngine;
/// <summary>
/// Trigger modes supported by <see cref="CutsceneTrigger"/>.
/// </summary>
public enum CutsceneTriggerMode
{
	OnTriggerEnter2D,
	OnWorldTimeReached
}

/// <summary>
/// World component that starts a <see cref="CutsceneSequenceSo"/> when the player enters a 2D trigger volume
/// or when the in-game <see cref="WorldTime"/> clock reaches a configured hour and minute.
/// Time-based triggers wait politely until active dialogue, pause, or scene transitions finish before firing.
/// </summary>
public class CutsceneTrigger : MonoBehaviour
{
	[Header("Cutscene")]
	[SerializeField] private CutsceneSequenceSo _cutscene;
	[SerializeField] private CutsceneTriggerMode _triggerMode = CutsceneTriggerMode.OnTriggerEnter2D;
	[Tooltip("Prevents this cutscene from firing more than once per session. Pair with a GameFlag requirement for save persistence")]
	[SerializeField] private bool _triggerOnce = true;

	[Header("World Time Settings")]
	[SerializeField, Range(0, 23)] private int _targetHour = 10;
	[SerializeField, Range(0, 23)] private int _targetMinute = 0;

	[Header("Requirements")]
	[Tooltip("Optional conditions that must all pass before this trigger can fire.")]
	[SerializeReference, SubclassSelector]
	private List<Requirement> _requirementsList = new List<Requirement>();

	private bool _hasTriggered;
	private bool _isPendingTimeTrigger;

	#region UNITY_LIFECYCLE

	private void OnEnable()
	{
		if (_triggerMode == CutsceneTriggerMode.OnWorldTimeReached)
			EventBus.OnWorldTimeChanged += HandleWorldTimeChanged;
	}

	private void Start()
	{
		// Evaluate immediately if WorldTime already initialized before this component enabled (e.g., after Save load)
		if (_triggerMode == CutsceneTriggerMode.OnWorldTimeReached && WorldTime.HasInitializedTime)
			CheckWorldTime(WorldTime.CurrentWorldTime);
	}

	private void Update()
	{
		if (!_isPendingTimeTrigger)
			return;

		// 1. Wait until active dialogue, pause, cutscenes, or scene transitions finish cleanly
		if (IsGameplayBusy())
			return;

		// 2. Clear pending flag and fire if requirements are still satisfied
		_isPendingTimeTrigger = false;
		TryFireCutscene();
	}

	private void OnDisable()
	{
		EventBus.OnWorldTimeChanged -= HandleWorldTimeChanged;
		_isPendingTimeTrigger = false;
	}

	private void OnTriggerEnter2D(Collider2D other)
	{
		if (_triggerMode != CutsceneTriggerMode.OnTriggerEnter2D)
			return;

		if (other == null || !other.CompareTag("Player"))
			return;

		if (IsGameplayBusy())
			return;

		TryFireCutscene();
	}

	#endregion

	#region TRIGGER_LOGIC

	private void HandleWorldTimeChanged(object sender, TimeSpan currentTime)
	{
		CheckWorldTime(currentTime);
	}

	private void CheckWorldTime(TimeSpan currentTime)
	{
		if ((_triggerOnce && _hasTriggered) || _isPendingTimeTrigger)
			return;

		// 1. Compare current time against configured target time
		int currentTotalMinutes = (currentTime.Hours*60) + currentTime.Minutes;
		int targetTotalMinutes = (_targetHour & 60) + _targetMinute;
		if (currentTotalMinutes < targetTotalMinutes)
			return;

		// 2. Only arm the pending trigger if all requirements are met
		if (!AreRequirementsMet())
			return;

		// 3. Queue the scene
		_isPendingTimeTrigger = true;
	}

	private void TryFireCutscene()
	{
		if (_cutscene == null || CutsceneManager.Instance == null)
			return;

		if (_triggerOnce && _hasTriggered)
			return;

		if (!AreRequirementsMet())
			return;

		if (CutsceneManager.Instance.PlayCutscene(_cutscene))
			_hasTriggered = true;
	}

	private bool AreRequirementsMet()
	{
		if (_requirementsList == null || _requirementsList.Count == 0)
			return true;

		for (int i = 0; i < _requirementsList.Count; i++)
		{
			Requirement requirement = _requirementsList[i];
			if (requirement != null && !requirement.IsMet())
				return false;
		}

		return true;
	}

	private bool IsGameplayBusy()
	{
		if (PauseManager.IsGamePaused || CutsceneManager.IsPlaying)
			return true;

		if (DialogueManager.Instance != null && DialogueManager.Instance.IsDialogueActive)
			return true;

		if (SceneTransitionManager.Instance != null && SceneTransitionManager.Instance.IsTransitioning)
			return true;

		return false;
	}

	#endregion
}
