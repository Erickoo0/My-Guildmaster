using UnityEngine;
/// <summary>
/// Keeps the gameObject's root alive across scene laods while destroying
/// any duplicate root loaded when re-entering a scene or testing scenes directly.
/// </summary>
public class ScenePersistence : MonoBehaviour
{
	private static ScenePersistence _instance;

	private void Awake()
	{
		if (_instance != null && _instance != this)
		{
			Destroy(gameObject);
			return;
		}

		_instance = this;
		DontDestroyOnLoad(gameObject);
	}

	private void OnDestroy()
	{
		if (_instance == this)
			_instance = null;
	}

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void ResetStatics()
	{
		_instance = null;
	}
}
