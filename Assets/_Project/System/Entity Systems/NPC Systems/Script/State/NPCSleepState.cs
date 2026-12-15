using System;
using System.Collections.Generic;
/// <summary>
/// Navigates the NPC between the POIs configured in NpcScheduleData.SleepPOIList.
/// </summary>
[Serializable]
public class NPCSleepState : BaseNPCSleepState
{
	protected override List<string> GetTargetPOIList() => controller.NpcScheduleData.SleepPOIList;
}
