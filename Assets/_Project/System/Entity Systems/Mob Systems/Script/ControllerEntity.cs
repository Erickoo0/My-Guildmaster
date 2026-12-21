using Pathfinding;
using System.Collections.Generic;
using UnityEngine;
/// <summary>
/// Behavioral aggro classification for AI entities.
/// Passive: never aggros; flees when damaged.
/// Neutral: peaceful until damaged, then aggros onto attacker.
/// Aggressive: aggros on sight within TargetRadius or when damaged from afar.
/// </summary>
public enum MobType
{
	Passive,
	Neutral,
	Aggressive
}

/// <summary>
/// Central AI controller for non-player combat entities (mobs).
/// Manages target acquisition/loss, MobType aggro rules,  alert indicator timing, pathfinding,
/// and state machine transitions.
/// </summary>
public class ControllerEntity : ControllerBase
{
	private const float ALERTED_DURATION = 1f;
	private const int GIZMO_CIRCLE_SEGMENTS = 32;

	[Header("References")]
	[HideInInspector] public SkillControllerEntity SkillController;
	[HideInInspector] public Rigidbody2D Rigidbody2D;
	[HideInInspector] public AILerp AILerp;

	[Header("Mob Type")]
	[field: SerializeField] public MobType MobType { get; private set; } = MobType.Aggressive;

	[Header("Movement Settings")]
	[field: SerializeField] public float WanderRadius { get; private set; } = 5f;

	[Header("Targeting Settings")]
	[field: SerializeField] public List<string> TargetableList { get; private set; }
	[field: SerializeField] public float TargetRadius { get; private set; } = 6f;
	[field: SerializeField] public float TargetLostRadius { get; set; } = 12f;
	[Tooltip("Grace period a mob retains aggro/flee after being provoked outside TargetLostRadius")]
	[SerializeField, Min(0f)] private float _provokedGraceDuration = 5f;
	[HideInInspector] public Transform CurrentTarget;
	[SerializeField] private LayerMask _targetLayerMask;

	[Header("Alert Settings")]
	[SerializeField] private GameObject _alertIcon;

	[Header("Combat Pacing")]
	[Tooltip("Randomized delay applied across skills when first aggroing so groups don't attack on the exact same frame.")]
	[SerializeField, Min(0f)] private float _initialAggroAttackDelayMin = 0.2f;
	[SerializeField, Min(0f)] private float _initialAggroAttackDelayMax = 0.75f;

	[Header("States")]
	[SerializeReference, SubclassSelector] public EntitySpawnStateBase SpawnState;
	[SerializeReference, SubclassSelector] public EntityIdleStateBase IdleState;
	[SerializeReference, SubclassSelector] public EntityWanderStateBase WanderState;
	[SerializeReference, SubclassSelector] public EntityChaseStateBase ChaseState;
	[SerializeReference, SubclassSelector] public EntityKiteStateBase KiteState;
	[SerializeReference, SubclassSelector] public EntityActionStateBase FleeState;
	private readonly Collider2D[] _targetingResults = new Collider2D[16];
	private float _alertedTimer;

	private HurtBox _hurtBox;
	private float _provokedGraceTimer;
	private ContactFilter2D _targetingFilter;

	public IStatProvider StatProvider { get; private set; }
	public HurtBox HurtBox => _hurtBox;
	public Vector2 SpawnPosition { get; private set; }

	#region EVENT_HANDLERS

	/// <summary>
	/// Reacts to incoming damage so Neutral/Aggressive mobs aggro onto attackers outside of target radius,
	/// and passive mobs flee from attacker.
	/// </summary>
	/// <param name="damageData"></param>
	private void HandleDamaged(DamageData damageData)
	{
		// 1. Ignore self-damage or hits without an attacker transform
		if (damageData.Source == null || damageData.Source == gameObject)
			return;

		// 2. Ignore damage-aggro during initial spawn in sequence
		if (StateMachine.CurrentState == SpawnState)
			return;

		// 3. Acquire the attacker and grant provoke grace period so long-range attacks 
		// dont instantly drop aggro
		bool hadTarget = CurrentTarget != null;
		CurrentTarget = damageData.Source.transform;
		_provokedGraceTimer = _provokedGraceDuration;

		if (!hadTarget)
		{
			ShowAlertIcon();
			if (MobType != MobType.Passive)
				ApplyOpeningAttackStagger();
		}

		// 4. Passive mobs immediately enter FleeState when struck
		if (MobType == MobType.Passive && FleeState != null && StateMachine.CurrentState != FleeState)
			StateMachine.ChangeState(FleeState);
	}

