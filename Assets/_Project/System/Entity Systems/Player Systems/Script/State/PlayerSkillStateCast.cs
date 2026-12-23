using System;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

/// <summary>
/// Player skill state for aimed castable abilities.
/// Tracks cursor aim during windup and executes skill effects, VFX, recoil, mana consumption,
/// and cooldown triggering when the animation event fires.
/// </summary>
[Serializable]
public class PlayerSkillStateCast : PlayerSkillStateBase
{
	private Vector2 AimDirection
	{
		get
		{
			Vector2 rawDirection = (Vector2)(controller.WorldMousePosition - controller.transform.position);
			return rawDirection == Vector2.zero ? Vector2.right : rawDirection.normalized;
		}
	}

	#region CAST_LOGIC

	protected override void HandleAnimationEvent()
	{
		if (HasTriggered || controller == null || SkillDataInstance == null)
			return;

		Vector3 casterPosition = controller.transform.position;
		Vector2 castDirection = AimDirection;

		// 1. Construct the effect payload and compute base skill damage
		EffectPayload initialCastPayload = new EffectPayload(controller.gameObject)
		{
			Target = controller.gameObject,
			TargetPosition = controller.WorldMousePosition,
			HitDirection = castDirection,
			HitImpactPoint = casterPosition,
			HitTargets = new HashSet<IDamagable>(),
			SkillDataInstance = SkillDataInstance,
			SkillDamageBase = DamageCalculator.ComputeBaseSkillDamage(SkillDataInstance, controller.StatProvider)
		};

		// 2. Execute all configured skill effects
		if (SkillDataInstance.EffectsList != null && SkillDataInstance.EffectsList.Count > 0)
			foreach (Effect effect in SkillDataInstance.EffectsList)
				effect.Execute(initialCastPayload);

		// 3. Apply recoil on Heavy cast animations
		if (SkillDataInstance.AnimationWeight == SkillAnimationWeight.Heavy)
			controller.EntityMover?.ApplyRecoil(castDirection);

		// 4. Spawn cast VFX oriented along the cast direction
		if (SkillDataInstance.Prefab != null)
		{
			Vector3 spawnPosition = controller.SkillController.FirePoint != null
				? controller.SkillController.FirePoint.transform.position
				: casterPosition;

			float angle = Mathf.Atan2(castDirection.y, castDirection.x)*Mathf.Rad2Deg;
			Quaternion spawnRotation = Quaternion.Euler(0f, 0f, angle);

			GameObject spellVFX = Object.Instantiate(SkillDataInstance.Prefab, spawnPosition, spawnRotation, controller.transform);
			Object.Destroy(spellVFX, 1f);
		}

		// 5. Cue sound effects
		AudioManager.Instance?.PlaySfx(SkillDataInstance.SoundEffect);

		// 5. Consume mana for the cast
		controller.StatProvider?.EntityMana?.ConsumeMp(SkillDataInstance.MpCost);

		// 6. Mark the skill triggered and start its cooldown
		HasTriggered = true;
		controller.SkillController.TriggerSkillCooldown(SkillDataInstance.ID);
	}

	#endregion

	#region UNITY_LIFECYCLE

	public override void Enter()
	{
		// Face the cursor before base.Enter() triggers the directional cast animation
		controller.EntityAnimator.FaceDirection(AimDirection);
		controller.EntityAnimator.Animator.Update(0f);

		base.Enter();
	}

	public override void Update()
	{
		base.Update();

		if (stateMachine.CurrentState != this)
			return;

		// Continuously track the cursor while winding up before the skill fires
		if (!HasTriggered)
			controller.EntityAnimator.FaceDirection(AimDirection);
	}

	public override void Exit()
	{
		base.Exit();

		controller.EntityAnimator.FaceDirection(AimDirection);
		controller.EntityAnimator.Animator.Update(0f);
	}

	#endregion
}
