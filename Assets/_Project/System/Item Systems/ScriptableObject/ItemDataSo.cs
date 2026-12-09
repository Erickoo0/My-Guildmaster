using System.Collections.Generic;
using System.IO;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

/// <summary>
/// High-level functional category of an item asset.
/// </summary>
public enum ItemCategory
{
	Tool,
	Weapon,
	Armor,
	Ring,
	Amulet,
	Potion,
	Food,
	Book,
	Seed,
	Decor,
	Prop,
	Resource,
	Quest
}

/// <summary>
/// Rarity tier assigned to an item asset.
/// </summary>
public enum ItemRarity
{
	Common,
	Uncommon,
	Rare,
	Epic,
	Mythic
}

/// <summary>
/// Static ScriptableObject blueprint defining an item's identity, visuals, economy rules,
/// modular properties, and usable effects.
/// </summary>
[CreateAssetMenu(fileName = "New Item", menuName = "Item/Item")]
public class ItemDataSo : ScriptableObject
{
	[field: Header("Identity")]
	[field: SerializeField] public string ItemID { get; private set; }
	[field: SerializeField] public string ItemName { get; private set; }
	[field: SerializeField, TextArea] public string ItemDescription { get; private set; }
	[field: SerializeField] public ItemCategory Category { get; private set; }
	[field: SerializeField] public ItemRarity Rarity { get; private set; } = ItemRarity.Common;

	[field: Header("Visuals")]
	[field: SerializeField] public Sprite[] ItemIcon { get; private set; }
	[field: Tooltip("Leave blank for default item object")]
	[field: SerializeField] public GameObject ItemObject { get; private set; }

	[field: Header("Economy & Rules")]
	[field: SerializeField] public int ItemValue { get; private set; }
	[field: SerializeField] public bool IsSellable { get; private set; } = true;
	[field: SerializeField] public bool IsStackable { get; private set; } = true;
	[field: SerializeField] public int MaxStackSize { get; private set; } = 99;

	[Header("Properties")]
	[SerializeReference, SubclassSelector] public List<ItemPropertyBase> ItemProperties = new List<ItemPropertyBase>();

	[field: Header("Usage & Effects")]
	[field: SerializeField] public bool IsUsable { get; private set; }
	[field: Tooltip("If true, using this item consumes 1 from the stack. Set false for reusable items/tools.")]
	[field: SerializeField] public bool IsConsumable { get; private set; } = true;
	[SerializeReference, SubclassSelector] public List<Effect> effects = new List<Effect>();

	/// <summary>
	/// Returns true when multiple icon frames are assigned for sprite animation.
	/// </summary>
	public bool IsAnimated => ItemIcon != null && ItemIcon.Length > 1;

	/// <summary>
	/// Safely returns the primary icon sprite, or null if no icon frames are assigned.
	/// </summary>
	public Sprite PrimaryIcon => ItemIcon != null && ItemIcon.Length > 0 ? ItemIcon[0] : null;

#if UNITY_EDITOR
	private void OnValidate()
	{
		string path = AssetDatabase.GetAssetPath(this);
		if (!string.IsNullOrEmpty(path))
		{
			string fileName = Path.GetFileNameWithoutExtension(path);
			if (ItemID != fileName)
			{
				ItemID = fileName;
				EditorUtility.SetDirty(this);
			}
		}

		if (ItemValue < 0)
			ItemValue = 0;

		if (!IsStackable)
			MaxStackSize = 1;
		else if (MaxStackSize < 1)
			MaxStackSize = 1;
	}
#endif

	/// <summary>
	/// Attempts to execute all configured effects associated with this item.
	/// Returns true if at least one effect succeeded.
	/// </summary>
	public bool Use(ItemInstance itemInstance, GameObject user, GameObject target = null, Vector3 targetPosition = default)
	{
		if (!IsUsable || user == null || effects == null || effects.Count == 0)
			return false;

		// 1. Construct the effect payload targeting the explicit target or defaulting to the user
		EffectPayload effectPayload = new EffectPayload(user)
		{
			Target = target != null ? target : user,
			TargetPosition = targetPosition
		};

		// 2. Execute each configured effect safely
		bool hasEffectSucceeded = false;
		foreach (Effect effect in effects)
		{
			if (effect != null && effect.Execute(effectPayload))
				hasEffectSucceeded = true;
		}

		return hasEffectSucceeded;
	}

	/// <summary>
	/// Checks if this item has a property of the requested type and outputs the first match.
	/// </summary>
	public bool TryGetProperty<T>(out T property) where T : ItemPropertyBase
	{
		if (ItemProperties != null)
		{
			foreach (ItemPropertyBase prop in ItemProperties)
			{
				if (prop is T match)
				{
					property = match;
					return true;
				}
			}
		}

		property = null;
		return false;
	}
}
