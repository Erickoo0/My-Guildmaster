using System;
using UnityEngine;
/// <summary>
/// Plays a <see cref="SoundCueSo"/> through <see cref="AudioManager"/>.
/// </summary>
[Serializable]
public class EffectPlaySfx : Effect
{
	[Header("Audio Settings")]
	[field: SerializeField] public SoundCueSo SoundCue { get; private set; }

	/// <summary>
	/// Plays the configured SoundCueSo when AudioManager is available
	/// </summary>
	public override bool Execute(EffectPayload payload)
	{
		if (SoundCue == null || AudioManager.Instance == null)
			return false;

		AudioManager.Instance.PlaySfx(SoundCue);
		return true;
	}

	public override Effect Clone()
	{
		return new EffectPlaySfx
		{
			SoundCue = SoundCue
		};
	}
}
