using System;
/// <summary>
/// Dialogue action that sets a boolean game flag via <see cref="GameFlagManager"/>.
/// </summary>
[Serializable]
public class DialogueActionSetGameFlag : DialogueAction
{
	public FlagKeys.GameFlag flagToSet;
	public bool stateToSet;

	public override void Execute()
	{
		if (GameFlagManager.Instance == null) return;
		GameFlagManager.Instance.SetGameFlag(flagToSet, stateToSet);
	}
}
