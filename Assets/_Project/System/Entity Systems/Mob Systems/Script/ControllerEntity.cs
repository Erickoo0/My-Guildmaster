using Pathfinding;
using System.Collections.Generic;
using UnityEngine;
/// <summary>
/// Behavioral aggro classification for AI entities.
/// </summary>
public enum MobType
{
	Passive,
	Neutral,
	Aggressive
}

/// <summary>
/// Central AI controller for non-player combat entities (mobs).
/// Manages target acquisition/loss, alert indicator timing, pathfinding references,
/// and state machine transitions.
/// </summary>
public class ControllerEntity : ControllerBase
{
	private const float AlertedDuration = 1f;
	private const int GizmoCircleSegments = 32;

	[Header("References")]
	[HideInInspector] public SkillControllerEntity SkillController;
	[HideInInspector] public Rigidbody2D _rigidBody2D;
	[HideInInspector] public AILerp AILerp;

	[Header("Movement Settings")]
	[field: SerializeField] public float WanderRadius { get; private set; } = 5f;

	[Header("Mob Type")]
	[field: SerializeField] public MobType mobType { get; private set; } = MobType.Aggressive;

	[Header("Targeting Settings")]
	[field: SerializeField] public List<string> TargetableList { get; private set; }
	[field: SerializeField] public float TargetRange { get; private set; } = 6f;
	[field: SerializeField] public float TargetLostRange { get; set; } = 10f;
	[HideInInspector] public Transform CurrentTarget;

	[Header("Alert Settings")]
	[SerializeField] private GameObject _alertIcon;

	[Header("States")]
	[SerializeReference, SubclassSelector] public EntitySpawnStateBase SpawnState;
	[SerializeReference, SubclassSelector] public EntityIdleStateBase IdleState;
	[SerializeReference, SubclassSelector] public EntityWanderStateBase WanderState;
	[SerializeReference, SubclassSelector] public EntityChaseStateBase ChaseState;
	[SerializeReference, SubclassSelector] public EntityKiteStateBase KiteState;

	private readonly Collider2D[] _targetingResults = new Collider2D[10]; // Pre-allocated buffer for non-alloc overlap queries
	private float _alertedTimer;
	private ContactFilter2D _targetingFilter;

	public IStatProvider StatProvider { get; private set; }
	public Vector2 SpawnPosition { get; private set; }

	#region TARGETING

	/// <summary>
	/// Returns true if <see cref="CurrentTarget"/> is assigned and within the specified distance.
	/// </summary>
	public bool IsTargetInRange(float range) =>
		CurrentTarget != null && Vector2.Distance(transform.position, CurrentTarget.transform.position) <= range;

	#endregion

	#region LIFECYCLE

	protected override void Awake()
	{
		base.Awake();

		// 1. Cache core component references
		SkillController = GetComponent<SkillControllerEntity>();
		StatProvider = GetComponent<IStatProvider>();
		_rigidBody2D = GetComponent<Rigidbody2D>();
		_targetingFilter = ContactFilter2D.noFilter;

		// 2. Disable AILerp movement by default so active states explicitly control pathfinding
		AILerp = GetComponent<AILerp>();
		if (AILerp != null)
		{
			AILerp.canMove = false;
			AILerp.updateRotation = false;
		}

		// 3. Bind each configured state to this controller and state machine
		SpawnState?.Setup(this, StateMachine);
		IdleState?.Setup(this, StateMachine);
		WanderState?.Setup(this, StateMachine);
		ChaseState?.Setup(this, StateMachine);
		KiteState?.Setup(this, StateMachine);

		// 4. Record spawn anchor and enter the initial spawn state
		SpawnPosition = transform.position;
		StateMachine.SetupState(SpawnState);
	}

	protected override void Update()
	{
		if (PauseManager.IsGamePaused) return;

		base.Update();

		if (ChaseState == null) return;

		// 1. Scan for or validate targets once the entity finishes spawning
		if (StateMachine.CurrentState != SpawnState)
			UpdateTargeting();

		// 2. Tick down and hide the alert icon when its display duration expires
		if (_alertedTimer > 0f)
			_alertedTimer -= Time.deltaTime;
		else if (_alertIcon != null)
			_alertIcon.SetActive(false);
	}

#if UNITY_EDITOR
	private void OnDrawGizmosSelected()
	{
		// 1. Draw target acquisition range
		Gizmos.color = Color.yellow;
		DrawGizmoCircle(transform.position, TargetRange);

		// 2. Draw target leash/lost range
		Gizmos.color = Color.red;
		DrawGizmoCircle(transform.position, TargetLostRange);

		// 3. Draw wander radius around spawn anchor (skipped before Awake caches SpawnPosition)
		if (SpawnPosition != Vector2.zero)
		{
			Gizmos.color = Color.green;
			DrawGizmoCircle(SpawnPosition, WanderRadius);
		}
	}
#endif

	#endregion

	#region PRIVATE_HELPERS

	private void UpdateTargeting()
	{
		if (CurrentTarget == null)
			FindTarget();
		else if (!IsTargetInRange(TargetLostRange))
			CurrentTarget = null;
	}

	private void FindTarget()
	{
		if (TargetableList == null) return;

		// 1. Query all colliders within detection range
		int hitCount = Physics2D.OverlapCircle(transform.position, TargetRange, _targetingFilter, _targetingResults);

		// 2. Lock onto the first collider matching an ID in TargetableList
		for (int i = 0; i < hitCount; i++)
		{
			Collider2D hit = _targetingResults[i];
			if (!hit.TryGetComponent(out ITargetable targetInterface)) continue;
			if (!TargetableList.Contains(targetInterface.GetTargetID())) continue;

			CurrentTarget = hit.transform;

			// 3. Trigger the alert icon indicator if configured
			_alertedTimer = AlertedDuration;
			if (_alertIcon != null)
				_alertIcon.SetActive(true);

			return;
		}
	}

#if UNITY_EDITOR
	private void DrawGizmoCircle(Vector2 center, float radius)
	{
		float angle = 0f;
		Vector2 lastPoint = center + new Vector2(Mathf.Cos(0f)*radius, Mathf.Sin(0f)*radius);

		for (int i = 1; i <= GizmoCircleSegments; i++)
		{
			angle += (2f*Mathf.PI)/GizmoCircleSegments;
			Vector2 nextPoint = center + new Vector2(Mathf.Cos(angle)*radius, Mathf.Sin(angle)*radius);
			Gizmos.DrawLine(lastPoint, nextPoint);
			lastPoint = nextPoint;
		}
	}
#endif

	#endregion
}
