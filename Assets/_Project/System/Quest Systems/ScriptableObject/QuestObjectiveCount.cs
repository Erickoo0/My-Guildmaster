using System;
using UnityEngine;
/// <summary>
/// Count-based quest objective requiring a target number of matching events (e.g., enemy kills) for <see cref="TargetID"/>.
/// </summary>
[Serializable]
public class QuestObjectiveCount : QuestObjectiveBase
{
	[SerializeField] private string targetID;
	[SerializeField, Min(1)] private int requiredAmount = 1;

	public override bool IsCountBased => true;
	public override string TargetID => targetID;
	public override int RequiredAmount => Mathf.Max(1, requiredAmount);

	public override bool IsComplete(int currentProgress) => currentProgress >= RequiredAmount;

	public override string GetProgressText(int currentProgress) =>
		$"{Mathf.Clamp(currentProgress, 0, RequiredAmount)} / {RequiredAmount}";
}
