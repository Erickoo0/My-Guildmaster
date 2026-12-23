using System.Collections.Generic;
using UnityEngine;
/// <summary>
/// Manages an AI entity's combat skill loadout and weighted random skill selection.
/// </summary>
public class SkillControllerEntity : SkillControllerBase
{
	[Header("Entity Skill Loadout")]
	[SerializeReference, SubclassSelector] private List<EntitySkillStateBase> _skillStatesList = new List<EntitySkillStateBase>();

	private readonly List<EntitySkillStateBase> _validStatesBuffer = new List<EntitySkillStateBase>();
	private ControllerEntity _controllerEntity;

	public IReadOnlyList<EntitySkillStateBase> SkillStatesList => _skillStatesList;

	#region PUBLIC_API

	/// <summary>
	/// Selects a weighted random skill state whose cooldown and RequirementsList are satisfied, or null if none are ready.
	/// </summary>
	public EntitySkillStateBase GetRandomSkillState()
	{
		if (_skillStatesList == null || _skillStatesList.Count == 0) return null;

		float totalWeight = 0f;
		_validStatesBuffer.Clear();

		// 1. Gather all eligible skill states and sum their weights
		foreach (EntitySkillStateBase skillState in _skillStatesList)
		{
			if (skillState == null || skillState.SelectionWeight <= 0f || skillState.SkillDataInstance == null)
				continue;

			if (IsSkillOnCooldown(skillState.SkillDataInstance.ID, skillState.SkillDataInstance.Cooldown))
				continue;

			if (skillState.CheckRequirementsMet(gameObject))
			{
				_validStatesBuffer.Add(skillState);
				totalWeight += skillState.SelectionWeight;
			}
		}

		if (_validStatesBuffer.Count == 0) return null;

		// 2. Roll a weighted random Value across the eligible skills
		float randomValue = Random.Range(0f, totalWeight);
		float currentWeight = 0f;

		// 3. Return the winning skill state
		foreach (EntitySkillStateBase state in _validStatesBuffer)
		{
			currentWeight += state.SelectionWeight;
			if (randomValue <= currentWeight)
				return state;
		}

		return _validStatesBuffer[_validStatesBuffer.Count - 1];
	}

	/// <summary>
	/// Finds the range bounds of the off-cooldown and able skill whose <see cref="RequirementTargetRange"/> is closest to
	/// <paramref name="currentDistance"/>, and reports whether that skill is currently blocked by line of sight.
	/// </summary>
	public bool TryGetClosestReadySkillRange(
		float currentDistance,
		out float desiredMinRange,
		out float desiredMaxRange,
		out bool requiresLineOfSightPursuit
	)
	{
		desiredMinRange = 0f;
		desiredMaxRange = 0f;
		requiresLineOfSightPursuit = false;

		if (_skillStatesList == null || _skillStatesList.Count == 0)
			return false;

		bool foundReadySkill = false;
		float smallestDistanceGap = float.MaxValue;

		// 1. Inspect every off-cooldown and able skill that has a target range requirement
		foreach (EntitySkillStateBase skillState in _skillStatesList)
		{
			// Skip invalid skills
			if (skillState == null || skillState.SelectionWeight <= 0f || skillState.SkillDataInstance == null)
				continue;

			// Skip skills on cooldown
			if (IsSkillOnCooldown(skillState.SkillDataInstance.ID, skillState.SkillDataInstance.Cooldown))
				continue;

			// 2. Extract RequirementTargetRange and verify any other requirements pass
			List<Requirement> requirements = skillState.SkillDataInstance.RequirementsList;
			if (requirements == null || requirements.Count == 0)
				continue;

			RequirementTargetRange requirementTargetRange = null;
			bool otherRequirementsMet = true;

			foreach (Requirement requirement in requirements)
			{
				if (requirement == null)
					continue;

				if (requirement is RequirementTargetRange targetRange)
				{
					requirementTargetRange = targetRange;
					continue;
				}

				if (!requirement.IsMet(gameObject))
				{
					otherRequirementsMet = false;
					break;
				}
			}

			if (!otherRequirementsMet || requirementTargetRange == null)
				continue;

			// 3. Measure how far the mob currently is outside this skill's [minimumRange, maximumRange] window
			float distanceGap = currentDistance < requirementTargetRange.minimumRange
				? requirementTargetRange.minimumRange - currentDistance
				: (currentDistance > requirementTargetRange.maximumRange ? currentDistance - requirementTargetRange.maximumRange : 0f);

			if (distanceGap < smallestDistanceGap)
			{
				smallestDistanceGap = distanceGap;
				desiredMinRange = requirementTargetRange.minimumRange;
				desiredMaxRange = requirementTargetRange.maximumRange;
				requiresLineOfSightPursuit = requirementTargetRange.requireLineOfSight
					&& _controllerEntity != null
					&& !requirementTargetRange.HasLineOfSight(_controllerEntity);
				foundReadySkill = true;
			}
		}

		return foundReadySkill;
	}

	/// <summary>
	/// Applies a short temporary cooldown across all equipped skills to stagger opening attacks when aggroing.
	/// </summary>
	public void ApplyOpeningAttackDelay(float delayDuration)
	{
		if (delayDuration <= 0f || _skillStatesList == null)
			return;

		foreach (EntitySkillStateBase skillState in _skillStatesList)
		{
			if (skillState?.SkillDataInstance != null)
				TriggerSkillCooldownOverride(skillState.SkillDataInstance.ID, delayDuration);
		}
	}

	#endregion

	#region LIFECYCLE

	protected override void Awake()
	{
		base.Awake();
		_controllerEntity = GetComponent<ControllerEntity>();
	}

	private void Start()
	{
		if (_controllerEntity == null || _skillStatesList == null) return;

		// Set up skill states in Start so ControllerEntity.Awake has already created the StateMachine
		foreach (EntitySkillStateBase skillState in _skillStatesList)
			skillState?.Setup(_controllerEntity, _controllerEntity.StateMachine);
	}

	private void OnDestroy()
	{
		if (_skillStatesList == null) return;

		foreach (EntitySkillStateBase skillState in _skillStatesList)
			skillState?.OnDestroy();
	}

	#endregion
}
