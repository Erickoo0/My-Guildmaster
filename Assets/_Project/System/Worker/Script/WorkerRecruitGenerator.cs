using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

/// <summary>
/// Generates recruitable workers using a WorkerGenerationProfile.
/// Rolls unique IDs, names, portraits, and randomized stats within configured bounds.
/// </summary>
public class WorkerRecruitGenerator
{
	private readonly WorkerGenerationProfile _workerGenerationProfile;

	// Constructor
	public WorkerRecruitGenerator(WorkerGenerationProfile workerGenerationProfile)
	{
		_workerGenerationProfile = workerGenerationProfile;
	}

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
	/// Generates a single worker recruit with randomized identity and stats.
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

		// 2. Roll worker stats within inclusive profile ranges
		int skillLevel = Random.Range(_workerGenerationProfile.SkillLevelMin, _workerGenerationProfile.SkillLevelMax + 1);
		int maintenanceLevel = Random.Range(_workerGenerationProfile.MaintenanceLevelMin, _workerGenerationProfile.MaintenanceLevelMax + 1);
		int salary = Random.Range(_workerGenerationProfile.SalaryMin, _workerGenerationProfile.SalaryMax + 1);
		int sustenanceRequiredPerDay = Random.Range(_workerGenerationProfile.SustenanceRequiredPerDayMin, _workerGenerationProfile.SustenanceRequiredPerDayMax + 1);

		// 3. Construct and return the new worker instance
		return new WorkerHired(workerID, workerName, workerPortrait, skillLevel, maintenanceLevel, salary, sustenanceRequiredPerDay);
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
}
