using System;
using UnityEngine;
using Object = UnityEngine.Object;

/// <summary>
/// Spawns a temporary visual effect prefab at the caster or target Position, oriented to the hit direction.
/// </summary>
[Serializable]
public class EffectSpawnVFX : Effect
{
	[Header("VFX Settings")]
	[field: SerializeField] public GameObject Prefab { get; private set; }
	[field: SerializeField] public float Scale { get; private set; } = 1.0f;
	[field: SerializeField] public bool AlignToHitDirection { get; private set; } = true;
	[field: SerializeField] public bool AttachToUser { get; private set; } = true;

	/// <summary>
	/// Instantiates, scales, and orients the VFX prefab according to the payload's context.
	/// </summary>
	public override bool Execute(EffectPayload effectPayload)
	{
		if (Prefab == null) return false;

		// 1. Resolve spawn Position and optional parent transform safely
		bool shouldAttachToUser = AttachToUser && effectPayload.User != null;
		Vector3 spawnPosition = shouldAttachToUser ? effectPayload.User.transform.position : effectPayload.TargetPosition;
		Transform vfxParent = shouldAttachToUser ? effectPayload.User.transform : null;

		// 2. Instantiate, scale, and schedule cleanup
		GameObject vfxInstance = Object.Instantiate(Prefab, spawnPosition, Quaternion.identity, vfxParent);
		vfxInstance.transform.localScale *= Scale;
		Object.Destroy(vfxInstance, 1.0f);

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
			AlignToHitDirection = AlignToHitDirection,
			AttachToUser = AttachToUser
		};
	}
}
