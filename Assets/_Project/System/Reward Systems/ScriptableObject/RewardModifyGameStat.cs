using System;
using UnityEngine;
/// <summary>
/// Reward that increments a tracked integer game stat silently via <see cref="GameFlagManager"/>.
/// </summary>
[Serializable]
public class RewardModifyGameStat : Reward
{
	[SerializeField] private GameStatSo _stat;
	[SerializeField] private int _delta = 1;

	public override bool ShowInUI => false; // Dont show game stat changes in RewardBundle UI

	public override bool TryApply(RewardGrantContext context, out RewardDisplayEntry displayEntry)
	{
		displayEntry = default;
		if (_stat == null || GameFlagManager.Instance == null)
			return false;

		GameFlagManager.Instance.IncrementGameStat(_stat, _delta);
		return true;
	}
}
