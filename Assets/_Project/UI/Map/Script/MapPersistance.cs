using UnityEngine;
/// <summary>
/// Save/load bridge for <see cref="MapManager"/>.
/// Intentionally deferred until the dedicated Save/Load System pass.
/// </summary>
public class MapPersistance : MonoBehaviour, ISaveable
{
	[Header("References")]
	[SerializeField] private MapManager mapManager;

	/// <summary>
	/// Writes map discovery and Position state into <paramref name="saveData"/>.
	/// </summary>
	public void PopulateSaveData(SaveData saveData)
	{}

	/// <summary>
	/// Restores map discovery and Position state from <paramref name="saveData"/>.
	/// </summary>
	public void LoadFromSaveData(SaveData saveData)
	{}
}
