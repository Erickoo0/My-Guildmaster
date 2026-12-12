using UnityEngine;
using UnityEngine.Pool;
/// <summary>
/// Manages the object pool and spawning of <see cref="FloatingText"/> combat numbers.
/// </summary>
public class FloatingManager : MonoBehaviour
{
	[Header("References")]
	[SerializeField] private FloatingText textPrefab;

	[Header("Pool Settings")]
	[SerializeField, Min(1)] private int defaultPoolSize = 15;
	[SerializeField, Min(1)] private int maxSize = 50;

	[Header("Position Settings")]
	[SerializeField] private float yOffset = 1.5f;
	[SerializeField] private float xOffset = 0f;
	[SerializeField] private float randomYRange = 0.2f;
	[SerializeField] private float randomXRange = 0.5f;

	[Header("Color Settings")]
	[Tooltip("How much the hue shifts. 0.05 is usually enough for a subtle variation.")]
	[SerializeField, Range(0f, 0.5f)] private float hueVariation = 0.05f;

	private IObjectPool<FloatingText> _textPool;

	#region LIFECYCLE

	private void Awake()
	{
		int safeDefaultCapacity = Mathf.Max(1, defaultPoolSize);
		int safeMaxSize = Mathf.Max(safeDefaultCapacity, maxSize);

		_textPool = new ObjectPool<FloatingText>(
			createFunc: CreatePooledItem,
			actionOnGet: OnTakeFromPool,
			actionOnRelease: OnReturnedToPool,
			actionOnDestroy: OnDestroyPoolObject,
			collectionCheck: false,
			defaultCapacity: safeDefaultCapacity,
			maxSize: safeMaxSize
			);
	}

	private void OnEnable() => EventBus.OnFloatingTextRequested += HandleFloatingTextRequested;
	private void OnDisable() => EventBus.OnFloatingTextRequested -= HandleFloatingTextRequested;

	private void OnDestroy()
	{
		_textPool?.Clear();
	}

	#endregion

	#region SPAWNING

	private void HandleFloatingTextRequested(int amount, Vector3 position)
	{
		if (textPrefab == null || _textPool == null)
			return;

		// 1. Acquire a pooled FloatingText instance
		FloatingText textObject = _textPool.Get();
		if (textObject == null)
			return;

		// 2. Apply configured Position and random scatter offsets
		position.y += yOffset + Random.Range(-randomYRange, randomYRange);
		position.x += xOffset + Random.Range(-randomXRange, randomXRange);

		// 3. Pick base color and apply subtle hue variation
		Color baseColor = amount >= 0 ? Color.green : Color.red;
		Color randomizedColor = GetVariedColor(baseColor);

		// 4. Initialize animation and pool return reference
		textObject.Initialize(amount, position, randomizedColor, _textPool);
	}

	private Color GetVariedColor(Color baseColor)
	{
		if (hueVariation <= 0f)
			return baseColor;

		Color.RGBToHSV(baseColor, out float h, out float s, out float v);
		h = Mathf.Repeat(h + Random.Range(-hueVariation, hueVariation), 1f);

		Color finalColor = Color.HSVToRGB(h, s, v);
		finalColor.a = baseColor.a;
		return finalColor;
	}

	#endregion

	#region POOLING

	private FloatingText CreatePooledItem() => Instantiate(textPrefab, transform);

	private void OnTakeFromPool(FloatingText textObject)
	{
		if (textObject != null)
			textObject.gameObject.SetActive(true);
	}

	private void OnReturnedToPool(FloatingText textObject)
	{
		if (textObject != null)
			textObject.gameObject.SetActive(false);
	}

	private void OnDestroyPoolObject(FloatingText textObject)
	{
		if (textObject != null)
			Destroy(textObject.gameObject);
	}

	#endregion
}
