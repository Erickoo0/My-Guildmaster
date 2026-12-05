using System.Collections.Generic;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

/// <summary>
/// ScriptableObject catalog that indexes all <see cref="ItemDataSo"/> assets by their unique <see cref="ItemDataSo.ItemID"/>.
/// </summary>
[CreateAssetMenu(fileName = "ItemDatabase", menuName = "Item/Database")]
public class ItemDatabase : ScriptableObject
{
	[Tooltip("Auto-populated list of all items. Do not manage manually.")]
	public List<ItemDataSo> allItems = new List<ItemDataSo>();

	private Dictionary<string, ItemDataSo> _itemDictionary;

	private void OnEnable() => _itemDictionary = null;

	/// <summary>
	/// Rebuilds the runtime lookup dictionary from <see cref="allItems"/>.
	/// </summary>
	public void Initialize()
	{
		// 1. Create a fresh lookup dictionary
		_itemDictionary = new Dictionary<string, ItemDataSo>();

		if (allItems == null)
			return;

		// 2. Register every valid item by its unique ID
		foreach (ItemDataSo itemData in allItems)
		{
			if (itemData == null)
			{
				Debug.LogWarning("[ItemDatabase] ItemData is null!");
				continue;
			}

			if (string.IsNullOrEmpty(itemData.ItemID))
			{
				Debug.LogWarning($"[ItemDatabase] Item '{itemData.name}' is missing an ItemID and was skipped.");
				continue;
			}

			if (!_itemDictionary.TryAdd(itemData.ItemID, itemData))
			{
				Debug.LogWarning($"[ItemDatabase] Duplicate Item ID found: {itemData.ItemID}. IDs must be unique!");
			}
		}
	}

	/// <summary>
	/// Returns the <see cref="ItemDataSo"/> matching <paramref name="itemID"/>, or null if not found.
	/// </summary>
	public ItemDataSo GetItem(string itemID)
	{
		if (string.IsNullOrEmpty(itemID))
			return null;

		if (_itemDictionary == null)
			Initialize();

		return _itemDictionary.GetValueOrDefault(itemID);
	}

#if UNITY_EDITOR
	/// <summary>
	/// Scans the Unity project for all <see cref="ItemDataSo"/> assets and repopulates <see cref="allItems"/>.
	/// </summary>
	[ContextMenu("Refresh Database")]
	public void AutoPopulateDatabase()
	{
		// 1. Reset the item list and invalidate the cached lookup table
		allItems ??= new List<ItemDataSo>();
		allItems.Clear();
		_itemDictionary = null;

		// 2. Find and load every ItemDataSo asset in the project
		string[] guids = AssetDatabase.FindAssets($"t:{nameof(ItemDataSo)}");
		foreach (string guid in guids)
		{
			string path = AssetDatabase.GUIDToAssetPath(guid);
			ItemDataSo item = AssetDatabase.LoadAssetAtPath<ItemDataSo>(path);

			if (item != null && !allItems.Contains(item))
			{
				allItems.Add(item);
			}
		}

		// 3. Mark the asset dirty so Unity saves the updated list
		EditorUtility.SetDirty(this);
		Debug.Log($"[ItemDatabase] Successfully auto-populated {allItems.Count} items.");
	}
#endif
}
