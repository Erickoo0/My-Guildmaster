using System;
using System.Collections;
using UnityEngine;
/// <summary>
/// Cutscene step that warps an NPC (looked up via <see cref="NPCRegistry"/>) to a <see cref="PointOfInterest"/>
/// and optionally holds them in place until the cutscene finishes so they do not wander off mid-pan.
/// Tip: When moving NPCs between zones, teleport them BEFORE flipping zone-leaving GameFlags so LocationRouter stays clean.
/// </summary>
[Serializable]
public class CutsceneStepTeleportNpc : CutsceneStep
{
	[HierarchySelector(typeof(NPCController))]
	[SerializeField] private string _npcEntityID;

	[HierarchySelector(typeof(PointOfInterest))]
	[SerializeField] private string _targetPOI;

	[Tooltip("Freezes NPC AI wandering at the target POI until the cutscene finishes, then smoothly resumes schedules/overrides.")]
	[SerializeField] private bool _holdInPlaceUntilCutsceneEnds = true;

	public override IEnumerator Execute(CutsceneContext context)
	{
		// 1. Resolve NPC and destination POI from runtime registries
		NPCController npc = NPCRegistry.GetNpcByID(_npcEntityID);
		if (npc == null)
			yield break;

		PointOfInterest destination = POIRegistry.GetPOIByID(_targetPOI);
		if (destination == null)
			yield break;

		// 2. Warp the NPC and optionally register them with CutsceneManager for automatic release on completion
		npc.TeleportToPOI(destination, holdInPlace: _holdInPlaceUntilCutsceneEnds);

		if (_holdInPlaceUntilCutsceneEnds && context != null && context.Manager != null)
			context.Manager.RegisterHeldNpc(npc);

		yield break;
	}
}
