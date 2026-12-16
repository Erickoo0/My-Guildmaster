using System;
using System.Collections.Generic;
/// <summary>
/// Navigates the NPC between the POIs configured in NpcScheduleData.WorkPOIList (dynamically updated for assigned guild workers).
/// </summary>
[Serializable]
public class NPCWorkState : BaseNPCWorkState
{
	protected override List<string> GetTargetPOIList() => controller.NpcScheduleData.WorkPOIList;
}
