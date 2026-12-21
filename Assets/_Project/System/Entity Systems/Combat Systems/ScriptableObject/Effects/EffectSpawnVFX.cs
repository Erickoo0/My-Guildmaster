using System;
using UnityEngine;
using Object = UnityEngine.Object;

/// <summary>
/// Spawns a temporary visual effect prefab at the caster, caster's FirePoint, or target position,
/// oriented to the hit direction.
/// </summary>
[Serializable]
public class EffectSpawnVFX : Effect
{
	private const float DEFAULT_DURATION = 1.0f;

	[Header("VFX Settings")]
	[field: SerializeField] public GameObject Prefab { get; private set; }
	[field: SerializeField] public float Scale { get; private set; } = 1.0f;
	[Tooltip("Lifetime in seconds before the spawned VFX is destroyed. Defaults to 1.0s if <= 0.")]
	[field: SerializeField, Min(0f)] public float Duration { get; private set; } = DEFAULT_DURATION;
	[field: SerializeField] public bool AlignToHitDirection { get; private set; } = true;
	[Tooltip("Spawns at the caster's FirePoint (falls back to User pivot if no FirePoint exists).")]
	[field: SerializeField] public bool SpawnAtFirePoint { get; private set; }
	[Tooltip("Parents the VFX to the spawn anchor (FirePoint or User) so it follows the caster. Uncheck for world-space bursts.")]
	[field: SerializeField] public bool AttachToUser { get; private set; } = true;

	/// <summary>
	/// Instantiates, scales, and orients the VFX prefab according to the payload's context.
	/// </summary>
	public override bool Execute(EffectPayload effectPayload)
	{
		if (Prefab == null) return false;

		// 1. Resolve spawn position and optional parent transform (FirePoint, User pivot, or TargetPosition)
		Transform spawnAnchor = ResolveSpawnAnchor(effectPayload.User);
		Vector3 spawnPosition = spawnAnchor != null ? spawnAnchor.position : effectPayload.TargetPosition;
		Transform vfxParent = AttachToUser ? spawnAnchor : null;

		// 2. Instantiate, scale, and schedule cleanup (guard <= 0 for existing assets serialized before Duration existed)
		GameObject vfxInstance = Object.Instantiate(Prefab, spawnPosition, Quaternion.identity, vfxParent);
		vfxInstance.transform.localScale *= Scale;
		float lifetime = Duration > 0f ? Duration : DEFAULT_DURATION;
		Object.Destroy(vfxInstance, lifetime);

		// 3. Orient the VFX along the hit direction or flip horizontally
		if (effectPayload.HitDirection != Vector2.zero)
		{
			if (AlignToHitDirection)
			{
				float angle = Mathf.Atan2(effectPayload.HitDirection.y, effectPayload.HitDirection.x)*Mathf.Rad2Deg;
				vfxInstance.transform.rotation = Quaternion.Euler(0f, 0f, angle);
			} else if (effectPayload.HitDirection.x < 0f)
			{
				vfxInstance.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
			} else if (effectPayload.HitDirection.x > 0f)
			{
				vfxInstance.transform.rotation = Quaternion.Euler(0f, 0f, 0f);
			}
		}

		return true;
	}

	/// <summary>
	/// Returns a clone of this VFX spawn effect.
	/// </summary>
	public override Effect Clone()
	{
		return new EffectSpawnVFX
		{
			Prefab = Prefab,
			Scale = Scale,
			Duration = Duration,
			AlignToHitDirection = AlignToHitDirection,
			SpawnAtFirePoint = SpawnAtFirePoint,
			AttachToUser = AttachToUser
		};
	}

	private Transform ResolveSpawnAnchor(GameObject user)
	{
		if (user == null)
			return null;

		if (SpawnAtFirePoint)
		{
			FirePoint firePoint = user.TryGetComponent(out SkillControllerBase skillController) && skillController.FirePoint != null
				? skillController.FirePoint
				: user.GetComponentInChildren<FirePoint>();

			return firePoint != null ? firePoint.transform : user.transform;
		}

		return AttachToUser ? user.transform : null;
	}
}
