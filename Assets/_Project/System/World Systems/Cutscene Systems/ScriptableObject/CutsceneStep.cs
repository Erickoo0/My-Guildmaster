using System;
using System.Collections;
using UnityEngine;
/// <summary>
/// Runtime context passed to every <see cref="CutsceneStep"/> during playback,
/// exposing shared references to the active <see cref="CutsceneManager"/>, player controller, and camera pan target.
/// </summary>
public class CutsceneContext
{

	public CutsceneContext(CutsceneManager manager, ControllerPlayer player, Transform cameraTarget)
	{
		Manager = manager;
		Player = player;
		CameraTarget = cameraTarget;
	}
	public CutsceneManager Manager { get; }
	public ControllerPlayer Player { get; }
	public Transform CameraTarget { get; }

	/// <summary>
	/// Tracks whether any camera step has redirected Cinemachine away from the player during this cutscene.
	/// </summary>
	public bool IsCameraRedirected { get; set; }
}

/// <summary>
/// Polymorphic base class for individual steps inside a <see cref="CutsceneSequenceSo"/>.
/// Add concrete subclasses marked with <see cref="SerializableAttribute"/> to expose them in the SubclassSelector dropdown.
/// </summary>
[Serializable]
public abstract class CutsceneStep
{
	/// <summary>
	/// Executes this cutscene step sequentially as a coroutine.
	/// </summary>
	public abstract IEnumerator Execute(CutsceneContext context);
}
