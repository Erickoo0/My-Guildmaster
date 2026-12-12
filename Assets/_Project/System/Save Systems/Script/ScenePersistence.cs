using UnityEngine;
/// <summary>
/// Keeps the GameObject's root alive across scene loads while destroying
/// any duplicate root loaded when re-entering a scene or testing scenes directly.
/// </summary>
public class ScenePersistence : MonoBehaviour
{
	private static ScenePersistence _instance;

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void ResetStatics()
	{
		_instance = null;
	}

	#region UNITY_LIFECYCLE

	private void Awake()
	{
		if (_instance != null && _instance != this)
		{
			Destroy(gameObject);
			return;
		}

		_instance = this;
		transform.SetParent(null); // Defensively clear parent so DontDestroyOnLoad works
		DontDestroyOnLoad(gameObject);
	}

	private void OnDestroy()
	{
		if (_instance == this)
			_instance = null;
	}

	#endregion
}
