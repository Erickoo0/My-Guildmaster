using System;
using System.Collections.Generic;
using UnityEngine;
/// <summary>
/// Defines the resource RequirementsList and brewing duration needed to brew this item at an alchemy station.
/// </summary>
[Serializable]
public class ItemPropertyAlchemyRecipe : ItemPropertyBase
{

	[field: SerializeField] public List<ResourceRequirement> RequiredResourcesList { get; private set; } = new List<ResourceRequirement>();
	[field: SerializeField, Min(0)] public int BrewingTime { get; private set; } = 5;
	/// <summary>
	/// Single ingredient item and quantity required for an alchemy recipe.
	/// </summary>
	[Serializable]
	public struct ResourceRequirement
	{
		public ItemDataSo ItemDataSo;
		public int Amount;
	}
}
