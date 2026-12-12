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

	private float _timer;

	public override void Enter()
	{
		// 1. Keep the entity stationary and initialize the spawn delay timer
		controller.EntityMover?.SetMoveDirection(Vector2.zero);
		_timer = spawnDuration;

		// 2. Instantiate and configure the optional spawn VFX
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
			stateMachine.ChangeState(controller.WanderState);
	}
}
