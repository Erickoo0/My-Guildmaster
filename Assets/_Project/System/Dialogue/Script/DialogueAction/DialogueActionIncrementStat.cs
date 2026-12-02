using System;
/// <summary>
/// Dialogue action that increments a tracked game stat via <see cref="GameFlagManager"/>.
/// </summary>
[Serializable]
public class DialogueActionIncrementStat : DialogueAction
{
	public FlagKeys.GameStat statToIncrement;
	public int amount = 1;

	public override void Execute()
	{
		if (GameFlagManager.Instance == null) return;
		GameFlagManager.Instance.IncrementGameStat(statToIncrement, amount);
	}
}
