using System;
using System.Collections.Generic;
using UnityEngine;
/// <summary>
/// Reusable bundle of polymorphic <see cref="Reward"/> entries
/// with an optional toggle to display the Reward Menu UI.
/// Embed in <see cref="QuestSo"/>, <see cref="ResearchNode"/>, and <see cref="DialogueActionGrantRewards"/>.
/// </summary>
[Serializable]
public class RewardBundle
{
	[SerializeReference, SubclassSelector]
	public List<Reward> RewardsList = new List<Reward>();
	public bool ShowRewardMenu = true;
	public string RewardMenuTitle;

	/// <summary>
	/// Is there any actual rewards in the rewards list?
	/// </summary>
	public bool HasRewards
	{
		get
		{
			if (RewardsList == null || RewardsList.Count == 0)
				return false;

			for (int i = 0; i < RewardsList.Count; i++)
				if (RewardsList[i] != null)
					return true;

			return false;
		}
	}
}
