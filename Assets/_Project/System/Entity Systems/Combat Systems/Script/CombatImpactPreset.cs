using UnityEngine;
/// <summary>
/// Categorizes a skill's visual attack animation weight, decoupled from its knockback strength.
/// EntityAnimator maps this to the best matching parameter/state on each entity's AnimatorController.
/// </summary>
public enum SkillAnimationWeight
{
	Light,
	Medium,
	Heavy
}

/// <summary>
/// Standardized physical impact tier for combat damage effects.
/// Controls knockback velocity/duration, cast interruption, camera shake, squash intensity, and heavy hit-stop.
/// </summary>
public enum KnockbackTier
{
	/// <summary>No knockback, no cast interrupt (e.g., DoT ticks or non-physical procs).</summary>
	None,

	/// <summary>No knockback and no cast interrupt; still applies light hit flash, squash, and subtle shake.</summary>
	Light,

	/// <summary>Short, snappy knockback that interrupts active casts unless the target is uninterruptible or immune.</summary>
	Medium,

	/// <summary>Strong knockback that interrupts active casts and triggers heavier impact feedback and brief hit-stop.</summary>
	Heavy
}

/// <summary>
/// Resolved knockback physics parameters produced from a <see cref="KnockbackTier"/> and optional multiplier.
/// </summary>
public readonly struct KnockbackProfile
{
	public readonly float Force;
	public readonly float Duration;
	public readonly float Height;

	public bool CausesKnockback => Force > 0f && Duration > 0f;

	public KnockbackProfile(float force, float duration, float height)
	{
		Force = force;
		Duration = duration;
		Height = height;
	}
}

/// <summary>
/// Single source of truth for standardized knockback and hit feedback values per <see cref="KnockbackTier"/>.
/// Tune values here to rebalance impact feel across the entire game at once.
/// </summary>
public static class CombatImpactPresets
{
	/// <summary>
	/// Returns standardized knockback force, duration, and height for the requested KnockbackTier.
	/// Light and None produce zero knockback.
	/// </summary>
	public static KnockbackProfile GetKnockbackProfile(KnockbackTier tier, float forceMultiplier = 1f)
	{
		float safeMultiplier = Mathf.Max(0f, forceMultiplier);

		return tier switch
		{
			KnockbackTier.Medium => new KnockbackProfile
				(
				force: 7.5f*safeMultiplier,
				duration: 0.14f,
				height: 0.06f
				),

			KnockbackTier.Heavy => new KnockbackProfile
				(
				force: 13.5f*safeMultiplier,
				duration: 0.20f,
				height: 0.14f
				),

			_ => new KnockbackProfile(0f, 0f, 0f)
		};
	}

	/// <summary>
	/// Returns Cinemachine impulse strength for the given impact tier
	/// </summary>
	public static float GetScreenShakeIntensity(KnockbackTier tier)
	{
		return tier switch
		{
			KnockbackTier.Light => 0.15f,
			KnockbackTier.Medium => 0.42f,
			KnockbackTier.Heavy => 0.85f,
			_ => 0f
		};
	}

	/// <summary>
	/// Returns SquashAndStretch intensity scale for the given impact tier.
	/// </summary>
	public static float GetSquashIntensity(KnockbackTier tier)
	{
		return tier switch
		{
			KnockbackTier.Light => 0.65f,
			KnockbackTier.Medium => 1.0f,
			KnockbackTier.Heavy => 1.35f,
			_ => 0f
		};
	}

	/// <summary>
	/// Returns real time micro hit stop duration in seconds.
	/// Kept at 0 for Light and Medium hits.
	/// </summary>
	public static float GetHitStopDuration(KnockbackTier tier)
	{
		return tier switch
		{
			KnockbackTier.Heavy => 0.04f,
			_ => 0f
		};
	}
}
