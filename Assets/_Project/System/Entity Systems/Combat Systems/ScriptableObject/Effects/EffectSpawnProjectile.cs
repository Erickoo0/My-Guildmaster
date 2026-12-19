using System;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

/// <summary>
/// Spawns one or more projectiles in a spread and/or multi-volley barrage from the caster's FirePoint.
/// </summary>
[Serializable]
public class EffectSpawnProjectile : Effect
{
	// Within this distance of the caster, linear shots use HitDirection for knockback to prevent FirePoint aim inversion.
	private const float CloseRangeAimThreshold = 1.25f;
	private const float MinCurvedLandingDistance = 0.75f;
	// Used to compute linear target points along spread angles
	private const float DefaultLinearTargetDistance = 20f;

	[Header("Projectile Prefab")]
	[field: SerializeField] public GameObject Prefab { get; private set; }
	[field: SerializeField] public float Scale { get; private set; } = 1f;

	[Header("Flight Physics")]
	[field: SerializeField] public float Speed { get; private set; } = 18f;
	[field: SerializeField] public float Duration { get; private set; } = 3f;
	[field: SerializeField] public float ProjectileHeight { get; private set; } = 0f;
	[field: SerializeField] public AnimationCurve ProjectileCurve { get; private set; }

	[Header("Multi-Projectile")]
	[Tooltip("Number of projectiles to spawn. Rounded to nearest integer at runtime.")]
	[field: SerializeField] public float ProjectileCount { get; private set; } = 1f;
	[Tooltip("Total arc spread in degrees. Projectiles are evenly distributed across this arc, centered on the aim direction.")]
	[field: SerializeField] public float SpreadAngle { get; private set; } = 10f;

	[Header("Barrage Settings")]
	[Tooltip("How many volleys to shoot in a row.")]
	[field: SerializeField] public int BarrageCount { get; private set; } = 1;
	[Tooltip("Time in seconds between each volley in the barrage.")]
	[field: SerializeField] public float BarrageDelay { get; private set; } = 0.35f;

	[Header("Hitbox Settings")]
	[field: SerializeField] public int MaxEnemiesHit { get; private set; } = 1;
	[field: SerializeField] public bool HitOncePerTarget { get; private set; } = true;
	[field: SerializeField] public bool DestroyOnMaxHits { get; private set; } = true;
	[Tooltip("If true, multiple projectiles in the same volley can all hit the same enemy. If false, at most 1 projectile per volley can hit each enemy.")]
	[field: SerializeField] public bool AllowMultiProjectileHit { get; private set; } = false;

	[Header("Impact Effects")]
	[SerializeReference, SubclassSelector] public List<Effect> EffectsList = new List<Effect>();

	#region EFFECT_EXECUTION

	/// <summary>
	/// Fires a single projectile volley or starts a multi-volley barrage coroutine from the caster.
	/// </summary>
	public override bool Execute(EffectPayload effectPayload)
	{
		if (Prefab == null || effectPayload.User == null) return false;

		// 1. Ensure a valid default flight curve exists
		if (ProjectileCurve == null || ProjectileCurve.length == 0)
			ProjectileCurve = AnimationCurve.Linear(0f, 0f, 1f, 1f);

		// 2. Resolve caster references locally so concurrent casts never overwrite shared state
		ControllerBase controller = effectPayload.User.GetComponent<ControllerBase>();
		FirePoint firePoint = effectPayload.User.GetComponentInChildren<FirePoint>();

		// 3. Run a coroutine sequence for multi-volley barrages when a controller is available
		if (BarrageCount > 1 && controller != null)
		{
			controller.StartCoroutine(RunEffectSequence(
				BarrageCount,
				BarrageDelay,
				index => SpawnVolley(effectPayload, firePoint, index > 0)
				));
			return true;
		}

		// 4. Otherwise spawn a single volley immediately
		return SpawnVolley(effectPayload, firePoint, false);
	}

	/// <summary>
	/// Returns a deep clone of this projectile effect, its flight curve, and its nested impact effects.
	/// </summary>
	public override Effect Clone()
	{
		return new EffectSpawnProjectile
		{
			Prefab = Prefab,
			Scale = Scale,
			Speed = Speed,
			Duration = Duration,
			ProjectileHeight = ProjectileHeight,
			ProjectileCurve = ProjectileCurve != null ? new AnimationCurve(ProjectileCurve.keys) : null,
			ProjectileCount = ProjectileCount,
			SpreadAngle = SpreadAngle,
			BarrageCount = BarrageCount,
			BarrageDelay = BarrageDelay,
			MaxEnemiesHit = MaxEnemiesHit,
			HitOncePerTarget = HitOncePerTarget,
			DestroyOnMaxHits = DestroyOnMaxHits,
			AllowMultiProjectileHit = AllowMultiProjectileHit,
			EffectsList = CloneList(EffectsList)
		};
	}

	/// <summary>
	/// Exposes nested impact effects so skill-tree modifiers can modify them.
	/// </summary>
	public override List<Effect> GetNestedEffects() => EffectsList;

	#endregion

	#region HELPERS

