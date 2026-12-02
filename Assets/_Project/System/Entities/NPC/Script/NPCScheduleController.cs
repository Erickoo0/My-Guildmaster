using System;
using UnityEngine;
public class NPCScheduleController : MonoBehaviour
{
	private int _lastCheckedHour = -1;
	private NPCController _npcController;
	public State CurrentScheduledState { get; private set; }

	private void Awake()
	{
		_npcController = GetComponent<NPCController>();
	}

	private void Start()
	{
		// Immediately sync runtime-spawned NPCs to the active world hour if not already scheduled
		if (CurrentScheduledState == null && WorldTime.HasInitializedTime)
			EvaluateCurrentSchedule();
	}

	private void OnEnable() => EventBus.OnWorldTimeChanged += HandleTimeChanged;

	private void OnDisable() => EventBus.OnWorldTimeChanged -= HandleTimeChanged;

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
		// Check if the hour has changed
		if (time.Hours != _lastCheckedHour)
		{
			_lastCheckedHour = time.Hours;
			EvaluateSchedule(time.Hours);
		}
	}

	private void EvaluateSchedule(int currentHour)
	{
		State nextState;

		if (currentHour >= 23 || currentHour < 6)
		{
			nextState = _npcController.SleepState; // 11 PM - 5:59 AM
		} else if (currentHour >= 8 && currentHour < 17)
		{
			nextState = _npcController.WorkState; // 8 AM - 4:59 PM
		} else if (currentHour >= 17 && currentHour < 21)
		{
			nextState = _npcController.HobbyState; // 5 PM - 8:59 PM
		} else
		{
			// This covers 6 AM - 8 AM AND 9 PM - 11 PM
			nextState = _npcController.HomeState;
		}

		CurrentScheduledState = nextState;

		// State Change Logic 
		// If the NPC is not in override state, change the state
		if (!_npcController.IsOverrideState)
		{
			if (_npcController.StateMachine.CurrentState != nextState)
			{
				_npcController.StateMachine.ChangeState(nextState);
			}
		}
	}
}
