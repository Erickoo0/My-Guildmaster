using System;
using UnityEngine;
/// <summary>
/// Reward that sets a boolean game flag silently via <see cref="GameFlagManager"/>.
/// </summary>
[Serializable]
public class RewardSetGameFlag : Reward
{
	[SerializeField] private GameFlagSo _flag;
	[SerializeField] private bool _state = true;

	public override bool IsReapplicableOnLoad => true;
	public override bool ShowInUI => false; // Don't show game flags in the rewards ui

	public override bool TryApply(RewardGrantContext context, out RewardDisplayEntry displayEntry)
	{
		displayEntry = default;
		if (_flag == null || GameFlagManager.Instance == null)
			return false;

		GameFlagManager.Instance.SetGameFlag(_flag, _state);
		return true;
	}
}
