using UnityEngine;
/// <summary>
/// Shared controller base for all state-driven entities (Player, Mobs, NPCs).
/// Caches core movement, animation, and state machine components and ticks the StateMachine while unpaused.
/// </summary>
[RequireComponent(typeof(EntityMover), typeof(StateMachine))]
public abstract class ControllerBase : MonoBehaviour, ITargetable
{
	[Header("ID")]
	[SerializeField] private string entityID;

	public EntityMover EntityMover { get; private set; }
	public EntityAnimator EntityAnimator { get; private set; }
	protected internal StateMachine StateMachine { get; private set; }

	protected virtual void Awake()
	{
		StateMachine = GetComponent<StateMachine>();
		EntityMover = GetComponent<EntityMover>();
		EntityAnimator = GetComponentInChildren<EntityAnimator>();
	}

	protected virtual void Update()
	{
		if (PauseManager.IsGamePaused) return;

		StateMachine.UpdateState();
	}

	protected virtual void FixedUpdate()
	{
		if (PauseManager.IsGamePaused) return;

		StateMachine.FixedUpdateState();
	}

	public string GetTargetID() => entityID;
}
