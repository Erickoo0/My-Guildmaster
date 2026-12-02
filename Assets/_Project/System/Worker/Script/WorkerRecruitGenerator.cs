using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

/// <summary>
/// Generates recruitable workers using a WorkerGenerationProfile.
/// Rolls unique IDs, names, portraits, stats, stat-correlated upkeep costs, specialties, and morale defaults.
/// </summary>
public class WorkerRecruitGenerator
{
	private readonly WorkerGenerationProfile _workerGenerationProfile;

	// Constructor
	public WorkerRecruitGenerator(WorkerGenerationProfile workerGenerationProfile)
	{
		_workerGenerationProfile = workerGenerationProfile;
	}

	#region RECRUIT_GENERATION

	/// <summary>
	/// Generates a pool of recruitable workers sized by the generation profile.
	/// </summary>
	public List<WorkerHired> GenerateRecruitPool()
	{
		// 1. Create the output recruit list and validate profile
		List<WorkerHired> recruitsList = new List<WorkerHired>();

		if (_workerGenerationProfile == null)
		{
			Debug.LogWarning("WorkerRecruitGenerator: No WorkerGenerationProfile assigned.");
			return recruitsList;
		}

		// 2. Generate recruits up to the configured pool size
		for (int i = 0; i < _workerGenerationProfile.RecruitPoolSize; i++)
			recruitsList.Add(GenerateRecruit());

		return recruitsList;
	}

	/// <summary>
	/// Generates a single worker recruit with randomized identity, stats, correlated costs, and specialty.
	/// </summary>
	public WorkerHired GenerateRecruit()
	{
		if (_workerGenerationProfile == null)
		{
			Debug.LogWarning("WorkerRecruitGenerator: No WorkerGenerationProfile assigned.");
			return null;
		}

		// 1. Roll identity fields
		string workerID = Guid.NewGuid().ToString();
		string workerName = GetRandomName();
		Sprite workerPortrait = GetRandomPortrait();

		// 2. Roll core worker stats within inclusive profile ranges
		int skillLevel = Random.Range(_workerGenerationProfile.SkillLevelMin, _workerGenerationProfile.SkillLevelMax + 1);
		int maintenanceLevel = Random.Range(_workerGenerationProfile.MaintenanceLevelMin, _workerGenerationProfile.MaintenanceLevelMax + 1);

		// 3. Roll stat-correlated hiring cost, daily salary, and daily sustenance with random variance
		int hireCost = RollHireCost(skillLevel);
		int salary = RollSalary(skillLevel);
		int sustenanceRequiredPerDay = RollSustenance(skillLevel);

		// 4. Roll a random specialty from the profile pool
		WorkerSpecialtySo specialty = GetRandomSpecialty();

		// 5. Construct and return the new worker instance with profile morale defaults
		return new WorkerHired(
			workerID,
			workerName,
			workerPortrait,
			skillLevel,
			maintenanceLevel,
			hireCost,
			salary,
			sustenanceRequiredPerDay,
			specialty,
			_workerGenerationProfile.StartingMorale,
			_workerGenerationProfile.MaxMorale
			);
	}

	#endregion

	#region RANDOMIZATION_HELPERS

	private int RollHireCost(int skillLevel)
	{
		int variance = Random.Range(-_workerGenerationProfile.HireCostVariance, _workerGenerationProfile.HireCostVariance + 1);
		int rawCost = _workerGenerationProfile.HireCostBase + (skillLevel - 1)*_workerGenerationProfile.HireCostPerSkillLevel + variance;
		return Mathf.Clamp(rawCost, _workerGenerationProfile.HireCostMin, _workerGenerationProfile.HireCostMax);
	}

	private int RollSalary(int skillLevel)
	{
		int variance = Random.Range(-_workerGenerationProfile.SalaryVariance, _workerGenerationProfile.SalaryVariance + 1);
		int rawSalary = _workerGenerationProfile.SalaryBase + (skillLevel - 1)*_workerGenerationProfile.SalaryPerSkillLevel + variance;
		return Mathf.Clamp(rawSalary, _workerGenerationProfile.SalaryMin, _workerGenerationProfile.SalaryMax);
	}

	private int RollSustenance(int skillLevel)
	{
		int variance = Random.Range(-_workerGenerationProfile.SustenanceVariance, _workerGenerationProfile.SustenanceVariance + 1);
		int scaledSustenance = Mathf.RoundToInt(_workerGenerationProfile.SustenanceBase + (skillLevel - 1)*_workerGenerationProfile.SustenancePerSkillLevel);
		int rawSustenance = scaledSustenance + variance;
		return Mathf.Clamp(rawSustenance, _workerGenerationProfile.SustenanceRequiredPerDayMin, _workerGenerationProfile.SustenanceRequiredPerDayMax);
	}

	private string GetRandomName()
	{
		// Fall back to a default label if either name pool is missing or empty
		if (_workerGenerationProfile.WorkerFirstNamePool == null || _workerGenerationProfile.WorkerFirstNamePool.Length == 0 ||
			_workerGenerationProfile.WorkerLastNamePool == null || _workerGenerationProfile.WorkerLastNamePool.Length == 0)
			return "Unnamed Worker";

		string firstName = _workerGenerationProfile.WorkerFirstNamePool[Random.Range(0, _workerGenerationProfile.WorkerFirstNamePool.Length)];
		string lastName = _workerGenerationProfile.WorkerLastNamePool[Random.Range(0, _workerGenerationProfile.WorkerLastNamePool.Length)];
		return $"{firstName} {lastName}";
	}

	private Sprite GetRandomPortrait()
	{
		if (_workerGenerationProfile.WorkerPortraitPool == null || _workerGenerationProfile.WorkerPortraitPool.Length == 0)
			return null;

		return _workerGenerationProfile.WorkerPortraitPool[Random.Range(0, _workerGenerationProfile.WorkerPortraitPool.Length)];
	}

	private WorkerSpecialtySo GetRandomSpecialty()
	{
		WorkerSpecialtySo[] specialtyPool = _workerGenerationProfile.SpecialtyPool;
		if (specialtyPool == null || specialtyPool.Length == 0)
			return null;

		// Collect non-null entries in case an Inspector array slot was left empty
		List<WorkerSpecialtySo> validSpecialties = new List<WorkerSpecialtySo>(specialtyPool.Length);
		for (int i = 0; i < specialtyPool.Length; i++)
		{
			if (specialtyPool[i] != null)
				validSpecialties.Add(specialtyPool[i]);
		}

		if (validSpecialties.Count == 0)
			return null;

		return validSpecialties[Random.Range(0, validSpecialties.Count)];
	}

	#endregion
}
