using UnityEngine;
/// <summary>
/// Static configuration asset representing a worker specialty trait.
/// Grants an additional work speed bonus when a worker is assigned to its matching station type.
/// </summary>
[CreateAssetMenu(fileName = "Worker_Specialty", menuName = "Worker/Specialty")]
public class WorkerSpecialtySo : ScriptableObject
{
	[Header("Identity")]
	[field: SerializeField] public string SpecialtyID { get; private set; }
	[field: SerializeField] public string DisplayName { get; private set; }
	[field: TextArea(2, 4)]
	[field: SerializeField] public string Description { get; private set; }
	[field: SerializeField] public Sprite Icon { get; private set; }

	[Header("Station Bonus")]
	[field: SerializeField] public WorkerAssignmentType TargetStationType { get; private set; } = WorkerAssignmentType.None;
	[Tooltip("Additional work speed bonus added when assigned to TargetStationType (e.g., 0.25 = +25% speed).")]
	[field: SerializeField] public float WorkBonus { get; private set; } = 0.25f;

#if UNITY_EDITOR
	private void OnValidate()
	{
		// Auto-populate ID from asset name if left blank
		if (string.IsNullOrWhiteSpace(SpecialtyID))
			SpecialtyID = name;

		WorkBonus = Mathf.Max(0f, WorkBonus);
	}
#endif
}