	#endregion

	#region UNITY_LIFECYCLE

	protected override void Awake()
	{
		base.Awake();

		// 1. Cache core component references
		SkillController = GetComponent<SkillControllerEntity>();
		StatProvider = GetComponent<IStatProvider>();
		Rigidbody2D = GetComponent<Rigidbody2D>();
		_hurtBox = GetComponent<HurtBox>();

		// 2. Configure layer-filtered, non-trigger ContactFilter2D so other mobs/triggers cannot crowd out the player
		_targetingFilter = new ContactFilter2D
		{
			useTriggers = false,
			useLayerMask = _targetLayerMask.value != 0,
			layerMask = _targetLayerMask
		};

		// 3. Disable AILerp movement by default so active states explicitly control pathfinding
		AILerp = GetComponent<AILerp>();
		if (AILerp != null)
		{
			AILerp.canMove = false;
			AILerp.updateRotation = false;
		}

		// 4. Bind each configured state to this controller and state machine
		SpawnState?.Setup(this, StateMachine);
		IdleState?.Setup(this, StateMachine);
		WanderState?.Setup(this, StateMachine);
		ChaseState?.Setup(this, StateMachine);
		KiteState?.Setup(this, StateMachine);
		FleeState?.Setup(this, StateMachine);

		// 5. Record spawn anchor and enter the initial spawn state
		SpawnPosition = transform.position;
		StateMachine.SetupState(SpawnState);
	}

	private void OnEnable()
	{
		if (_hurtBox != null)
			_hurtBox.OnDamaged += HandleDamaged;
	}

	protected override void Update()
	{
		if (PauseManager.IsGamePaused) return;

		base.Update();

		// 1. Tick provoked leash grace timer
		if (_provokedGraceTimer > 0f)
			_provokedGraceTimer -= Time.deltaTime;

		// 2. Scan for or validate targets once the entity finishes spawning
		if (StateMachine.CurrentState != SpawnState)
			UpdateTargeting();

		// 3. Tick down and hide the alert icon when its display duration expires
		if (_alertedTimer > 0f)
			_alertedTimer -= Time.deltaTime;
		else if (_alertIcon != null)
			_alertIcon.SetActive(false);
	}

	private void OnDisable()
	{
		if (_hurtBox != null)
			_hurtBox.OnDamaged -= HandleDamaged;
	}

#if UNITY_EDITOR
	private void OnDrawGizmosSelected()
	{
		// 1. Draw target acquisition range
		Gizmos.color = Color.yellow;
		DrawGizmoCircle(transform.position, TargetRadius);

		// 2. Draw target leash/lost range
		Gizmos.color = Color.red;
		DrawGizmoCircle(transform.position, TargetLostRadius);

		// 3. Draw wander radius around spawn anchor (skipped before Awake caches SpawnPosition)
		if (SpawnPosition != Vector2.zero)
		{
			Gizmos.color = Color.green;
			DrawGizmoCircle(SpawnPosition, WanderRadius);
		}
	}
#endif

	#endregion

	#region TARGETING

	/// <summary>
	/// Returns true if <see cref="CurrentTarget"/> is assigned and within the specified distance.
	/// </summary>
	public bool IsTargetInRange(float range) =>
		IsTargetValid(CurrentTarget) && Vector2.Distance(transform.position, CurrentTarget.position) <= range;

	/// <summary>
	/// Returns the state this mob should enter when engaging a valid target.
	/// Flee for passive, chase for others.
	/// </summary>
	public State<ControllerEntity> GetEngageState()
	{
		if (MobType == MobType.Passive)
			return FleeState != null ? (State<ControllerEntity>)FleeState : IdleState;

		return ChaseState != null ? (State<ControllerEntity>)ChaseState : IdleState;
	}

	/// <summary>
	/// Returns appropriate state after finishing an attack or action with needing an Idle state stutter.
	/// </summary>
	public State<ControllerEntity> GetPostActionState()
	{
		if (IsTargetValid(CurrentTarget))
			return GetEngageState();

		return IdleState;
	}

