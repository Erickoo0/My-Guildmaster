using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
/// <summary>
/// Manages the player's equipped skill slots, input hold tracking, M1 hold-to-auto-cast,
/// short skill input buffering, and skill activation checks.
/// </summary>
public class SkillControllerPlayer : SkillControllerBase
{
	private const int PrimaryAttackSlotIndex = 0;

	[Header("Player Skill Loadout")]
	[Tooltip("Slot 0: M1, Slot 1: Q, Slot 2: E, Slot 3: R, Slot 4: F")]
	[SerializeReference, SubclassSelector] private List<PlayerSkillStateBase> _skillSlots = new List<PlayerSkillStateBase>(5);

	[Header("Input Buffer Settings")]
	[SerializeField, Min(0f)] private float _skillInputBufferTime = 0.15f;

	private readonly List<RaycastResult> _uiRaycastResults = new List<RaycastResult>();
	private float _bufferedSkillExpiry = -1f;
	private int _bufferedSkillKeyIndex = -1;
	private ControllerPlayer _controllerPlayer;
	private bool[] _isSkillKeyHeld;
	private PointerEventData _uiPointerEventData;

	public IReadOnlyList<PlayerSkillStateBase> SkillSlots => _skillSlots;

	#region UNITY_LIFECYCLE

	protected override void Awake()
	{
		base.Awake();
		_controllerPlayer = GetComponent<ControllerPlayer>();
		_isSkillKeyHeld = new bool[Mathf.Max(5, _skillSlots?.Count ?? 0)];
	}

	private void OnEnable()
	{
		PauseManager.OnPauseStateChanged += HandlePauseStateChanged;
	}

	private void Start()
	{
		if (_controllerPlayer == null || _skillSlots == null) return;

		foreach (PlayerSkillStateBase skillState in _skillSlots)
			skillState?.Setup(_controllerPlayer, _controllerPlayer.StateMachine);
	}

	private void Update()
	{
		if (PauseManager.IsGamePaused || _controllerPlayer == null)
			return;

		if (!CanBeginSkillNow())
			return;

		// 1. Prioritize any buffered skill input that has not expired
		if (_bufferedSkillKeyIndex >= 0)
		{
			if (PauseManager.GameplayTime < _bufferedSkillExpiry)
			{
				int slotToCast = _bufferedSkillKeyIndex;
				ClearBufferedSkill();

				if (TryEnterSkillState(slotToCast))
					return;
			} else
			{
				ClearBufferedSkill();
			}
		}

		// 2. Auto repeat primary M1 attack while the key is held down
		if (IsSkillKeyHeld(PrimaryAttackSlotIndex))
			TryEnterSkillState(PrimaryAttackSlotIndex);
	}

	private void OnDisable()
	{
		PauseManager.OnPauseStateChanged -= HandlePauseStateChanged;
		ClearHeldAndBufferedInputs();
	}

	private void OnDestroy()
	{
		if (_skillSlots == null) return;

		foreach (PlayerSkillStateBase skillState in _skillSlots)
			skillState?.OnDestroy();
	}

	#endregion

	#region PUBLIC_API

	/// <summary>
	/// Updates key hold tracking and enters the requested skill state if placement mode, state, cooldown, and mana checks pass.
	/// </summary>
	public void TryTriggerSkill(int skillKeyIndex, InputAction.CallbackContext context)
	{
		// 1. Always process key release first so releasing over UI, while paused, or in menus cannot stick held state
		if (context.canceled)
		{
			if (_isSkillKeyHeld != null && skillKeyIndex >= 0 && skillKeyIndex < _isSkillKeyHeld.Length)
				_isSkillKeyHeld[skillKeyIndex] = false;

			if (_bufferedSkillKeyIndex == skillKeyIndex)
				ClearBufferedSkill();

			return;
		}

		// 2. Validate slot bounds and assigned skill state
		if (_skillSlots == null || skillKeyIndex < 0 || skillKeyIndex >= _skillSlots.Count || _skillSlots[skillKeyIndex] == null)
			return;

		// 3. Block new skill presses while paused, in placement mode, or when player controls are locked
		if (PauseManager.IsGamePaused)
			return;

		if (PlacementManager.Instance != null && PlacementManager.Instance.IsPlacementMode)
			return;

		if (_controllerPlayer == null || !_controllerPlayer.CanMove)
			return;

		// 4. Ignore M1 clicks that land on HUD or UI elements so clicking buttons never fires the primary skill
		if (skillKeyIndex == PrimaryAttackSlotIndex && IsPointerOverUI())
			return;

		// 5. Track held input state and only trigger/buffer casts on performed callbacks
		if ((context.started || context.performed) && skillKeyIndex < _isSkillKeyHeld.Length)
			_isSkillKeyHeld[skillKeyIndex] = true;

		if (!context.performed) return;

		// 6. Buffer the input if the player is currently mid-dash, mid-cast, or mid-knockback
		if (!CanBeginSkillNow())
		{
			if (_skillInputBufferTime > 0f)
			{
				_bufferedSkillKeyIndex = skillKeyIndex;
				_bufferedSkillExpiry = PauseManager.GameplayTime + _skillInputBufferTime;
			}
			return;
		}

		// 7. Otherwise, attempt to enter the skill state
		TryEnterSkillState(skillKeyIndex);
	}

