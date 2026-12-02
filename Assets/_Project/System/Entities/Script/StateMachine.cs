using UnityEngine;
/// <summary>
/// Drives the active State lifecycle (Enter, HandleInput, Update, PhysicsUpdate, Exit)
/// for any entity controlled by a ControllerBase.
/// </summary>
public class StateMachine : MonoBehaviour
{
	public State CurrentState { get; private set; }
	public State PreviousState { get; private set; }

	/// <summary>
	/// Initializes the state machine with its starting state without calling Exit on a previous state.
	/// </summary>
	public void SetupState(State startingState)
	{
		if (startingState == null) return;

		CurrentState = startingState;
		CurrentState.Enter();
	}

	/// <summary>
	/// Exits the current state (if any) and enters the new target state.
	/// </summary>
	public void ChangeState(State newState)
	{
		if (newState == null) return;

		CurrentState?.Exit();
		CurrentState = newState;
		CurrentState.Enter();
	}

	/// <summary>
	/// Runs per-frame input and update ticks on the currently active state.
	/// </summary>
	public void UpdateState()
	{
		if (CurrentState == null) return;

		CurrentState.HandleInput();
		CurrentState.Update();
	}

	/// <summary>
	/// Runs fixed-timestep physics updates on the currently active state.
	/// </summary>
	public void FixedUpdateState()
	{
		if (CurrentState == null) return;

		CurrentState.PhysicsUpdate();
	}

	/// <summary>
	/// Records the previously active state for states that need history tracking.
	/// </summary>
	public void SetPreviousState(State previousState)
	{
		PreviousState = previousState;
	}
}
