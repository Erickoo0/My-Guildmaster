using UnityEngine;
using UnityEngine.Pool;
/// <summary>
/// Manages pooled death VFX playback triggered via <see cref="EventBus.OnEntityDeathRequested"/>.
/// </summary>
public class VFXManager : MonoBehaviour
{
	[Header("References")]
	[SerializeField] private VFX defaultDeathVFX;

	[Header("Pool Settings")]
	[SerializeField, Min(1)] private int defaultPoolSize = 15;
	[SerializeField, Min(1)] private int maxSize = 50;

	private IObjectPool<VFX> _deathVFXPool;

	#region LIFECYCLE

	private void Awake()
	{
		int safeDefaultCapacity = Mathf.Max(1, defaultPoolSize);
		int safeMaxSize = Mathf.Max(safeDefaultCapacity, maxSize);

		_deathVFXPool = new ObjectPool<VFX>(
			createFunc: CreatePooledItem,
			actionOnGet: OnTakeFromPool,
			actionOnRelease: OnReturnedToPool,
			actionOnDestroy: OnDestroyPoolObject,
			collectionCheck: false,
			defaultCapacity: safeDefaultCapacity,
			maxSize: safeMaxSize
			);
	}

	private void OnEnable() => EventBus.OnEntityDeathRequested += HandleEntityDeath;
	private void OnDisable() => EventBus.OnEntityDeathRequested -= HandleEntityDeath;

	private void OnDestroy()
	{
		_deathVFXPool?.Clear();
	}

	#endregion

	#region POOLING

	private void HandleEntityDeath(GameObject entity)
	{
		if (entity == null || defaultDeathVFX == null || _deathVFXPool == null)
			return;

		// 1. Acquire a pooled VFX instance and play it cleanly at the entity's death position
		VFX deathVFX = _deathVFXPool.Get();
		if (deathVFX != null)
			deathVFX.PlayAt(entity.transform.position);
	}

	private VFX CreatePooledItem()
	{
		VFX newPooledItem = Instantiate(defaultDeathVFX, transform);
		newPooledItem.SetPool(_deathVFXPool);
		return newPooledItem;
	}

	private void OnTakeFromPool(VFX pooledItem)
	{
		if (pooledItem != null)
			pooledItem.gameObject.SetActive(true);
	}

	private void OnReturnedToPool(VFX pooledItem)
	{
		if (pooledItem != null)
			pooledItem.gameObject.SetActive(false);
	}

	private void OnDestroyPoolObject(VFX pooledItem)
	{
		if (pooledItem != null)
			Destroy(pooledItem.gameObject);
	}

	#endregion
}
