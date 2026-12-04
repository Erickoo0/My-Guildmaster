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

	// Tracks the last cast timestamp of each skill by its ID
	private readonly Dictionary<string, float> _skillCooldowns = new Dictionary<string, float>();

	public FirePoint FirePoint { get; private set; }
	public CastBar CastBar { get; private set; }
	public SkillDataDatabase SkillDatabase => _skillDatabase;
	public SkillTreeDatabase SkillTreeDatabase => _skillTreeDatabase;

	#region LIFECYCLE

	protected virtual void Awake()
	{
		FirePoint = GetComponentInChildren<FirePoint>();
		CastBar = GetComponent<CastBar>();
	}

	#endregion

	#region PROTECTED_HELPERS

	/// <summary>
	/// Returns true if the skill is still within its cooldown window.
	/// </summary>
	protected bool IsSkillOnCooldown(string skillID, float cooldownDuration)
	{
		if (string.IsNullOrEmpty(skillID) || cooldownDuration <= 0f) return false;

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
		if (string.IsNullOrEmpty(skillID)) return;
		_skillCooldowns[skillID] = PauseManager.GameplayTime;
	}

	/// <summary>
	/// Returns a normalized value (0.0 to 1.0) representing remaining cooldown progress.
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
		if (string.IsNullOrEmpty(skillID) || cooldownDuration <= 0f) return 0f;

		if (!_skillCooldowns.TryGetValue(skillID, out float lastCastTime))
			return 0f;

		float timePassed = PauseManager.GameplayTime - lastCastTime;
		return Mathf.Max(0f, cooldownDuration - timePassed);
	}

	#endregion
}
