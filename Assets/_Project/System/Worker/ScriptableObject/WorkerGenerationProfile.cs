using UnityEngine;
/// <summary>
/// Static configuration profile for generating recruitable workers.
/// Defines recruit pool size, identity pools, stat ranges, upkeep scaling, specialties, and morale defaults.
/// </summary>
[CreateAssetMenu(fileName = "Worker_Generation_Profile", menuName = "Worker/Generation Profile")]
public class WorkerGenerationProfile : ScriptableObject
{
	[Header("Recruitment")]
	[field: SerializeField] public int RecruitPoolSize { get; private set; } = 3;

	[Header("Name Pool")]
	[field: SerializeField] public string[] WorkerFirstNamePool { get; private set; }
	[field: SerializeField] public string[] WorkerLastNamePool { get; private set; }

	[Header("Visuals")]
	[field: SerializeField] public Sprite[] WorkerPortraitPool { get; private set; }

	[Header("Skill Level")]
	[field: SerializeField] public int SkillLevelMin { get; private set; } = 1;
	[field: SerializeField] public int SkillLevelMax { get; private set; } = 5;

	[Header("Maintenance Level")]
	[field: SerializeField] public int MaintenanceLevelMin { get; private set; } = 1;
	[field: SerializeField] public int MaintenanceLevelMax { get; private set; } = 5;

	[Header("Hiring Cost")]
	[field: SerializeField] public int HireCostBase { get; private set; } = 25;
	[field: SerializeField] public int HireCostPerSkillLevel { get; private set; } = 15;
	[field: SerializeField] public int HireCostVariance { get; private set; } = 10;
	[field: SerializeField] public int HireCostMin { get; private set; } = 10;
	[field: SerializeField] public int HireCostMax { get; private set; } = 200;

	[Header("Salary")]
	[field: SerializeField] public int SalaryBase { get; private set; } = 5;
	[field: SerializeField] public int SalaryPerSkillLevel { get; private set; } = 3;
	[field: SerializeField] public int SalaryVariance { get; private set; } = 3;
	[field: SerializeField] public int SalaryMin { get; private set; } = 5;
	[field: SerializeField] public int SalaryMax { get; private set; } = 25;

	[Header("Upkeep")]
	[field: SerializeField] public int SustenanceBase { get; private set; } = 1;
	[field: SerializeField] public float SustenancePerSkillLevel { get; private set; } = 0.5f;
	[field: SerializeField] public int SustenanceVariance { get; private set; } = 1;
	[field: SerializeField] public int SustenanceRequiredPerDayMin { get; private set; } = 1;
	[field: SerializeField] public int SustenanceRequiredPerDayMax { get; private set; } = 5;

	[Header("Specialties")]
	[field: SerializeField] public WorkerSpecialtySo[] SpecialtyPool { get; private set; }

	[Header("Morale")]
	[field: SerializeField] public float StartingMorale { get; private set; } = 100f;
	[field: SerializeField] public float MaxMorale { get; private set; } = 100f;

#if UNITY_EDITOR
	private void OnValidate()
	{
		// Clamp recruitment, stat, upkeep, and morale bounds so min values never exceed max values
		RecruitPoolSize = Mathf.Max(0, RecruitPoolSize);

		SkillLevelMin = Mathf.Max(1, SkillLevelMin);
		SkillLevelMax = Mathf.Max(SkillLevelMin, SkillLevelMax);

		MaintenanceLevelMin = Mathf.Max(1, MaintenanceLevelMin);
		MaintenanceLevelMax = Mathf.Max(MaintenanceLevelMin, MaintenanceLevelMax);

		HireCostBase = Mathf.Max(0, HireCostBase);
		HireCostPerSkillLevel = Mathf.Max(0, HireCostPerSkillLevel);
		HireCostVariance = Mathf.Max(0, HireCostVariance);
		HireCostMin = Mathf.Max(0, HireCostMin);
		HireCostMax = Mathf.Max(HireCostMin, HireCostMax);

		SalaryBase = Mathf.Max(0, SalaryBase);
		SalaryPerSkillLevel = Mathf.Max(0, SalaryPerSkillLevel);
		SalaryVariance = Mathf.Max(0, SalaryVariance);
		SalaryMin = Mathf.Max(0, SalaryMin);
		SalaryMax = Mathf.Max(SalaryMin, SalaryMax);

		SustenanceBase = Mathf.Max(0, SustenanceBase);
		SustenancePerSkillLevel = Mathf.Max(0f, SustenancePerSkillLevel);
		SustenanceVariance = Mathf.Max(0, SustenanceVariance);
		SustenanceRequiredPerDayMin = Mathf.Max(0, SustenanceRequiredPerDayMin);
		SustenanceRequiredPerDayMax = Mathf.Max(SustenanceRequiredPerDayMin, SustenanceRequiredPerDayMax);

		MaxMorale = Mathf.Max(1f, MaxMorale);
		StartingMorale = Mathf.Clamp(StartingMorale, 0f, MaxMorale);
	}
#endif
}
