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

	public override List<Effect> GetNestedEffects() => EffectsList;

	public override bool Execute(EffectPayload effectPayload)
	{
		if (Prefab == null) return false;

		// 1. Determine spawn location from the payload's impact context
		Vector3 spawnPosition = effectPayload.HitImpactPoint != Vector2.zero
			? (Vector3)effectPayload.HitImpactPoint
			: effectPayload.TargetPosition;

		// 2. Spawn the explosion prefab and apply scale
		GameObject explosionInstance = Object.Instantiate(Prefab, spawnPosition, Quaternion.identity);
		explosionInstance.transform.localScale *= Scale;

		if (!explosionInstance.TryGetComponent(out HitBoxAOE hitBox))
		{
			Debug.LogError($"[EffectSpawnExplosion] Prefab '{Prefab.name}' does not have a HitBoxAOE component.");
			Object.Destroy(explosionInstance);
			return false;
		}

		// 3. Bundle combat context and hitbox settings (preserving IsBonusHit and HitTargets memory chain)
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
			HitImpact = effectPayload.HitImpact,
			InheritedTargetsList = effectPayload.HitTargets
		};

		hitBox.Setup(combatContext, hitBoxSettings);

		// 4. Execute instant frame-0 hit burst, keeping the hitbox active only if configured as a lingering AOE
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

		// 5. Schedule cleanup of the explosion GameObject once its VFX lifetime completes
		if (Duration > 0f)
			Object.Destroy(explosionInstance, Duration);
		else
			Object.Destroy(explosionInstance);

		return true;
	}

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
}
