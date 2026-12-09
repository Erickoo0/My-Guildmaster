using TMPro;
using UnityEngine;
/// <summary>
/// Manages an entity's world-space spell cast progress bar.
/// </summary>
public class CastBar : MonoBehaviour
{
	[Header("References")]
	[SerializeField] private GameObject castBarPrefab;
	[SerializeField] private Vector3 offset = new Vector3(0f, 3f, 0f);

	private GameObject _castBarInstance;
	private TextMeshProUGUI _castText;
	private float _currentCastTime;
	private bool _isCasting;
	private float _maxCastTime;
	private ProgressBar _progressBarRef;
	private SpriteRenderer _spriteRenderer;

	#region HELPERS

	private void SpawnCastBar()
	{
		Transform parentTransform = _spriteRenderer != null ? _spriteRenderer.transform : transform;
		_castBarInstance = Instantiate(castBarPrefab, parentTransform);
		_castBarInstance.transform.localPosition = offset;

		_progressBarRef = _castBarInstance.GetComponent<ProgressBar>();
		if (_progressBarRef == null)
			_progressBarRef = _castBarInstance.GetComponentInChildren<ProgressBar>();

		_castText = _castBarInstance.GetComponentInChildren<TextMeshProUGUI>();
	}

	#endregion

	#region LIFECYCLE

	private void Awake()
	{
		_spriteRenderer = GetComponentInChildren<SpriteRenderer>();

		if (_progressBarRef == null && castBarPrefab != null)
			SpawnCastBar();

		HideBar();
	}

	private void Update()
	{
		if (PauseManager.IsGamePaused || !_isCasting || _progressBarRef == null)
			return;

		_currentCastTime += Time.deltaTime;

		float remainingTime = Mathf.Max(0f, _maxCastTime - _currentCastTime);
		float progress = Mathf.Min(_currentCastTime, _maxCastTime);

		_progressBarRef.SetValues(progress, _maxCastTime, string.Empty);
		if (_castText != null)
			_castText.text = $"{remainingTime:F1}s";

		if (_currentCastTime >= _maxCastTime)
			_isCasting = false;
	}

	private void OnDisable()
	{
		StopCast();
	}

	#endregion

	#region CAST_BAR_CONTROL

	/// <summary>
	/// Shows the cast bar and automatically ticks progress over <paramref name="castDuration"/> seconds.
	/// </summary>
	public void BeginCast(float castDuration, string spellName = "")
	{
		if (_castBarInstance == null || _progressBarRef == null || castDuration <= 0f)
			return;

		_maxCastTime = castDuration;
		_currentCastTime = 0f;
		_isCasting = true;

		_castBarInstance.SetActive(true);
		_progressBarRef.SetValues(0f, _maxCastTime, string.Empty);

		if (_castText != null)
			_castText.text = $"{_maxCastTime:F1}s";
	}

	/// <summary>
	/// Stops active casting and hides the cast bar.
	/// </summary>
	public void StopCast()
	{
		_isCasting = false;
		if (_castBarInstance != null)
			_castBarInstance.SetActive(false);
	}

	/// <summary>
	/// Shows the cast bar in manual progress mode (stopping any active automatic cast tick).
	/// </summary>
	public void ShowBar(float maxCastTime, string spellName = "")
	{
		if (_castBarInstance == null || _progressBarRef == null)
			return;

		_isCasting = false;
		_castBarInstance.SetActive(true);
		_progressBarRef.SetValues(0f, maxCastTime, spellName);
	}

	/// <summary>
	/// Manually updates bar fill and optional label text.
	/// </summary>
	public void UpdateProgress(float currentTime, float maxCastTime, string timeText = "")
	{
		if (_progressBarRef == null)
			return;

		_progressBarRef.SetValues(currentTime, maxCastTime, string.Empty);
		if (_castText != null)
			_castText.text = timeText;
	}

	/// <summary>
	/// Hides the cast bar and clears active cast state.
	/// </summary>
	public void HideBar()
	{
		StopCast();
	}

	#endregion
}
