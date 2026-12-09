using System;
using UnityEngine;
/// <summary>
/// Marks an item as food that supplies worker sustenance.
/// </summary>
[Serializable]
public class ItemPropertyFood : ItemPropertyBase
{
	[field: Tooltip("How much sustenance this provides to a worker")]
	[field: SerializeField, Min(1)] public int SustenanceValue { get; private set; } = 10;
}
