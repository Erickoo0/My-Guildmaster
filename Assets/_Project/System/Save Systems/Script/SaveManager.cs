using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
/// <summary>
/// Handles saving, loading, and resetting JSON save data across all <see cref="ISaveable"/> components in the active scene.
/// </summary>
public class SaveManager : MonoBehaviour
{
	// Systems with LoadPriority >= 30 run in Pass 2, after Pass 1 finishes loading runtime objects (ex: Placed props)
	private const int PostSpawnLoadThreshold = 30;
	private readonly HashSet<string> _brokenContainersIDHashSet = new HashSet<string>();

	private string _savePath;

	public static SaveManager Instance { get; private set; }

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void ResetStatics()
	{
		Instance = null;
	}

	#region HELPERS

	private List<ISaveable> FindAllSaveables()
	{
		return FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None)
			.OfType<ISaveable>()
			.ToList();
	}

	#endregion

	#region UNITY_LIFECYCLE

	private void Awake()
	{
		if (Instance != null && Instance != this)
		{
			Destroy(gameObject);
			return;
		}

		Instance = this;

		// Define where the save file lives "persistentDataPath" is a special unity folder
		_savePath = Path.Combine(Application.persistentDataPath, "Save.json");

	}

	private void OnDestroy()
	{
		if (Instance == this)
			Instance = null;
	}

	#endregion

	#region PUBLIC_API

	/// <summary>
	/// Returns true when a save file currently exists on disk
	/// </summary>
	public bool HasSaveFile()
	{
		return !string.IsNullOrEmpty(_savePath) && File.Exists(_savePath);
	}

	/// <summary>
	/// Records a destructible container's unique ID before its GameObject is destroyed on death.
	/// </summary>
	public void RecordBrokenContainer(string containerID)
	{
		if (string.IsNullOrEmpty(containerID))
			return;

		_brokenContainersIDHashSet.Add(containerID);
	}

	/// <summary>
	/// Clears any previous save file and writes a fresh save.
	/// </summary>
	public void NewGame()
	{
		// 1. Reset tracked broken containers from any previous playthrough
		_brokenContainersIDHashSet.Clear();

		// 2. Delete previous save data
		if (HasSaveFile())
			File.Delete(_savePath);

		// 3. Save the new game file
		SaveGame();

		Debug.Log("SaveManager: Starting New Game");
	}

	/// <summary>
	/// Collects state from every <see cref="ISaveable"/> in the active scene
	/// and writes it to disk as JSON.
	/// </summary>
	public void SaveGame()
	{
		// 1. Create a container to hold save data
		SaveData saveData = new SaveData();

		// 2. Find all ISaveable scripts in the scene and export broken container IDs
		List<ISaveable> allSaveables = FindAllSaveables();
		saveData.BrokenContainersIDList.AddRange(_brokenContainersIDHashSet);

		// 3. Export all save data from each ISaveable into the container
		foreach (ISaveable saveable in allSaveables)
			saveable.PopulateSaveData(saveData);

		// 4. Serialize to JSON and write to disk
		string json = JsonUtility.ToJson(saveData, prettyPrint: true);
		File.WriteAllText(_savePath, json);
		Debug.Log($"SaveManager: Game Saved to: {_savePath}");
	}

	/// <summary>
	/// Reads saved JSON from disk and applies it to every <see cref="ISaveable"/> in the active scene.
	/// </summary>
	public void LoadGame()
	{
		// 1. Check if the file actually exists
		if (!HasSaveFile())
		{
			Debug.Log("SaveManager: No save file found.");
			return;
		}

		// 2. Deserialize JSON back into a SaveData object
		string json = File.ReadAllText(_savePath);
		SaveData loadedData = JsonUtility.FromJson<SaveData>(json);
		if (loadedData == null)
		{
			Debug.LogWarning("SaveManager: Failed to parse save file.");
			return;
		}

		// 3. Restore tracked broken container IDs
		_brokenContainersIDHashSet.Clear();
		if (loadedData.BrokenContainersIDList != null)
		{
			foreach (string brokenContainerID in loadedData.BrokenContainersIDList)
			{
				if (!string.IsNullOrEmpty(brokenContainerID))
					_brokenContainersIDHashSet.Add(brokenContainerID);
			}
		}

		// 4. Pass 1: Load core and structural-spawner systems (LoadPriority < PostSpawnLoadThreshold)
		List<ISaveable> passOneSaveables = FindAllSaveables()
			.Where(s => s.LoadPriority < PostSpawnLoadThreshold)
			.OrderBy(s => s.LoadPriority)
			.ToList();

		foreach (ISaveable saveable in passOneSaveables)
			saveable.LoadFromSaveData(loadedData);

		// 5. Pass 2: Re-scan scene and load dependent/runtime-spawned systems (LoadPriority >= PostSpawnLoadThreshold)
		List<ISaveable> passTwoSaveables = FindAllSaveables()
			.Where(s => s.LoadPriority >= PostSpawnLoadThreshold)
			.OrderBy(s => s.LoadPriority)
			.ToList();

		foreach (ISaveable saveable in passTwoSaveables)
			saveable.LoadFromSaveData(loadedData);

		Debug.Log("SaveManager: Game Loaded Successfully!");
	}

	#endregion
}
