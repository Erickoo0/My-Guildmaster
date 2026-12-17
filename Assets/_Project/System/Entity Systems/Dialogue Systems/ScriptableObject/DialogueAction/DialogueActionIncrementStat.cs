using System;
/// <summary>
/// Dialogue action that increments a tracked game stat via <see cref="GameFlagManager"/>.
/// </summary>
[Serializable]
public class DialogueActionIncrementStat : DialogueAction
{
	public GameStatSo statToIncrement;
	public int amount = 1;

	/// <summary>
	/// Increments the configured game stat by the configured amount.
	/// </summary>
	public override void Execute()
	{
		if (GameFlagManager.Instance == null || statToIncrement == null) return;
		GameFlagManager.Instance.IncrementGameStat(statToIncrement, amount);
	}
}
