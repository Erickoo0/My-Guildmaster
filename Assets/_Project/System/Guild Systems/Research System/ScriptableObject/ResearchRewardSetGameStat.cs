using System;
using UnityEngine;
/// <summary>
/// Research reward that modifies a tracked game stat via <see cref="GameFlagManager"/>.
/// </summary>
[Serializable]
public class ResearchRewardModifyGameStat : ResearchReward
{
	[SerializeField] private GameStatSo _stat;
	[SerializeField] private int _value;

	public ResearchRewardModifyGameStat()
	{
		// Additive stat increments should apply once on completion rather than re-incrementing on reload
		_isPersistent = false;
	}

	public override void ApplyReward()
	{
		if (GameFlagManager.Instance == null || _stat == null)
			return;

		GameFlagManager.Instance.IncrementGameStat(_stat, _value);
	}
}
