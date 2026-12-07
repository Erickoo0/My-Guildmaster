using DG.Tweening;
using UnityEngine;
using UnityEngine.Pool;
using UnityEngine.UI;
/// <summary>
/// Manages lightweight pooled UI Image sprite bursts inside a Screen Space - Overlay Canvas.
/// </summary>
public class UIFeedbackParticleBurst : MonoBehaviour
{
	[Header("Default Presets")]
	[Tooltip("Fallback preset used for standard and success bursts when no override preset asset is provided.")]
	[SerializeField] private UIParticleBurstPresetSo _defaultSuccessPreset;
	[Tooltip("Fallback preset used for error and denied bursts when no override preset asset is provided.")]
	[SerializeField] private UIParticleBurstPresetSo _defaultErrorPreset;

	[Header("Pool Settings")]
	[SerializeField, Min(1)] private int _defaultPoolSize = 20;
	[SerializeField, Min(1)] private int _maxPoolSize = 80;
	private bool _isDestroying;

	private IObjectPool<Image> _particlePool;
	private Canvas _rootCanvas;

	public static UIFeedbackParticleBurst Instance { get; private set; }

	#region HELPERS

	private void LaunchParticle(Image particle, Vector3 screenPosition, UIParticleBurstPreset preset, int index, int totalCount)
	{
		RectTransform rectTransform = particle.rectTransform;

		// 1. Configure sprite, size, starting transform, and randomized color
		if (preset.ParticleSprites != null && preset.ParticleSprites.Length > 0)
			particle.sprite = preset.ParticleSprites[Random.Range(0, preset.ParticleSprites.Length)];
		else
			particle.sprite = null;

		float particleSize = Mathf.Max(1f, preset.ParticleSize);
		rectTransform.sizeDelta = new Vector2(particleSize, particleSize);
		rectTransform.position = screenPosition;
		rectTransform.localScale = Vector3.one*preset.StartScale;

		Color startColor = Color.Lerp(preset.ColorMin, preset.ColorMax, Random.value);
		startColor.a = 1f;
		particle.color = startColor;

		// 2. Spread particles evenly around a circle with gentle randomness so bursts never clump awkwardly
		float slice = 360f/totalCount;
		float baseAngle = slice*index;
		float jitterAngle = Random.Range(-slice*0.35f, slice*0.35f);
		float angleRad = (baseAngle + jitterAngle)*Mathf.Deg2Rad;

		float distance = Random.Range(preset.MinDistance, Mathf.Max(preset.MinDistance, preset.MaxDistance));
		float canvasScale = _rootCanvas != null && _rootCanvas.scaleFactor > 0f ? _rootCanvas.scaleFactor : 1f;
		Vector3 offset = new Vector3(
			Mathf.Cos(angleRad)*distance,
			Mathf.Sin(angleRad)*distance + preset.VerticalBias,
			0f
			)*canvasScale;

		float lifetime = Random.Range(preset.MinLifetime, Mathf.Max(preset.MinLifetime, preset.MaxLifetime));

		// 3. Animate outward travel, late fade-out, and soft shrink with DOTween
		bool hasReleased = false;
		DOTween.Sequence()
			.SetUpdate(true)
			.SetLink(particle.gameObject)
			.Join(rectTransform.DOMove(screenPosition + offset, lifetime).SetEase(Ease.OutCubic))
			.Join(rectTransform.DOScale(Vector3.one*preset.EndScale, lifetime).SetEase(Ease.InQuad))
			.Insert(lifetime*0.45f, particle.DOFade(0f, lifetime*0.55f).SetEase(Ease.InQuad))
			.OnComplete(() =>
			{
				if (hasReleased || _isDestroying || _particlePool == null)
					return;

				hasReleased = true;
				_particlePool.Release(particle);
			});
	}

	#endregion

	#region UNITY_LIFECYCLE

