using System;
/// <summary>
/// Base class for all states managed by a StateMachine.
/// Defines lifecycle hooks executed by the active StateMachine.
/// </summary>
[Serializable]
public abstract class State
{
	protected StateMachine stateMachine;

	public virtual void Enter()
	{}

	public virtual void Update()
	{}

	public virtual void PhysicsUpdate()
	{}

	public virtual void HandleInput()
	{}

	public virtual void Exit()
	{}
}

/// <summary>
/// Generic base state bound to a specific ControllerBase subclass (e.g., ControllerPlayer, ControllerEntity, NPCController).
/// </summary>
[Serializable]
public abstract class State<T> : State where T : ControllerBase
{
	protected T controller;

	/// <summary>
	/// Binds this state instance to its owning controller and StateMachine.
	/// </summary>
	public virtual void Setup(T controller, StateMachine stateMachine)
	{
		this.controller = controller;
		this.stateMachine = stateMachine;
	}
}
