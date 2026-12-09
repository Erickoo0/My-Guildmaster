using System;
/// <summary>
/// Dialogue action that sets a boolean game flag via <see cref="GameFlagManager"/>.
/// </summary>
[Serializable]
public class DialogueActionSetGameFlag : DialogueAction
{
	public GameFlagSo flagToSet;
	public bool stateToSet;

	/// <summary>
	/// Sets the configured game flag to the configured boolean state.
	/// </summary>
	public override void Execute()
	{
		if (GameFlagManager.Instance == null || flagToSet == null) return;
		GameFlagManager.Instance.SetGameFlag(flagToSet, stateToSet);
	}
}
