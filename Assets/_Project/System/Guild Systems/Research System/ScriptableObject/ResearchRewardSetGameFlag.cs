using System;
using UnityEngine;
/// <summary>
/// Research reward that sets a boolean game flag via <see cref="GameFlagManager"/>.
/// </summary>
[Serializable]
public class ResearchRewardSetGameFlag : ResearchReward
{
	[SerializeField] private GameFlagSo _flag;
	[SerializeField] private bool _state = true;

	public override void ApplyReward()
	{
		if (GameFlagManager.Instance == null || _flag == null)
			return;

		GameFlagManager.Instance.SetGameFlag(_flag, _state);
	}
}
