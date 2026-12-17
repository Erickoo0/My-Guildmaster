using System;
using System.Collections;
using UnityEngine;
/// <summary>
/// Cutscene step that rotates an NPC in place to face either a fixed cardinal <see cref="FacingDirection"/>
/// or automatically face toward the player's current position.
/// </summary>
[Serializable]
public class CutsceneStepNpcFaceDirection : CutsceneStep
{
	[HierarchySelector(typeof(NPCController))]
	[SerializeField] private string _npcEntityID;

	[Tooltip("When enabled, automatically turns the NPC toward the player instead of using Facing Direction.")]
	[SerializeField] private bool _facePlayer = false;

	[SerializeField] private FacingDirection _facingDirection = FacingDirection.Down;

	public override IEnumerator Execute(CutsceneContext context)
	{
		// 1. Resolve the target NPC from NPCRegistry
		NPCController npc = NPCRegistry.GetNpcByID(_npcEntityID);
		if (npc == null || npc.EntityAnimator == null)
			yield break;

		// 2. Turn toward the player if requested; otherwise apply the configured cardinal direction
		if (_facePlayer && context != null && context.Player != null)
		{
			Vector2 directionToPlayer = (Vector2)context.Player.transform.position - (Vector2)npc.transform.position;
			npc.EntityAnimator.FaceDirection(directionToPlayer);
		} else
		{
			npc.EntityAnimator.FaceDirection(_facingDirection);
		}

		yield break;
	}
}
