using System;
using UnityEngine;
using Object = UnityEngine.Object;

/// <summary>
/// Initial AI entity spawn-in state. Plays an optional spawn visual effect for
/// <see cref="spawnDuration"/> seconds before transitioning into <see cref="ControllerEntity.WanderState"/>.
/// </summary>
[Serializable]
public class EntitySpawnState : EntitySpawnStateBase
{
	[Header("Spawn Settings")]
	[SerializeField] private GameObject spawnFXPrefab;
	[SerializeField] private float spawnDuration = 2f;
	[SerializeField] private bool _invulnerableDuringSpawn = true;

	private float _timer;

	public override void Enter()
	{
		// 1. Keep the entity stationary and initialize the spawn delay timer
		controller.EntityMover?.SetMoveDirection(Vector2.zero);
		_timer = spawnDuration;

		// 2. Grant spawn invulnerability while the spawn-in effect plays
		if (_invulnerableDuringSpawn)
			controller.HurtBox?.SetSpawnInvulnerable(true);

		// 3. Instantiate and configure the optional spawn VFX
		if (spawnFXPrefab != null)
		{
			GameObject spawnFxInstance = Object.Instantiate(spawnFXPrefab, controller.transform.position, Quaternion.identity);
			if (spawnFxInstance.TryGetComponent(out SpawnFX spawnFx))
				spawnFx.SetupSpawnFX(spawnDuration);
		}
	}

	public override void Update()
	{
		_timer -= Time.deltaTime;

		if (_timer <= 0f)
		{
			// Fall back to IdleState for stationary entities (e.g., training dummy) that omit WanderState
			State<ControllerEntity> nextState = controller.WanderState != null
				? (State<ControllerEntity>)controller.WanderState
				: controller.IdleState;

			stateMachine.ChangeState(nextState);
		}
	}

	public override void Exit()
	{
		controller.HurtBox?.SetSpawnInvulnerable(false);
	}
}
