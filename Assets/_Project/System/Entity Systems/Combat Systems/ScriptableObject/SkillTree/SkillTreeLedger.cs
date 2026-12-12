using System;
using System.Collections.Generic;
using UnityEngine;
/// <summary>
/// Runtime and save-data record holding a player's allocated SkillPoints for a single skill's SkillTree.
/// </summary>
[Serializable]
public class SkillTreeLedger
{
	[SerializeField] private string _skillDataID;
	[SerializeField] private List<SkillNodeAllocation> _allocations = new List<SkillNodeAllocation>();

	public SkillTreeLedger(string skillDataID)
	{
		_skillDataID = skillDataID;
		_allocations = new List<SkillNodeAllocation>();
	}

	public string SkillDataID => _skillDataID;
	public IReadOnlyList<SkillNodeAllocation> Allocations => _allocations;

	#region HELPERS

	private SkillNodeAllocation GetSkillNodeAllocation(string skillNodeID)
	{
		if (string.IsNullOrWhiteSpace(skillNodeID) || _allocations == null)
			return null;

		foreach (SkillNodeAllocation allocation in _allocations)
		{
			if (allocation != null && allocation.SkillNodeID == skillNodeID)
				return allocation;
		}

		return null;
	}

	#endregion

	#region QUERIES

	/// <summary>
	/// Returns the number of SkillPoints allocated to a SkillNode (0 if not allocated).
	/// </summary>
	public int GetAllocatedSkillPoints(string skillNodeID)
	{
		SkillNodeAllocation allocation = GetSkillNodeAllocation(skillNodeID);
		return allocation != null ? allocation.AllocatedSkillPoints : 0;
	}

	public bool HasAnyPoints(string skillNodeID) => GetAllocatedSkillPoints(skillNodeID) > 0;

	/// <summary>
	/// Returns the sum of all allocated SkillPoints across this tree's ledger.
	/// </summary>
	public int GetTotalAllocatedSkillPoints()
	{
		int total = 0;
		if (_allocations == null) return total;

		foreach (SkillNodeAllocation allocation in _allocations)
		{
			if (allocation != null)
				total += allocation.AllocatedSkillPoints;
		}

		return total;
	}

	#endregion

	#region POINT_OPERATIONS

	/// <summary>
	/// Sets the allocated points for a SkillNode. Values <= 0 remove the entry to keep save data compact.
	/// </summary>
	public void SetAllocatedSkillPoints(string skillNodeID, int value)
	{
		if (string.IsNullOrWhiteSpace(skillNodeID)) return;

		// Ensure deserialized ledgers always have a valid list
		_allocations ??= new List<SkillNodeAllocation>();

		// 1. Clamp negative values to 0 and look up any existing allocation
		value = Mathf.Max(0, value);
		SkillNodeAllocation allocation = GetSkillNodeAllocation(skillNodeID);

		// 2. Remove entries dropped to 0
		if (value <= 0)
		{
			if (allocation != null)
				_allocations.Remove(allocation);
			return;
		}

		// 3. Create or update the allocation record
		if (allocation == null)
			_allocations.Add(new SkillNodeAllocation(skillNodeID, value));
		else
			allocation.SetAllocatedSkillPoints(value);
	}

	/// <summary>
	/// Increments a SkillNode's allocated points by 1. Caller should validate prerequisites and caps via SkillTree.
	/// </summary>
	public void AddSkillPoint(string skillNodeID)
	{
		int currentPoints = GetAllocatedSkillPoints(skillNodeID);
		SetAllocatedSkillPoints(skillNodeID, currentPoints + 1);
	}

	/// <summary>
	/// Decrements a SkillNode's allocated points by 1. Caller should validate refund dependencies via SkillTree.
	/// </summary>
	public void RemoveSkillPoint(string skillNodeID)
	{
		int currentPoints = GetAllocatedSkillPoints(skillNodeID);
		SetAllocatedSkillPoints(skillNodeID, currentPoints - 1);
	}

	#endregion
}

/// <summary>
/// Serializable record pairing a SkillNode ID with its allocated point count.
/// </summary>
[Serializable]
public class SkillNodeAllocation
{
	[SerializeField] private string _skillNodeID;
	[SerializeField] private int _allocatedSkillPoints;

	public SkillNodeAllocation(string skillNodeID, int allocatedPoints)
	{
		_skillNodeID = skillNodeID;
		_allocatedSkillPoints = Mathf.Max(0, allocatedPoints);
	}

	public string SkillNodeID => _skillNodeID;
	public int AllocatedSkillPoints => _allocatedSkillPoints;

	public void SetAllocatedSkillPoints(int value) => _allocatedSkillPoints = Mathf.Max(0, value);
}
