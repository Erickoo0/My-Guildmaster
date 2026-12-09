using System.IO;
using System.Linq;
using UnityEngine;
/// <summary>
/// Handles saving, loading, and resetting JSON save data across all <see cref="ISaveable"/> components in the active scene.
/// </summary>
public class SaveManager : MonoBehaviour
{

	private string _savePath;
	public static SaveManager Instance { get; private set; }

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void ResetStatics()
	{
		Instance = null;
	}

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
	/// Clears any previous save file and writes a fresh save.
	/// </summary>
	public void NewGame()
	{
		// 1. Delete previous save data
		if (HasSaveFile())
			File.Delete(_savePath);

		// 2. Save the new game file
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

		// 2. Find all ISaveable scripts in the scene
		var allSaveables = FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None).OfType<ISaveable>();

		// 2. Export all save data from ISaveable into container
		foreach (ISaveable saveable in allSaveables)
			saveable.PopulateSaveData(saveData);

		// 3. Serialize to JSON and write to disk
		string json = JsonUtility.ToJson(saveData);
		File.WriteAllText(_savePath, json);
		Debug.Log($"SaveManager: Game Saved to: {_savePath}");
	}

	/// <summary>
	/// Reads saved JSON from disk and applies it to every <see cref="ISaveable"/> in the active scene.
	/// </summary>
	public void LoadGame()
	{
		// 1. Check if the file actually exists
		if (!File.Exists(_savePath))
		{
			Debug.Log("SaveManager: No save file found.");
			return;
		}

		// 2. Deserialize JSON back into a SaveData object
		string json = File.ReadAllText(_savePath);
		SaveData loadedData = JsonUtility.FromJson<SaveData>(json);
		if (loadedData == null)
		{
			Debug.LogWarning("SaveManager: failed to parse save file.");
			return;
		}

		// 3. Restore state on every ISaveable in the active scene
		var allSaveables = FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None).OfType<ISaveable>();
		foreach (ISaveable saveable in allSaveables)
			saveable.LoadFromSaveData(loadedData);

		Debug.Log("SaveManager: Game Loaded Successfully!");
	}

	#endregion
}
