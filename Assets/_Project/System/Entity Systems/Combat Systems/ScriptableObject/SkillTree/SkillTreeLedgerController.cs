using System.Collections.Generic;
using UnityEngine;
/// <summary>
/// Singleton registry holding all player SkillTreeLedgers and handling save/load persistence.
/// </summary>
public class SkillTreeLedgerController : MonoBehaviour, ISaveable
{
	[Header("Ledger Data")]
	[SerializeField] private List<SkillTreeLedger> _skillTreeLedgers = new List<SkillTreeLedger>();

	public static SkillTreeLedgerController Instance { get; private set; }
	public IReadOnlyList<SkillTreeLedger> SkillTreeLedgers => _skillTreeLedgers;
	public int LoadPriority => 20;

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void ResetStatics()
	{
		Instance = null;
	}

	#region LIFECYCLE

	private void Awake()
	{
		if (Instance != null && Instance != this)
		{
			Destroy(gameObject);
			return;
		}

		Instance = this;
	}

	private void OnDestroy()
	{
		if (Instance == this)
			Instance = null;
	}

	#endregion

	#region LEDGER_ACCESS

	/// <summary>
	/// Finds the SkillTreeLedger for the given SkillData ID, or creates one if missing.
	/// </summary>
	public SkillTreeLedger GetOrCreateSkillTreeLedger(string skillID)
	{
		if (string.IsNullOrWhiteSpace(skillID)) return null;

		SkillTreeLedger existing = GetSkillTreeLedger(skillID);
		if (existing != null) return existing;

		_skillTreeLedgers ??= new List<SkillTreeLedger>();
		SkillTreeLedger newLedger = new SkillTreeLedger(skillID);
		_skillTreeLedgers.Add(newLedger);
		return newLedger;
	}

	/// <summary>
	/// Finds the SkillTreeLedger for the given SkillData ID without creating one.
	/// </summary>
	public SkillTreeLedger GetSkillTreeLedger(string skillID)
	{
		if (string.IsNullOrWhiteSpace(skillID) || _skillTreeLedgers == null) return null;

		foreach (SkillTreeLedger ledger in _skillTreeLedgers)
		{
			if (ledger != null && ledger.SkillDataID == skillID)
				return ledger;
		}

		return null;
	}

	/// <summary>
	/// Returns the allocated point count for a specific node within a skill's ledger.
	/// </summary>
	public int GetAllocatedSkillPoints(string skillID, string skillNodeID)
	{
		SkillTreeLedger ledger = GetSkillTreeLedger(skillID);
		return ledger != null ? ledger.GetAllocatedSkillPoints(skillNodeID) : 0;
	}

	/// <summary>
	/// Sets the allocated points for a node in the given skill's ledger and notifies listeners.
	/// </summary>
	public void SetAllocatedPoints(string skillID, string skillNodeID, int skillPoints)
	{
		SkillTreeLedger ledger = GetOrCreateSkillTreeLedger(skillID);
		if (ledger == null) return;

		ledger.SetAllocatedSkillPoints(skillNodeID, skillPoints);
		EventBus.RequestSkillTreeLedgerChanged(skillID);
	}

	#endregion

	#region SAVE_LOAD

	/// <summary>
	/// Writes the current skill tree ledgers into the provided SaveData container.
	/// </summary>
	public void PopulateSaveData(SaveData saveData)
	{
		_skillTreeLedgers ??= new List<SkillTreeLedger>();
		if (saveData != null)
			saveData.SkillTreeLedgers = _skillTreeLedgers;
	}

	/// <summary>
	/// Restores skill tree ledgers from SaveData and notifies affected skills to recompile.
	/// </summary>
	public void LoadFromSaveData(SaveData saveData)
	{
		if (saveData == null)
			return;

		// 1. Collect all skill IDs from both old and newly loaded ledgers so cleared trees also recompile
		HashSet<string> affectedSkillIDs = new HashSet<string>();

		if (_skillTreeLedgers != null)
		{
			foreach (SkillTreeLedger oldLedger in _skillTreeLedgers)
			{
				if (oldLedger != null && !string.IsNullOrWhiteSpace(oldLedger.SkillDataID))
					affectedSkillIDs.Add(oldLedger.SkillDataID);
			}
		}

		// 2. Replace ledgers with loaded save data
		_skillTreeLedgers = saveData.SkillTreeLedgers ?? new List<SkillTreeLedger>();

		foreach (SkillTreeLedger loadedLedger in _skillTreeLedgers)
		{
			if (loadedLedger != null && !string.IsNullOrWhiteSpace(loadedLedger.SkillDataID))
				affectedSkillIDs.Add(loadedLedger.SkillDataID);
		}

		// 3. Notify active skill states to recompile their SkillDataInstances
		foreach (string skillID in affectedSkillIDs)
			EventBus.RequestSkillTreeLedgerChanged(skillID);
	}

	#endregion
}
