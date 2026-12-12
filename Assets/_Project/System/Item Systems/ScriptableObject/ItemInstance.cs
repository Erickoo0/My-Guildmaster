using System;
using UnityEngine;
/// <summary>
/// Runtime instance of an item holding mutable per-stack state alongside its static ItemDataSo blueprint.
/// </summary>
[Serializable]
public class ItemInstance
{
	[field: SerializeField] public ItemDataSo DataSo { get; private set; }
	public int stackSize;

	public ItemInstance(ItemDataSo itemDataSo, int amount = 1)
	{
		DataSo = itemDataSo;
		stackSize = Mathf.Max(1, amount);
	}
}
