using System.Collections.Generic;
using UnityEngine;
/// <summary>
/// Shared base component for entity and player skill controllers, providing skill databases and cooldown tracking.
/// </summary>
public abstract class SkillControllerBase : MonoBehaviour
{
	[Header("References")]
	[SerializeField] private SkillDataDatabase _skillDatabase;
	[SerializeField] private SkillTreeDatabase _skillTreeDatabase;
	// Tracks temporary cooldown ready timestamps (short interupt recovery without forcing full cooldown)
	private readonly Dictionary<string, float> _cooldownOverrideReadyTimes = new Dictionary<string, float>();

	// Tracks the last cast timestamp of each skill by its ID
	private readonly Dictionary<string, float> _skillCooldowns = new Dictionary<string, float>();

	public FirePoint FirePoint { get; private set; }
	public CastBar CastBar { get; private set; }
	public SkillDataDatabase SkillDatabase => _skillDatabase;
	public SkillTreeDatabase SkillTreeDatabase => _skillTreeDatabase;

	#region UNITY_LIFECYCLE

	protected virtual void Awake()
	{
		FirePoint = GetComponentInChildren<FirePoint>();
		CastBar = GetComponent<CastBar>();
	}

	#endregion

	#region PROTECTED_HELPERS

	/// <summary>
	/// Returns true if the skill is still on cooldown.
	/// </summary>
	protected bool IsSkillOnCooldown(string skillID, float cooldownDuration)
	{
		if (string.IsNullOrEmpty(skillID))
			return false;

		// 1. Check override cooldown before normal cooldown
		if (_cooldownOverrideReadyTimes.TryGetValue(skillID, out float overrideReadyTime)
			&& PauseManager.GameplayTime < overrideReadyTime)
			return true;

		// 2. Check the skills cooldown
		if (cooldownDuration <= 0f)
			return false;

		if (_skillCooldowns.TryGetValue(skillID, out float lastCastTime))
			return PauseManager.GameplayTime < lastCastTime + cooldownDuration;

		return false;
	}

	#endregion

	#region PUBLIC_API

	/// <summary>
	/// Records the current gameplay time as the last cast timestamp for the given skill ID.
	/// </summary>
	public void TriggerSkillCooldown(string skillID)
	{
		if (string.IsNullOrEmpty(skillID))
			return;

		_cooldownOverrideReadyTimes.Remove(skillID);
		_skillCooldowns[skillID] = PauseManager.GameplayTime;
	}

	/// <summary>
	/// Places a skill on a custom temporary cooldown duration
	/// without modifying skill's base cooldown stat.
	/// </summary>
	public void TriggerSkillCooldownOverride(string skillID, float duration)
	{
		if (string.IsNullOrEmpty(skillID) || duration <= 0f)
			return;

		float cooldownFinishedTime = PauseManager.GameplayTime + duration;
		if (_cooldownOverrideReadyTimes.TryGetValue(skillID, out float existingCooldownFinishedTime))
			_cooldownOverrideReadyTimes[skillID] = Mathf.Max(existingCooldownFinishedTime, cooldownFinishedTime);
		else
			_cooldownOverrideReadyTimes[skillID] = cooldownFinishedTime;
	}

	/// <summary>
	/// Returns a normalized Value (0.0 to 1.0) representing remaining cooldown progress.
	/// </summary>
	public float GetRemainingCooldownRatio(string skillID, float cooldownDuration)
	{
		if (cooldownDuration <= 0f) return 0f;

		float remaining = GetRemainingCooldownTime(skillID, cooldownDuration);
		return Mathf.Clamp01(remaining/cooldownDuration);
	}

	/// <summary>
	/// Returns the remaining cooldown duration in seconds, or 0 if ready.
	/// </summary>
	public float GetRemainingCooldownTime(string skillID, float cooldownDuration)
	{
		if (string.IsNullOrEmpty(skillID))
			return 0f;

		// 1. Evaluate remaining normal cooldown
		float remainingNormalCooldown = 0f;
		if (cooldownDuration > 0f && _skillCooldowns.TryGetValue(skillID, out float lastCastTime))
		{
			float timePassed = PauseManager.GameplayTime - lastCastTime;
			remainingNormalCooldown = Mathf.Max(0f, cooldownDuration - timePassed);
		}

		// 2. Evaluate remaining override cooldown
		float remainingOverrideCooldown = 0f;
		if (_cooldownOverrideReadyTimes.TryGetValue(skillID, out float overrideCooldownTime))
			remainingOverrideCooldown = Mathf.Max(0f, overrideCooldownTime - PauseManager.GameplayTime);

		return Mathf.Max(remainingNormalCooldown, remainingOverrideCooldown);
	}

	#endregion
}
