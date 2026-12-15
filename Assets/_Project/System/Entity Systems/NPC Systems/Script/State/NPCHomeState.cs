using System;
using System.Collections.Generic;
/// <summary>
/// Navigates the NPC between the POIs configured in NpcScheduleData.HomePOIList.
/// </summary>
[Serializable]
public class NPCHomeState : BaseNPCHomeState
{
	protected override List<string> GetTargetPOIList() => controller.NpcScheduleData.HomePOIList;
}
