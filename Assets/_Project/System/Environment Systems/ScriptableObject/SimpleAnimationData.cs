using UnityEngine;
/// <summary>
/// ScriptableObject that stores sprite animation frames and playback frame rate.
/// </summary>
[CreateAssetMenu(fileName = "Simple Animation Data", menuName = "Environment/Animation Data")]
public class SimpleAnimationData : ScriptableObject
{
	[Header("Animation Settings")]
	public Sprite[] animationFrames;
	public float fps = 4f;
}
