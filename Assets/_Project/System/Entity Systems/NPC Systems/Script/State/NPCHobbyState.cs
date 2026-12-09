using System;
using System.Collections.Generic;
/// <summary>
/// Navigates the NPC between the POIs configured in NpcScheduleData.HobbyPOIList.
/// </summary>
[Serializable]
public class NPCHobbyState : BaseNPCHobbyState
{
	protected override List<string> GetPOITargetIDs() => controller.NpcScheduleData.HobbyPOIList;
}
