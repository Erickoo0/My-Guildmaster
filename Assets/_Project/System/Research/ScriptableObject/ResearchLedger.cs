using System;
using System.Collections.Generic;
using UnityEngine;
/// <summary>
/// Runtime/save data holding unlocked ResearchNode IDs and active research progress for a ResearchTree.
/// </summary>
[Serializable]
public class ResearchLedger
{
	[SerializeField] private string _researchTreeID;
	[SerializeField] private List<string> _unlockedResearchNodeIDs = new List<string>();
	[SerializeField] private string _activeResearchNodeID;
	[SerializeField] private float _currentResearchProgress;

	#region CONSTRUCTORS

	/// <summary>
	/// Initializes a new ledger associated with <paramref name="researchTreeID"/>.
	/// </summary>
	public ResearchLedger(string researchTreeID)
	{
		_researchTreeID = researchTreeID;
		_unlockedResearchNodeIDs = new List<string>();
	}

	#endregion

	public string ResearchTreeID => _researchTreeID;
	public IReadOnlyList<string> UnlockedResearchNodeIDs => _unlockedResearchNodeIDs;
	public string ActiveResearchNodeID => _activeResearchNodeID;
	public float CurrentResearchProgress => _currentResearchProgress;
	public bool IsResearching => !string.IsNullOrWhiteSpace(_activeResearchNodeID);

	#region PUBLIC_API

	/// <summary>
	/// Sets the active research node and resets accumulated progress to zero.
	/// </summary>
	public void SetActiveResearch(string researchNodeID)
	{
		if (string.IsNullOrWhiteSpace(researchNodeID))
			return;

		_activeResearchNodeID = researchNodeID;
		_currentResearchProgress = 0f;
	}

	/// <summary>
	/// Advances the active research progress timer by <paramref name="deltaTime"/>.
	/// </summary>
	public void AddResearchProgress(float deltaTime)
	{
		if (!IsResearching || deltaTime <= 0f)
			return;

		_currentResearchProgress += deltaTime;
	}

	/// <summary>
	/// Clears the currently active research node and resets progress.
	/// </summary>
	public void ClearActiveResearch()
	{
		_activeResearchNodeID = null;
		_currentResearchProgress = 0f;
	}

	/// <summary>
	/// Checks if the given ResearchNode has been unlocked.
	/// </summary>
	public bool CheckResearchNodeUnlocked(string researchNodeID)
	{
		if (string.IsNullOrWhiteSpace(researchNodeID) || _unlockedResearchNodeIDs == null)
			return false;

		return _unlockedResearchNodeIDs.Contains(researchNodeID);
	}

	/// <summary>
	/// Marks a ResearchNode as unlocked in the ledger.
	/// </summary>
	public void UnlockResearchNode(string researchNodeID)
	{
		if (string.IsNullOrWhiteSpace(researchNodeID))
			return;

		if (_unlockedResearchNodeIDs == null)
			_unlockedResearchNodeIDs = new List<string>();

		if (_unlockedResearchNodeIDs.Contains(researchNodeID))
			return;

		_unlockedResearchNodeIDs.Add(researchNodeID);
	}

	/// <summary>
	/// Returns the total number of unlocked research nodes recorded in this ledger.
	/// </summary>
	public int GetTotalUnlockedResearchNodes()
	{
		if (_unlockedResearchNodeIDs == null)
			return 0;

		return _unlockedResearchNodeIDs.Count;
	}

	#endregion
}