	#endregion

	#region PRIVATE_HELPERS

	/// <summary>
	/// Maintains CurrentTarget each frame: clears dead/disabled targets, lets only Aggressive mobs
	/// scan on sight, and drops out-of-range targets once any provoked grace window expires.
	/// </summary>
	private void UpdateTargeting()
	{
		// 1. Clear target if destroyed, disabled, or dead
		if (CurrentTarget != null && !IsTargetValid(CurrentTarget))
		{
			CurrentTarget = null;
			_provokedGraceTimer = 0f;
			return;
		}

		// 2. Only Aggressive mobs should passively scan for targets on sight
		if (CurrentTarget == null)
		{
			if (MobType == MobType.Aggressive && ChaseState != null)
				FindTarget();

			return;
		}

		// 3. Drop target once beyond TargetLostRadius after provoked grace period expires
		if (!IsTargetInRange(TargetLostRadius) && _provokedGraceTimer <= 0f)
			CurrentTarget = null;
	}

	private void FindTarget()
	{
		if (TargetableList == null || TargetableList.Count == 0)
			return;

		// 1. Query all colliders within detection range
		int targetsInRange = Physics2D.OverlapCircle(transform.position, TargetRadius, _targetingFilter, _targetingResults);

		// 2. Lock onto the closest valid collider matching an ID in TargetableList
		Transform closestTarget = null;
		float closestSqrDistance = float.MaxValue;

		for (int i = 0; i < targetsInRange; i++)
		{
			Collider2D target = _targetingResults[i];
			// Ignore self
			if (target == null || target.gameObject == gameObject)
				continue;
			// Ignore non ITargetable's
			if (!target.TryGetComponent(out ITargetable targetInterface))
				continue;
			// Ignore ITargetable's not on TargetableList
			if (!TargetableList.Contains(targetInterface.GetTargetID()))
				continue;
			// Ignore invalid targets
			if (!IsTargetValid(target.transform))
				continue;

			float sqrDistance = ((Vector2)target.transform.position - (Vector2)transform.position).sqrMagnitude;
			if (sqrDistance < closestSqrDistance)
			{
				closestSqrDistance = sqrDistance;
				closestTarget = target.transform;
			}
		}

		if (closestTarget == null)
			return;

		// 3. Assign target, show alert icon, and stagger opening attack timing
		CurrentTarget = closestTarget;
		ShowAlertIcon();
		ApplyOpeningAttackStagger();
	}

	private void ApplyOpeningAttackStagger()
	{
		if (SkillController == null)
			return;

		float minDelay = Mathf.Min(_initialAggroAttackDelayMin, _initialAggroAttackDelayMax);
		float maxDelay = Mathf.Max(_initialAggroAttackDelayMin, _initialAggroAttackDelayMax);
		if (maxDelay <= 0f)
			return;

		float delay = Random.Range(minDelay, maxDelay);
		SkillController.ApplyOpeningAttackDelay(delay);
	}

	private void ShowAlertIcon()
	{
		_alertedTimer = ALERTED_DURATION;
		if (_alertIcon != null)
			_alertIcon.SetActive(true);
	}

	/// Returns true only if the target exists, is active in hierarchy, and is is not dead.
	private static bool IsTargetValid(Transform target)
	{
		if (target == null || !target.gameObject.activeInHierarchy)
			return false;

		if (target.TryGetComponent(out IStatProvider statProvider)
			&& statProvider.EntityHealth != null
			&& statProvider.EntityHealth.IsDead)
			return false;

		return true;
	}

#if UNITY_EDITOR
	private void DrawGizmoCircle(Vector2 center, float radius)
	{
		float angle = 0f;
		Vector2 lastPoint = center + new Vector2(Mathf.Cos(0f)*radius, Mathf.Sin(0f)*radius);

		for (int i = 1; i <= GIZMO_CIRCLE_SEGMENTS; i++)
		{
			angle += (2f*Mathf.PI)/GIZMO_CIRCLE_SEGMENTS;
			Vector2 nextPoint = center + new Vector2(Mathf.Cos(angle)*radius, Mathf.Sin(angle)*radius);
			Gizmos.DrawLine(lastPoint, nextPoint);
			lastPoint = nextPoint;
		}
	}
#endif

	#endregion
}
