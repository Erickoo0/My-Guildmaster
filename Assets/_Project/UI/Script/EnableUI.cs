using System.Collections.Generic;
using UnityEngine;
/// <summary>
/// Activates all direct child UI objects on Start except those explicitly listed in <see cref="excludedChildren"/>.
/// </summary>
public class EnableUI : MonoBehaviour
{
	[Header("Exclusion Settings")]
	[Tooltip("Drag children here that you want to remain HIDDEN/DISABLED on Start.")]
	[SerializeField] private List<GameObject> excludedChildren = new List<GameObject>();

	private void Start()
	{
		foreach (Transform child in transform)
		{
			if (excludedChildren != null && excludedChildren.Contains(child.gameObject))
				continue;

			child.gameObject.SetActive(true);
		}
	}
}
