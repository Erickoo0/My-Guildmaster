using UnityEngine;
/// <summary>
/// Inspector-configurable preset defining how a UI particle burst looks and moves.
/// </summary>
public struct UIParticleBurstPreset
{
	public Sprite[] ParticleSprites;

	public Color ColorMin;
	public Color ColorMax;

	[Min(1)] public int Count;
	[Min(1f)] public float ParticleSize;
	[Min(0f)] public float MinDistance;
	[Min(0f)] public float MaxDistance;
	[Tooltip("Adds an upward (positive) or downward (negative) push to every particle's target position.")]
	public float VerticalBias;
	[Min(0.01f)] public float MinLifetime;
	[Min(0.01f)] public float MaxLifetime;
}