	private void Awake()
	{
		// 1. Enforce singleton instance
		if (Instance != null && Instance != this)
		{
			Destroy(gameObject);
			return;
		}

		Instance = this;

		// 2. Cache the root canvas so particle travel distances scale cleanly across screen resolutions
		Canvas parentCanvas = GetComponentInParent<Canvas>();
		_rootCanvas = parentCanvas != null ? parentCanvas.rootCanvas : null;

		// 3. Initialize the UI particle object pool
		int poolCapacity = Mathf.Max(1, _defaultPoolSize);
		int poolCapacityMax = Mathf.Max(poolCapacity, _maxPoolSize);

		_particlePool = new ObjectPool<Image>(
			createFunc: CreatePooledParticle,
			actionOnGet: OnTakeFromPool,
			actionOnRelease: OnReturnedToPool,
			actionOnDestroy: OnDestroyPoolObject,
			collectionCheck: false,
			defaultCapacity: poolCapacity,
			maxSize: poolCapacityMax
			);
	}

	private void OnDestroy()
	{
		_isDestroying = true;
		_particlePool?.Clear();

		if (Instance == this)
			Instance = null;
	}

	#endregion

	#region PUBLIC_API

	/// <summary>
	/// Plays the default success UI burst preset at <paramref name="screenPosition"/>.
	/// </summary>
	public void PlayDefaultBurst(Vector3 screenPosition)
	{
		UIParticleBurstPreset preset = _defaultSuccessPreset != null
			? _defaultSuccessPreset.ToPreset()
			: UIParticleBurstPreset.CreateDefault();

		PlayBurst(screenPosition, preset);
	}

	/// <summary>
	/// Plays the default error UI burst preset at <paramref name="screenPosition"/>.
	/// </summary>
	public void PlayDefaultErrorBurst(Vector3 screenPosition)
	{
		UIParticleBurstPreset preset = _defaultErrorPreset != null
			? _defaultErrorPreset.ToPreset()
			: UIParticleBurstPreset.CreateErrorDefault();

		PlayBurst(screenPosition, preset);
	}

	/// <summary>
	/// Plays a burst of pooled UI sprite particles at <paramref name="screenPosition"/> using <paramref name="presetSo"/>.
	/// Falls back to the default success preset if <paramref name="presetSo"/> is null.
	/// </summary>
	public void PlayBurst(Vector3 screenPosition, UIParticleBurstPresetSo presetSo)
	{
		if (presetSo == null)
		{
			PlayDefaultBurst(screenPosition);
			return;
		}

		PlayBurst(screenPosition, presetSo.ToPreset());
	}

	/// <summary>
	/// Plays a burst of pooled UI sprite particles at <paramref name="screenPosition"/> using <paramref name="preset"/>.
	/// </summary>
	public void PlayBurst(Vector3 screenPosition, UIParticleBurstPreset preset)
	{
		if (_particlePool == null || _isDestroying)
			return;

		int particleCount = Mathf.Max(1, preset.Count);

		for (int i = 0; i < particleCount; i++)
		{
			Image particle = _particlePool.Get();
			if (particle == null)
				continue;

			LaunchParticle(particle, screenPosition, preset, i, particleCount);
		}
	}

	#endregion

	#region POOLING

	private Image CreatePooledParticle()
	{
		// Create a minimal UI Image with raycastTarget disabled so particles never block clicks or hovers
		GameObject particleObject = new GameObject("UIParticle", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
		particleObject.transform.SetParent(transform, false);

		Image image = particleObject.GetComponent<Image>();
		image.raycastTarget = false;
		image.preserveAspect = true;

		return image;
	}

	private void OnTakeFromPool(Image particle)
	{
		if (particle == null)
			return;

		particle.gameObject.SetActive(true);
		particle.transform.SetAsLastSibling();
	}

	private void OnReturnedToPool(Image particle)
	{
		if (particle == null)
			return;

		particle.rectTransform.DOKill();
		particle.DOKill();
		particle.gameObject.SetActive(false);
	}

	private void OnDestroyPoolObject(Image particle)
	{
		if (particle == null)
			return;

		particle.rectTransform.DOKill();
		particle.DOKill();
		Destroy(particle.gameObject);
	}

	#endregion
}
