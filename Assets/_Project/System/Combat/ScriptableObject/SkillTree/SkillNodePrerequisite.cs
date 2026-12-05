using System;
using UnityEngine;
/// <summary>
/// Static blueprint representing one prerequisite dependency for a SkillNode.
/// </summary>
[Serializable]
public class SkillNodePrerequisite
{
	[SerializeField] private string _requiredSkillNodeID;

	[Min(1)]
	[SerializeField] private int _requiredSkillPoints = 1;

	public string RequiredSkillNodeID => _requiredSkillNodeID;
	public int RequiredSkillPoints => _requiredSkillPoints;

	/// <summary>
	/// Returns true when the required node has at least RequiredSkillPoints allocated in the ledger.
	/// </summary>
	public bool CheckRequiredSkillNodeIsMet(SkillTreeLedger ledger)
	{
		if (ledger == null) return false;
		if (string.IsNullOrWhiteSpace(_requiredSkillNodeID)) return true;

		return ledger.GetAllocatedSkillPoints(_requiredSkillNodeID) >= _requiredSkillPoints;
	}
}
