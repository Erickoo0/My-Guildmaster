using UnityEngine;
using UnityEngine.Pool;
/// <summary>
/// Fades out a single pooled afterimage ghost sprite while respecting <see cref="PauseManager"/>.
/// </summary>
[RequireComponent(typeof(SpriteRenderer))]
public class AfterImage : MonoBehaviour
{
	[Header("Settings")]
	[SerializeField, Min(0.01f)] private float _fadeSpeed = 4.5f;

	private Color _currentColor;
	private bool _isReleased;
	private IObjectPool<AfterImage> _pool;
	private SpriteRenderer _spriteRenderer;

	#region PUBLIC_API

	/// <summary>
	/// Initializes this afterimage with the source sprite, world position, tint, and pool reference.
	/// </summary>
	public void Initialize(Sprite sprite, Vector3 position, Color tintColor, float startingAlpha, IObjectPool<AfterImage> pool)
	{
		CacheSpriteRenderer();

		_pool = pool;
		_isReleased = false;
		_currentColor = new Color(tintColor.r, tintColor.g, tintColor.b, Mathf.Clamp01(startingAlpha));
		transform.position = position;

		if (_spriteRenderer != null)
		{
			_spriteRenderer.sprite = sprite;
			_spriteRenderer.color = _currentColor;
		}
	}

	#endregion

	#region LIFECYCLE

	private void Awake() => CacheSpriteRenderer();

	private void Update()
	{
		if (PauseManager.IsGamePaused || _isReleased)
			return;

		float safeFadeSpeed = Mathf.Max(0.01f, _fadeSpeed);
		_currentColor.a = Mathf.Max(0f, _currentColor.a - safeFadeSpeed*Time.deltaTime);

		if (_spriteRenderer != null)
			_spriteRenderer.color = _currentColor;

		if (_currentColor.a <= 0f)
			ReleaseToPool();
	}

	#endregion

	#region HELPERS

	private void CacheSpriteRenderer()
	{
		if (_spriteRenderer == null)
			_spriteRenderer = GetComponent<SpriteRenderer>();
	}

	private void ReleaseToPool()
	{
		if (_isReleased)
			return;

		_isReleased = true;

		if (_pool != null)
			_pool.Release(this);
		else
			Destroy(gameObject);
	}

	#endregion
}
