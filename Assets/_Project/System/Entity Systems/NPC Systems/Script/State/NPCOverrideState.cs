using System;
/// <summary>
/// Standard override state that stays active until its configured RequirementsList are no longer met.
/// </summary>
[Serializable]
public class NPCOverrideState : BaseNPCOverrideWanderState
{
	/// <summary>
	/// Updates movement and exits the override state once its RequirementsList are no longer satisfied.
	/// </summary>
	public override void Update()
	{
		base.Update();

		// Exit the override automatically once its RequirementsList stop being satisfied
		if (!EvaluateRequirements())
			FinishOverride();
	}
}
