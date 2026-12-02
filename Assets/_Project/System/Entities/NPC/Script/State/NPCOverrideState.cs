using System;
/// <summary>
/// Standard override state that stays active until its configured requirements are no longer met.
/// </summary>
[Serializable]
public class NPCOverrideState : BaseNPCOverrideWanderState
{
	public override void Update()
	{
		base.Update();

		// Exit the override automatically once its requirements stop being satisfied
		if (!EvaluateRequirements())
			FinishOverride();
	}
}
