using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;
/// <summary>
/// Central player controller that routes input events, tracks world mouse Position,
/// caches core player component references, and manages player state machine transitions,
/// and supports scripted cutscene control via <see cref="PlayerCutsceneState"/>.
/// </summary>
public class ControllerPlayer : ControllerBase
{
	[Header("References")]
	[HideInInspector] public SkillControllerPlayer SkillController;
	public SpriteRenderer PlayerSpriteRenderer;
	public Collider2D PlayerCollider;

	[Header("Movement Settings")]
	[Tooltip("Duration of a dash in FixedUpdate physics ticks.")]
	public float DefaultDashTime = 10f;
	[HideInInspector] public bool DashInput;

	[Header("States")]
	[SerializeReference, SubclassSelector] public State<ControllerPlayer> IdleState;
	[SerializeReference, SubclassSelector] public State<ControllerPlayer> MoveState;
	[SerializeReference, SubclassSelector] public State<ControllerPlayer> DashState;
	[SerializeReference, SubclassSelector] public State<ControllerPlayer> SitState;

	private bool _canMove = true;
	private Camera _mainCam;
	private PlayerCutsceneState _playerCutsceneState;
	private Vector2 _rawInput;
	private Vector2 _rawMousePosition;

	public IStatProvider StatProvider { get; private set; }
	public CinemachineImpulseSource CinemachineImpulseSource { get; private set; }
	public Vector2 MovementInput { get; private set; }
	public Vector3 WorldMousePosition { get; private set; }

	#region UNITY_LIFECYCLE

	protected override void Awake()
	{
		base.Awake();

		// 1. Cache core player references
		SkillController = GetComponent<SkillControllerPlayer>();
		StatProvider = GetComponent<IStatProvider>();
		_mainCam = Camera.main;
		CinemachineImpulseSource = GetComponent<CinemachineImpulseSource>();

		// 2. Bind each configured state to this controller and state machine
		IdleState?.Setup(this, StateMachine);
		MoveState?.Setup(this, StateMachine);
		DashState?.Setup(this, StateMachine);
		SitState?.Setup(this, StateMachine);

		// 3. Initialize dedicated runtime cutscene state
		_playerCutsceneState = new PlayerCutsceneState();
		_playerCutsceneState.Setup(this, StateMachine);
	}

	private void OnEnable() => EventBus.OnPlayerMovementToggleRequested += SetCanMove;

	protected virtual void Start()
	{
		StateMachine.SetupState(IdleState);
	}

	protected override void Update()
	{
		if (PauseManager.IsGamePaused) return;

		base.Update();

		if (_mainCam != null)
		{
			// 1. Project the screen-space cursor onto the 2D gameplay plane (Z = 0)
			float distanceToPlane = Mathf.Abs(_mainCam.transform.position.z);
			Vector3 mouseScreenPos = new Vector3(_rawMousePosition.x, _rawMousePosition.y, distanceToPlane);
			Vector3 worldPos = _mainCam.ScreenToWorldPoint(mouseScreenPos);

			// 2. Lock Z to 0 for 2D top-down aiming
			WorldMousePosition = new Vector3(worldPos.x, worldPos.y, 0f);
		}
	}

	private void OnDisable() => EventBus.OnPlayerMovementToggleRequested -= SetCanMove;

	#endregion

	#region MOVEMENT_CONTROL

	/// <summary>
	/// Locks or unlocks player movement, clearing active movement/dash inputs when locked
	/// and restoring any currently held movement keys when unlocked.
	/// </summary>
	public void SetCanMove(bool canMove)
	{
		_canMove = canMove;

		// 1. Halt active movement and clear buffered inputs when locking movement
		if (!_canMove)
		{
			MovementInput = Vector2.zero;
			EntityMover?.SetMoveDirection(Vector2.zero);
			DashInput = false;
		} else
		{
			// 2. Restore any directional keys still held by the player
			MovementInput = _rawInput;
		}
	}

	/// <summary>
	/// Enters <see cref="PlayerCutsceneState"/> and locks player input so cutscenes
	/// can control walk or animation.
	/// </summary>
	public void EnterCutsceneMode()
	{
		SetCanMove(false);

		if (_playerCutsceneState != null && StateMachine != null)
			StateMachine.ChangeState(_playerCutsceneState);
	}

	/// <summary>
	/// Exits <see cref="PlayerCutsceneState"/> back to <see cref="IdleState"/> and restores movement controls.
	/// </summary>
	public void ExitCutsceneMode()
	{
		if (IdleState != null && StateMachine != null)
			StateMachine.ChangeState(IdleState);

		SetCanMove(true);
	}

	/// <summary>
	/// Drives player movement and walk animation directly during an active cutscene.
	/// </summary>
	public void SetCutsceneMoveDirection(Vector2 direction)
	{
		EntityMover?.SetMoveDirection(direction);
		EntityAnimator?.SetMoveAnimation(direction);
	}

	#endregion

	#region INPUT_ROUTING

	/// <summary>
	/// Records raw directional movement input and forwards it while movement is unlocked.
	/// </summary>
	public void OnMove(InputAction.CallbackContext context)
	{
		// 1. Always track raw input so held keys resume seamlessly when movement unlocks
		_rawInput = context.ReadValue<Vector2>();

		// 2. Apply movement input only while the player is allowed to move
		if (_canMove)
			MovementInput = _rawInput;
	}

	/// <summary>
	/// Queues a dash request when the dash input is performed while movement is unlocked.
	/// </summary>
	public void OnDash(InputAction.CallbackContext context)
	{
		if (_canMove && context.performed)
			DashInput = true;
	}

	/// <summary>
	/// Stores the latest screen-space pointer coordinates for world-space aiming.
	/// </summary>
	public void OnPoint(InputAction.CallbackContext context)
	{
		_rawMousePosition = context.ReadValue<Vector2>();
	}

	public void OnAttackM1(InputAction.CallbackContext context) => SkillController?.TryTriggerSkill(0, context);
	public void OnAttackQ(InputAction.CallbackContext context) => SkillController?.TryTriggerSkill(1, context);
	public void OnAttackE(InputAction.CallbackContext context) => SkillController?.TryTriggerSkill(2, context);
	public void OnAttackR(InputAction.CallbackContext context) => SkillController?.TryTriggerSkill(3, context);
	public void OnAttackF(InputAction.CallbackContext context) => SkillController?.TryTriggerSkill(4, context);

	#endregion
}
