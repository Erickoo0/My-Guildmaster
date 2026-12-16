using System;
using System.Collections.Generic;
/// <summary>
/// Navigates the NPC between the POIs configured in NpcScheduleData.HobbyPOIList.
/// </summary>
[Serializable]
public class NPCHobbyState : BaseNPCHobbyState
{
	protected override List<string> GetTargetPOIList() => controller.NpcScheduleData.HobbyPOIList;
}
