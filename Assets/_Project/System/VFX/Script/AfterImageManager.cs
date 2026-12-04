using UnityEngine;
using UnityEngine.Pool;
/// <summary>
/// Manages the object pool and spawning of <see cref="AfterImage"/> ghost sprites.
/// </summary>
public class AfterImageManager : MonoBehaviour
{
	[Header("References")]
	[SerializeField] private AfterImage afterImagePrefab;

	[Header("Pool Settings")]
	[SerializeField, Min(1)] private int defaultPoolSize = 10;
	[SerializeField, Min(1)] private int maxSize = 50;

	private IObjectPool<AfterImage> _afterImagePool;

	public static AfterImageManager Instance { get; private set; }

	#region PUBLIC_API

	/// <summary>
	/// Spawns a fading afterimage sprite at <paramref name="position"/>.
	/// </summary>
	public void SpawnAfterImage(Sprite sprite, Vector3 position, Color tintColor, float startingAlpha = 0.5f)
	{
		if (afterImagePrefab == null || _afterImagePool == null || sprite == null)
			return;

		AfterImage afterImage = _afterImagePool.Get();
		if (afterImage != null)
			afterImage.Initialize(sprite, position, tintColor, startingAlpha, _afterImagePool);
	}

	#endregion

	#region LIFECYCLE

	private void Awake()
	{
		if (Instance != null && Instance != this)
		{
			Destroy(gameObject);
			return;
		}

		Instance = this;

		int safeDefaultCapacity = Mathf.Max(1, defaultPoolSize);
		int safeMaxSize = Mathf.Max(safeDefaultCapacity, maxSize);

		_afterImagePool = new ObjectPool<AfterImage>(
			createFunc: CreatePooledItem,
			actionOnGet: OnTakeFromPool,
			actionOnRelease: OnReturnedToPool,
			actionOnDestroy: OnDestroyPoolObject,
			collectionCheck: false,
			defaultCapacity: safeDefaultCapacity,
			maxSize: safeMaxSize
			);
	}

	private void OnDestroy()
	{
		_afterImagePool?.Clear();

		if (Instance == this)
			Instance = null;
	}

	#endregion

	#region POOLING

	private AfterImage CreatePooledItem() => Instantiate(afterImagePrefab, transform);

	private void OnTakeFromPool(AfterImage afterImage)
	{
		if (afterImage != null)
			afterImage.gameObject.SetActive(true);
	}

	private void OnReturnedToPool(AfterImage afterImage)
	{
		if (afterImage != null)
			afterImage.gameObject.SetActive(false);
	}

	private void OnDestroyPoolObject(AfterImage afterImage)
	{
		if (afterImage != null)
			Destroy(afterImage.gameObject);
	}

	#endregion
}
