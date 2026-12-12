using System;
using UnityEngine;
/// <summary>
/// Runtime configuration data defining how a UI particle burst looks and moves.
/// </summary>
[Serializable]
public struct UIParticleBurstPreset
{
	public Sprite[] ParticleSprites;

	public Color ColorMin;
	public Color ColorMax;

	[Min(1)] public int Count;
	[Min(1f)] public float ParticleSize;
	[Min(0f)] public float MinDistance;
	[Min(0f)] public float MaxDistance;
	[Tooltip("Adds an upward (positive) or downward (negative) push to every particle's target Position.")]
	public float VerticalBias;
	[Min(0.01f)] public float MinLifetime;
	[Min(0.01f)] public float MaxLifetime;
	[Min(0.01f)] public float StartScale;
	[Min(0f)] public float EndScale;

	/// <summary>
	/// Returns a calm, warm sparkle preset used when no ScriptableObject preset is assigned.
	/// </summary>
	public static UIParticleBurstPreset CreateDefault()
	{
		return new UIParticleBurstPreset
		{
			ColorMin = new Color(1f, 0.94f, 0.72f, 1f),
			ColorMax = Color.white,
			Count = 7,
			ParticleSize = 16f,
			MinDistance = 35f,
			MaxDistance = 85f,
			VerticalBias = 15f,
			MinLifetime = 0.35f,
			MaxLifetime = 0.55f,
			StartScale = 1f,
			EndScale = 0.25f
		};
	}

	/// <summary>
	/// Returns a subtle red/amber feedback preset used for denied or invalid actions when no error preset asset is assigned.
	/// </summary>
	public static UIParticleBurstPreset CreateErrorDefault()
	{
		return new UIParticleBurstPreset
		{
			ColorMin = new Color(0.95f, 0.35f, 0.32f, 1f),
			ColorMax = new Color(1f, 0.68f, 0.52f, 1f),
			Count = 5,
			ParticleSize = 12f,
			MinDistance = 20f,
			MaxDistance = 55f,
			VerticalBias = 0f,
			MinLifetime = 0.25f,
			MaxLifetime = 0.4f,
			StartScale = 0.9f,
			EndScale = 0.2f
		};
	}
}

/// <summary>
/// Reusable ScriptableObject asset defining a shared UI particle burst preset
/// that can be referenced across buttons and menus for consistent tuning.
/// </summary>
[CreateAssetMenu(fileName = "UI_ParticleBurstPreset", menuName = "UI/Particle Burst Preset")]
public class UIParticleBurstPresetSo : ScriptableObject
{
	[Header("Visuals")]
	[SerializeField] private Sprite[] _particleSprites;
	[SerializeField] private Color _colorMin = new Color(1f, 0.94f, 0.72f, 1f);
	[SerializeField] private Color _colorMax = Color.white;
	[SerializeField, Min(1)] private int _count = 7;
	[SerializeField, Min(1f)] private float _particleSize = 16f;

	[Header("Motion")]
	[SerializeField, Min(0f)] private float _minDistance = 35f;
	[SerializeField, Min(0f)] private float _maxDistance = 85f;
	[Tooltip("Adds an upward (positive) or downward (negative) push to every particle's target Position.")]
	[SerializeField] private float _verticalBias = 15f;

	[Header("Lifetime & Scale")]
	[SerializeField, Min(0.01f)] private float _minLifetime = 0.35f;
	[SerializeField, Min(0.01f)] private float _maxLifetime = 0.55f;
	[SerializeField, Min(0.01f)] private float _startScale = 1f;
	[SerializeField, Min(0f)] private float _endScale = 0.25f;

#if UNITY_EDITOR
	private void OnValidate()
	{
		_count = Mathf.Max(1, _count);
		_particleSize = Mathf.Max(1f, _particleSize);
		_minDistance = Mathf.Max(0f, _minDistance);
		_maxDistance = Mathf.Max(_minDistance, _maxDistance);
		_minLifetime = Mathf.Max(0.01f, _minLifetime);
		_maxLifetime = Mathf.Max(_minLifetime, _maxLifetime);
		_startScale = Mathf.Max(0.01f, _startScale);
		_endScale = Mathf.Max(0f, _endScale);
	}
#endif

	/// <summary>
	/// Converts this ScriptableObject's static configuration into a runtime burst preset struct.
	/// </summary>
	public UIParticleBurstPreset ToPreset()
	{
		return new UIParticleBurstPreset
		{
			ParticleSprites = _particleSprites,
			ColorMin = _colorMin,
			ColorMax = _colorMax,
			Count = _count,
			ParticleSize = _particleSize,
			MinDistance = _minDistance,
			MaxDistance = _maxDistance,
			VerticalBias = _verticalBias,
			MinLifetime = _minLifetime,
			MaxLifetime = _maxLifetime,
			StartScale = _startScale,
			EndScale = _endScale
		};
	}
}