	/// <summary>
	/// Spawns a single volley/spread of projectiles, recalculating the fire-point origin each volley.
	/// </summary>
	private bool SpawnVolley(EffectPayload effectPayload, FirePoint firePoint, bool isBonusHit)
	{
		// Guard against caster destruction mid-barrage
		if (effectPayload.User == null)
			return false;

		// 1. Resolve spawn origin from the caster's FirePoint or root transform
		Vector3 casterPosition = effectPayload.User.transform.position;
		Vector3 spawnPosition = firePoint != null ? firePoint.transform.position : casterPosition;

		// 2. Resolve base direction cleanly without close-range parallax inversion near FirePoint
		float distanceFromCaster = Vector2.Distance(casterPosition, effectPayload.TargetPosition);
		bool isCurved = ProjectileHeight > 0f;

		Vector3 baseDirection;
		if (!isCurved && distanceFromCaster < CloseRangeAimThreshold && effectPayload.HitDirection != Vector2.zero)
			baseDirection = ((Vector3)effectPayload.HitDirection).normalized;
		else
			baseDirection = (effectPayload.TargetPosition - spawnPosition).normalized;

		if (baseDirection == Vector3.zero)
			baseDirection = effectPayload.HitDirection != Vector2.zero ? (Vector3)effectPayload.HitDirection.normalized : Vector3.right;

		float baseAngle = Mathf.Atan2(baseDirection.y, baseDirection.x)*Mathf.Rad2Deg;

		// 3. Compute safe target distance for curved landing vs linear projection
		float targetDistance = isCurved
			? Mathf.Max(MinCurvedLandingDistance, Vector3.Distance(spawnPosition, effectPayload.TargetPosition))
			: DefaultLinearTargetDistance;

		// 3. Share one hit-target list across the volley when multi-projectile hits are disabled
		HashSet<IDamagable> sharedVolleyHitTargets = AllowMultiProjectileHit ? null : new HashSet<IDamagable>();

		// 4. Spawn each projectile distributed evenly across the spread arc
		bool hasSpawnedAny = false;
		int projectileCount = Mathf.Max(1, Mathf.RoundToInt(ProjectileCount));
		int primaryProjectileIndex = projectileCount/2;

		for (int i = 0; i < projectileCount; i++)
		{
			float offsetAngle = projectileCount == 1
				? 0f
				: ((float)i/(projectileCount - 1) - 0.5f)*SpreadAngle;

			float projectileAngleDeg = baseAngle + offsetAngle;
			Vector3 projectileDirection = new Vector3(
				Mathf.Cos(projectileAngleDeg*Mathf.Deg2Rad),
				Mathf.Sin(projectileAngleDeg*Mathf.Deg2Rad),
				0f
				).normalized;
			Vector3 rotatedTargetPosition = spawnPosition + projectileDirection*targetDistance;

			// When multi-projectile hits are enabled, non-center projectiles bypass invulnerability frames
			// while the center projectile triggers standard hit feedback
			bool isProjectileBonusHit = isBonusHit || effectPayload.IsBonusHit || (AllowMultiProjectileHit && i != primaryProjectileIndex);

			if (SpawnSingleProjectile(effectPayload, spawnPosition, rotatedTargetPosition, isProjectileBonusHit, sharedVolleyHitTargets))
				hasSpawnedAny = true;
		}

		return hasSpawnedAny;
	}

	private bool SpawnSingleProjectile(
		EffectPayload effectPayload,
		Vector3 spawnPosition,
		Vector3 targetPosition,
		bool isProjectileBonusHit,
		HashSet<IDamagable> sharedVolleyHitTargets
	)
	{
		GameObject projectileInstance = Object.Instantiate(Prefab, spawnPosition, Quaternion.identity);
		projectileInstance.transform.localScale *= Scale;

		if (!projectileInstance.TryGetComponent(out Projectile projectileComponent))
		{
			Debug.LogError($"[EffectSpawnProjectile] Prefab '{Prefab.name}' does not have a Projectile component.");
			Object.Destroy(projectileInstance);
			return false;
		}

		CombatContext combatContext = new CombatContext
		{
			User = effectPayload.User,
			EffectsList = EffectsList,
			SkillDataInstance = effectPayload.SkillDataInstance,
			SkillDamageBase = effectPayload.SkillDamageBase,
			IsBonusHit = isProjectileBonusHit
		};

		HitBoxSettings hitBoxSettings = new HitBoxSettings
		{
			MaxEnemiesHit = MaxEnemiesHit,
			HitOncePerTarget = HitOncePerTarget,
			DestroyOnMaxHits = DestroyOnMaxHits,
			InheritedTargetsList = sharedVolleyHitTargets
		};

		ProjectileFlightData projectileFlightData = new ProjectileFlightData
		{
			TargetPosition = targetPosition,
			Speed = Speed,
			Duration = Duration,
			MaxHeight = ProjectileHeight,
			Curve = ProjectileCurve,
			Scale = Scale
		};

		projectileComponent.Setup(combatContext, hitBoxSettings, projectileFlightData);
		return true;
	}

	#endregion
}
