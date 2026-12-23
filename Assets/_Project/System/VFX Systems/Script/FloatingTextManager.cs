using UnityEngine;
using UnityEngine.Pool;
/// <summary>
/// Manages the object pool and spawning of <see cref="FloatingText"/> combat numbers.
/// Alternates horizontal drift direction on rapid hits and subtly scales larger hits for readability.
/// </summary>
public class FloatingManager : MonoBehaviour
{
	[Header("References")]
	[SerializeField] private FloatingText _textPrefab;

	[Header("Pool Settings")]
	[SerializeField, Min(1)] private int _defaultPoolSize = 15;
	[SerializeField, Min(1)] private int _maxPoolSize = 50;

	[Header("Position Settings")]
	[SerializeField] private float _yOffset = 1.5f;
	[SerializeField] private float _xOffset = 0f;
	[SerializeField] private float _randomYRange = 0.2f;
	[SerializeField] private float _randomXRange = 0.5f;

	[Header("Color Settings")]
	[SerializeField] private Color damageColor = new Color(1f, 0.36f, 0.32f, 1f);
	[SerializeField] private Color critColor = new Color(1f, 0.84f, 0.22f, 1f);
	[SerializeField] private Color healColor = new Color(0.36f, 0.90f, 0.48f, 1f);
	[SerializeField, Range(0f, 0.05f)] private float hueVariation = 0.015f;

	[Header("Critical Strike Emphasis")]
	[SerializeField, Range(1f, 1.8f)] private float _critScaleMultiplier = 1.32f;
	private int _nextDriftSign = 1;

	private IObjectPool<FloatingText> _textPool;

	#region UNITY_LIFECYCLE

	private void Awake()
	{
		int safeDefaultCapacity = Mathf.Max(1, _defaultPoolSize);
		int safeMaxSize = Mathf.Max(safeDefaultCapacity, _maxPoolSize);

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

	/// <summary>
	/// Spawns and configures a pooled FloatingText number whenever EventBus.OnFloatingTextRequested fires.
	/// Flips _nextDriftSign (+1 / -1) on every spawn so rapid multi-hits (e.g., Lightning Orb) fan left and right instead of overlapping.
	/// Critical hits use critColor, _critScaleMultiplier, bold styling, and a trailing "!".
	/// </summary>
	private void HandleFloatingTextRequested(int amount, Vector3 position, bool isCrit)
	{
		if (_textPrefab == null || _textPool == null)
			return;

		// 1. Acquire a pooled FloatingText instance
		FloatingText textObject = _textPool.Get();
		if (textObject == null)
			return;

		// 2. Apply configured position and random scatter offsets
		position.y += _yOffset + Random.Range(-_randomYRange, _randomYRange);
		position.x += _xOffset + Random.Range(-_randomXRange, _randomXRange);

		// 3. Pick base color (heal / crit / standard damage) and apply subtle hue variation
		bool isCritDamage = amount < 0 && isCrit;
		Color baseColor = amount >= 0
			? healColor
			: (isCritDamage ? critColor : damageColor);
		Color randomizedColor = GetVariedColor(baseColor);

		// 4. Emphasize critical hits and alternate sideways drift so multi-hits fan cleanly apart
		float scaleMultiplier = isCritDamage ? _critScaleMultiplier : 1f;

		float driftDirection = _nextDriftSign * Random.Range(0.55f, 1f);
		_nextDriftSign *= -1;

		// 5. Initialize animation and pool return reference
		textObject.Initialize(amount, position, randomizedColor, _textPool, scaleMultiplier, driftDirection, isCritDamage);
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

	private FloatingText CreatePooledItem() => Instantiate(_textPrefab, transform);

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
