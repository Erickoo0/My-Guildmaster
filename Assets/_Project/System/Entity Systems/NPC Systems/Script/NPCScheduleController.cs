using System;
using UnityEngine;
/// <summary>
/// Translates the current world hour into the NPC's scheduled state (Sleep, Work, Hobby, or Home)
/// and transitions the NPC's StateMachine whenever the schedule block changes.
/// </summary>
public class NPCScheduleController : MonoBehaviour
{
	private const int SleepStartHour = 23; // 11:00 PM
	private const int SleepEndHour = 6;    // 6:00 AM
	private const int WorkStartHour = 8;   // 8:00 AM
	private const int WorkEndHour = 17;    // 5:00 PM
	private const int HobbyEndHour = 21;   // 9:00 PM
	private int _lastCheckedHour = -1;

	private NPCController _npcController;

	public State CurrentScheduledState { get; private set; }

	#region UNITY_LIFECYCLE

	private void Awake()
	{
		_npcController = GetComponent<NPCController>();
	}

	private void OnEnable() => EventBus.OnWorldTimeChanged += HandleTimeChanged;

	private void Start()
	{
		// Immediately sync runtime-spawned NPCs to the active world hour if not already scheduled
		if (CurrentScheduledState == null && WorldTime.HasInitializedTime)
			EvaluateCurrentSchedule();
	}

	private void OnDisable() => EventBus.OnWorldTimeChanged -= HandleTimeChanged;

	#endregion

	#region SCHEDULE_EVALUATION

	/// <summary>
	/// Immediately evaluates this NPC's schedule using the current world time.
	/// Prevents runtime-spawned NPCs from waiting until the next in-game minute tick.
	/// </summary>
	public void EvaluateCurrentSchedule()
	{
		if (!WorldTime.HasInitializedTime || _npcController == null)
			return;

		int currentHour = WorldTime.CurrentWorldTime.Hours;
		_lastCheckedHour = currentHour;
		EvaluateSchedule(currentHour);
	}

	private void HandleTimeChanged(object sender, TimeSpan time)
	{
		// Only re-evaluate schedule transitions when the hour rolls over
		if (time.Hours != _lastCheckedHour)
		{
			_lastCheckedHour = time.Hours;
			EvaluateSchedule(time.Hours);
		}
	}

	private void EvaluateSchedule(int currentHour)
	{
		if (_npcController == null)
			return;

		// 1. Resolve which state belongs to the current hour of the day
		State nextState;
		if (currentHour >= SleepStartHour || currentHour < SleepEndHour)
		{
			nextState = _npcController.SleepState; // 11:00 PM - 5:59 AM
		} else if (currentHour >= WorkStartHour && currentHour < WorkEndHour)
		{
			nextState = _npcController.WorkState; // 8:00 AM - 4:59 PM
		} else if (currentHour >= WorkEndHour && currentHour < HobbyEndHour)
		{
			nextState = _npcController.HobbyState; // 5:00 PM - 8:59 PM
		} else
		{
			nextState = _npcController.HomeState; // 6:00 AM - 7:59 AM and 9:00 PM - 10:59 PM
		}

		// 2. Cache the scheduled state so IdleState and ClearOverrideState know where to return
		CurrentScheduledState = nextState;

		// 3. Transition immediately unless an override state currently has control
		if (!_npcController.IsInOverrideState && _npcController.StateMachine.CurrentState != nextState)
		{
			_npcController.StateMachine.ChangeState(nextState);
		}
	}

	#endregion
}
