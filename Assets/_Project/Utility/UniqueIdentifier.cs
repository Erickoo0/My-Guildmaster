using System;
using UnityEditor.SceneManagement;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

/// <summary>
/// Assigns and validates a persistent GUID on scene objects for reliable save/load identification.
/// </summary>
[DisallowMultipleComponent]
public class UniqueIdentifier : MonoBehaviour
{
	[Header("Identifier")]
	[SerializeField] private string id;

	public string ID => id;

	private void Awake()
	{
		if (string.IsNullOrEmpty(id))
		{
			Debug.LogError($"Missing UniqueIdentifier ID on {name}. This object will not save/load consistently.", this);
		}
	}

#if UNITY_EDITOR
	private void OnValidate()
	{
		if (Application.isPlaying
			|| PrefabUtility.IsPartOfPrefabAsset(this)
			|| PrefabStageUtility.GetPrefabStage(gameObject) != null)
		{
			return;
		}

		if (string.IsNullOrEmpty(id))
		{
			id = Guid.NewGuid().ToString();
			EditorUtility.SetDirty(this);
			return;
		}

		// Regenerate ID if another object in the scene shares the same value (e.g., after duplication)
		UniqueIdentifier[] otherIds = FindObjectsByType<UniqueIdentifier>(FindObjectsSortMode.None);
		foreach (UniqueIdentifier otherId in otherIds)
		{
			if (otherId != this && otherId.ID == id)
			{
				id = Guid.NewGuid().ToString();
				EditorUtility.SetDirty(this);
				break;
			}
		}
	}

	[ContextMenu("Force Regenerate ID")]
	private void RegenerateId()
	{
		id = Guid.NewGuid().ToString();
		EditorUtility.SetDirty(this);
	}
#endif
}
