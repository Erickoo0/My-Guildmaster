using System;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

/// <summary>
/// AI entity skill state for ranged/castable abilities.
/// Executes configured skill effects, strong-attack recoil, and cast VFX toward the current target.
/// </summary>
[Serializable]
public class EntitySkillStateCast : EntitySkillStateBase
{
	protected override void HandleAnimationEvent()
	{
		if (HasTriggered || controller == null || SkillDataInstance == null) return;

		Vector3 casterPosition = controller.transform.position;
		TryUpdateAttackDirection();
		Vector2 castDirection = SkillDirection;

		Vector3 targetPosition = controller.CurrentTarget != null
			? controller.CurrentTarget.position
			: casterPosition + (Vector3)castDirection;

		// 1. Construct the effect payload and compute base skill damage
		EffectPayload initialCastPayload = new EffectPayload(controller.gameObject)
		{
			Target = controller.gameObject,
			TargetPosition = targetPosition,
			HitDirection = castDirection,
			HitImpactPoint = casterPosition,
			HitTargets = new HashSet<IDamagable>(),
			SkillDataInstance = SkillDataInstance,
			SkillDamageBase = DamageCalculator.ComputeBaseSkillDamage(SkillDataInstance, controller.StatProvider)
		};

		// 2. Execute all configured skill effects
		if (SkillDataInstance.EffectsList != null && SkillDataInstance.EffectsList.Count > 0)
		{
			foreach (Effect effect in SkillDataInstance.EffectsList)
				effect.Execute(initialCastPayload);
		}

		// 3. Apply strong-attack recoil if configured
		if (SkillDataInstance.Animation == AnimationBool.IsAttackingStrong)
			controller.EntityMover?.ApplyRecoil(castDirection);

		// 4. Spawn cast VFX flipped toward the target horizontally
		if (SkillDataInstance.Prefab != null)
		{
			Vector3 spawnPosition = controller.SkillController.FirePoint != null
				? controller.SkillController.FirePoint.transform.position
				: casterPosition;

			float relativeX = targetPosition.x - spawnPosition.x;
			Quaternion spawnRotation = relativeX >= 0f
				? Quaternion.Euler(0f, 0f, 0f)
				: Quaternion.Euler(0f, 180f, 0f);

			GameObject spellVFX = Object.Instantiate(SkillDataInstance.Prefab, spawnPosition, spawnRotation, controller.transform);
			Object.Destroy(spellVFX, 1f);
		}

		// 5. Cue sound effects
		AudioManager.Instance?.PlaySfx(SkillDataInstance.SoundEffect);

		HasTriggered = true;
	}
}