	/// <summary>
	/// Returns true while the input bound to the given skill slot Index is held down.
	/// </summary>
	public bool IsSkillKeyHeld(int skillKeyIndex)
	{
		if (_isSkillKeyHeld == null || skillKeyIndex < 0 || skillKeyIndex >= _isSkillKeyHeld.Length)
			return false;

		return _isSkillKeyHeld[skillKeyIndex];
	}

	/// <summary>
	/// Clears all held key states and buffered inputs.
	/// Called when locking player controls or opening menus.
	/// </summary>
	public void ClearHeldAndBufferedInputs()
	{
		if (_isSkillKeyHeld != null)
			for (int i = 0; i < _isSkillKeyHeld.Length; i++)
				_isSkillKeyHeld[i] = false;

		ClearBufferedSkill();
	}

	#endregion

	#region HELPERS

	private void HandlePauseStateChanged(bool isPaused)
	{
		if (isPaused)
			ClearHeldAndBufferedInputs();
	}

	private bool IsPointerOverUI()
	{
		if (EventSystem.current == null || Pointer.current == null)
			return false;

		// Use EventSystem.RaycastAll directly to avoid InputSystem's IsPointerOverGameObject() callback warning
		_uiPointerEventData ??= new PointerEventData(EventSystem.current);
		_uiPointerEventData.position = Pointer.current.position.ReadValue();

		_uiRaycastResults.Clear();
		EventSystem.current.RaycastAll(_uiPointerEventData, _uiRaycastResults);
		return _uiRaycastResults.Count > 0;
	}

	// Returns true when the player is idle/moving, able to move, not in placement mode, and not knocked back.
	private bool CanBeginSkillNow()
	{
		if (_controllerPlayer == null || !_controllerPlayer.CanMove)
			return false;

		if (PlacementManager.Instance != null && PlacementManager.Instance.IsPlacementMode)
			return false;

		if (_controllerPlayer.EntityMover != null && _controllerPlayer.EntityMover.IsKnockedBack)
			return false;

		State currentState = _controllerPlayer.StateMachine?.CurrentState;
		return currentState == _controllerPlayer.IdleState || currentState == _controllerPlayer.MoveState;
	}

	// Verifies cooldown and MP, then transitions to Skill State
	private bool TryEnterSkillState(int skillKeyIndex)
	{
		if (_skillSlots == null || skillKeyIndex < 0 || skillKeyIndex >= _skillSlots.Count)
			return false;

		PlayerSkillStateBase intendedPlayerSkill = _skillSlots[skillKeyIndex];
		if (intendedPlayerSkill == null || intendedPlayerSkill.SkillDataInstance == null || _controllerPlayer?.StateMachine == null)
			return false;

		// 1. Check skill cooldown and mana cost
		if (IsSkillOnCooldown(intendedPlayerSkill.SkillDataInstance.ID, intendedPlayerSkill.SkillDataInstance.Cooldown))
			return false;

		Mana entityMana = _controllerPlayer.StatProvider?.EntityMana;
		if (entityMana == null || !entityMana.HasEnoughMp(intendedPlayerSkill.MpCost))
			return false;

		intendedPlayerSkill.CurrentSlotIndex = skillKeyIndex;
		_controllerPlayer.StateMachine.ChangeState(intendedPlayerSkill);
		return true;
	}

	private void ClearBufferedSkill()
	{
		_bufferedSkillKeyIndex = -1;
		_bufferedSkillExpiry = -1f;
	}

	#endregion
}
