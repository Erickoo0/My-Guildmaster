using System;
using System.Collections.Generic;
using UnityEngine;
/// <summary>
/// Defines the resource RequirementsList and crafting duration needed to craft this item.
/// </summary>
[Serializable]
public class ItemPropertyCraftingRecipe : ItemPropertyBase
{

	[field: SerializeField] public List<ResourceRequirement> RequiredResourcesList { get; private set; } = new List<ResourceRequirement>();
	[field: SerializeField, Min(0)] public int CraftingTime { get; private set; } = 5;
	/// <summary>
	/// Single ingredient item and quantity required for a crafting recipe.
	/// </summary>
	[Serializable]
	public struct ResourceRequirement
	{
		public ItemDataSo ItemDataSo;
		public int Amount;
	}
}
