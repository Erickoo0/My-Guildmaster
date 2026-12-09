using System;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

/// <summary>
/// Spawns an AOE explosion prefab at the impact point.
/// By default, resolves all hits instantaneously on the spawn frame and disables its hitbox immediately
/// while the VFX finishes playing. Set IsLingering to true for persistent ground/zone AOEs.
/// </summary>
[Serializable]
public class EffectSpawnExplosion : Effect
{
	[Header("Explosion Settings")]
	[field: SerializeField] public GameObject Prefab { get; private set; }
	[Tooltip("Total lifetime of the spawned explosion GameObject (allows VFX particles to finish playing).")]
	[field: SerializeField] public float Duration { get; private set; } = 0.5f;
	[field: SerializeField] public float Scale { get; private set; } = 1f;

	[Header("Lingering AOE Settings")]
	[Tooltip("If false (default), hits all targets in radius instantly on impact and immediately disables the hitbox. If true, the hitbox remains active for HitboxDuration.")]
	[field: SerializeField] public bool IsLingering { get; private set; } = false;
	[Tooltip("Active hitbox lifetime when IsLingering is enabled. If <= 0, uses Duration.")]
	[field: SerializeField] public float HitboxDuration { get; private set; } = 0.5f;

	[Header("Explosion Impact Settings")]
	[SerializeReference, SubclassSelector] public List<Effect> EffectsList = new List<Effect>();

	#region EFFECT_EXECUTION

	/// <summary>
	/// Spawns, configures, and activates the explosion AOE prefab at the payload's impact location.
	/// </summary>
	public override bool Execute(EffectPayload effectPayload)
	{
		if (Prefab == null) return false;

		// 1. Determine spawn location from the payload's impact context
		Vector3 spawnPosition = effectPayload.HitImpactPoint != Vector2.zero
			? (Vector3)effectPayload.HitImpactPoint
			: effectPayload.TargetPosition;

		// 2. Spawn the explosion prefab, apply scale, and validate its HitBoxAOE component
		GameObject explosionInstance = Object.Instantiate(Prefab, spawnPosition, Quaternion.identity);
		explosionInstance.transform.localScale *= Scale;

		if (!explosionInstance.TryGetComponent(out HitBoxAOE hitBox))
		{
			Debug.LogError($"[EffectSpawnExplosion] Prefab '{Prefab.name}' does not have a HitBoxAOE component.");
			Object.Destroy(explosionInstance);
			return false;
		}

		// 3. Configure combat context, trigger hit detection, and schedule cleanup
		ConfigureExplosionHitBox(hitBox, effectPayload);
		ActivateExplosionHitBox(hitBox);
		ScheduleExplosionCleanup(explosionInstance);

		return true;
	}

	/// <summary>
	/// Returns a deep clone of this explosion effect and its nested impact effects.
	/// </summary>
	public override Effect Clone()
	{
		return new EffectSpawnExplosion
		{
			Prefab = Prefab,
			Duration = Duration,
			Scale = Scale,
			IsLingering = IsLingering,
			HitboxDuration = HitboxDuration,
			EffectsList = CloneList(EffectsList)
		};
	}

	/// <summary>
	/// Exposes nested impact effects so skill-tree modifiers can modify them.
	/// </summary>
	public override List<Effect> GetNestedEffects() => EffectsList;

	#endregion

	#region HELPERS

	private void ConfigureExplosionHitBox(HitBoxAOE hitBox, EffectPayload effectPayload)
	{
		// Preserve IsBonusHit and HitTargets memory chain from the triggering impact
		CombatContext combatContext = new CombatContext
		{
			User = effectPayload.User,
			EffectsList = EffectsList,
			SkillDataInstance = effectPayload.SkillDataInstance,
			SkillDamageBase = effectPayload.SkillDamageBase,
			IsBonusHit = effectPayload.IsBonusHit
		};

		HitBoxSettings hitBoxSettings = new HitBoxSettings
		{
			MaxEnemiesHit = 999,
			HitOncePerTarget = true,
			DestroyOnMaxHits = false,
			InheritedTargetsList = effectPayload.HitTargets
		};

		hitBox.Setup(combatContext, hitBoxSettings);
	}

	private void ActivateExplosionHitBox(HitBoxAOE hitBox)
	{
		if (IsLingering)
		{
			hitBox.EnableHitBox = true;
			hitBox.TriggerInstantHit(disableAfterHit: false);

			float activeDuration = HitboxDuration > 0f ? HitboxDuration : Duration;
			if (activeDuration > 0f && (Duration <= 0f || activeDuration < Duration))
				hitBox.DisableAfter(activeDuration);
		} else
		{
			hitBox.TriggerInstantHit(disableAfterHit: true);
		}
	}

	private void ScheduleExplosionCleanup(GameObject explosionInstance)
	{
		if (Duration > 0f)
			Object.Destroy(explosionInstance, Duration);
		else
			Object.Destroy(explosionInstance);
	}

	#endregion
}
