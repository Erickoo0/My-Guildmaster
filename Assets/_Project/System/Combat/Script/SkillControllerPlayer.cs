using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
/// <summary>
/// Manages the player's equipped skill slots, input hold tracking, and skill activation checks.
/// </summary>
public class SkillControllerPlayer : SkillControllerBase
{
	[Header("Player Skill Loadout")]
	[Tooltip("Slot 0: M1, Slot 1: Q, Slot 2: E, Slot 3: R, Slot 4: F")]
	[SerializeReference, SubclassSelector] private List<PlayerSkillStateBase> _skillSlots = new List<PlayerSkillStateBase>(5);

	private ControllerPlayer _controllerPlayer;
	private bool[] _isSkillKeyHeld;

	public IReadOnlyList<PlayerSkillStateBase> SkillSlots => _skillSlots;

	#region LIFECYCLE

	protected override void Awake()
	{
		base.Awake();
		_controllerPlayer = GetComponent<ControllerPlayer>();
		_isSkillKeyHeld = new bool[Mathf.Max(5, _skillSlots?.Count ?? 0)];
	}

	private void Start()
	{
		if (_controllerPlayer == null || _skillSlots == null) return;

		foreach (PlayerSkillStateBase skillState in _skillSlots)
			skillState?.Setup(_controllerPlayer, _controllerPlayer.StateMachine);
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
		// 1. Validate slot bounds and controller references
		if (_skillSlots == null || skillKeyIndex < 0 || skillKeyIndex >= _skillSlots.Count || _skillSlots[skillKeyIndex] == null)
			return;

		// Always clear key-held state on release so entering placement mode cannot leave a slot stuck
		if (context.canceled)
		{
			if (skillKeyIndex < _isSkillKeyHeld.Length)
				_isSkillKeyHeld[skillKeyIndex] = false;
			return;
		}

		// 2. Block skill activation while in prop placement mode
		if (PlacementManager.Instance != null && PlacementManager.Instance.IsPlacementMode)
			return;

		// 3. Track held input state and only trigger casts on performed callbacks
		if ((context.started || context.performed) && skillKeyIndex < _isSkillKeyHeld.Length)
			_isSkillKeyHeld[skillKeyIndex] = true;

		if (!context.performed) return;

		// 4. Resolve the intended skill and guard against uninitialized references
		PlayerSkillStateBase intendedPlayerSkill = _skillSlots[skillKeyIndex];
		if (intendedPlayerSkill.SkillDataInstance == null || _controllerPlayer?.StateMachine == null)
			return;

		// 5. Block casting while dashing or already executing a skill
		if (_controllerPlayer.StateMachine.CurrentState == _controllerPlayer.DashState ||
			_controllerPlayer.StateMachine.CurrentState is PlayerSkillStateBase)
			return;

		// 6. Check skill cooldown and mana cost
		if (IsSkillOnCooldown(intendedPlayerSkill.SkillDataInstance.ID, intendedPlayerSkill.SkillDataInstance.Cooldown))
			return;

		Mana entityMana = _controllerPlayer.StatProvider?.EntityMana;
		if (entityMana == null || !entityMana.HasEnoughMp(intendedPlayerSkill.MpCost))
			return;

		// 7. Transition into the skill state
		intendedPlayerSkill.CurrentSlotIndex = skillKeyIndex;
		_controllerPlayer.StateMachine.ChangeState(intendedPlayerSkill);
	}

	/// <summary>
	/// Returns true while the input bound to the given skill slot index is held down.
	/// </summary>
	public bool IsSkillKeyHeld(int skillKeyIndex)
	{
		if (_isSkillKeyHeld == null || skillKeyIndex < 0 || skillKeyIndex >= _isSkillKeyHeld.Length)
			return false;

		return _isSkillKeyHeld[skillKeyIndex];
	}

	#endregion
}
