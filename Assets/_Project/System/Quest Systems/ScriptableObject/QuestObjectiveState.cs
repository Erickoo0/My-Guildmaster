using System;
using UnityEngine;
/// <summary>
/// State-based quest objective satisfied whenever its configured <see cref="Requirement"/> is met.
/// </summary>
[Serializable]
public class QuestObjectiveState : QuestObjectiveBase
{
	[SerializeReference, SubclassSelector] public Requirement requirement;

	public override bool IsCountBased => false;
	public override int RequiredAmount => -1;

	public override bool IsConditionMet() => requirement != null && requirement.IsMet();

	public override bool IsComplete(int currentProgress) => IsConditionMet();

	public override string GetProgressText(int currentProgress) =>
		requirement != null ? requirement.GetProgressText() : "Incomplete";
}
