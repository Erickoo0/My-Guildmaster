using UnityEngine;
/// <summary>
/// Save/load bridge for <see cref="MapManager"/>.
/// Intentionally deferred until the dedicated Save/Load System pass.
/// </summary>
public class MapPersistance : MonoBehaviour, ISaveable
{
	[SerializeField] private MapManager mapManager;

	public void PopulateSaveData(SaveData saveData)
	{}

	public void LoadFromSaveData(SaveData saveData)
	{}
}
