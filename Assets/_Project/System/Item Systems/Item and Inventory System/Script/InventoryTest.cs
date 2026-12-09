using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
/// <summary>
/// Debug/development helper that spawns a random test item at the player's position and grants gold on input.
/// </summary>
public class InventoryTest : MonoBehaviour
{
	[Header("Test Items")]
	[SerializeField] private List<ItemDataSo> _testItemsList = new List<ItemDataSo>();

	private GameObject _player;

	private void Start() => _player = GameObject.FindGameObjectWithTag("Player");

	/// <summary>
	/// Spawns a random item from <see cref="_testItemsList"/> at the player and adds test gold.
	/// </summary>
	public void SpawnTestItem(InputAction.CallbackContext context)
	{
		if (!context.performed)
			return;

		if (_testItemsList == null || _testItemsList.Count == 0 || _player == null)
			return;

		// 1. Pick a random item from the test list
		ItemDataSo selectedItem = _testItemsList[Random.Range(0, _testItemsList.Count)];
		if (selectedItem == null)
			return;

		// 2. Resolve the pickup prefab to spawn
		GameObject defaultPrefab = ItemStoragePlayer.Instance != null ? ItemStoragePlayer.Instance.DefaultItemObjectPrefab : null;
		GameObject newItemPrefab = selectedItem.ItemObject != null ? selectedItem.ItemObject : defaultPrefab;
		if (newItemPrefab == null)
			return;

		// 3. Instantiate and initialize the dropped item at the player's position
		ItemInstance newItemInstance = new ItemInstance(selectedItem, 1);
		GameObject newItemObject = Instantiate(newItemPrefab, _player.transform.position, Quaternion.identity);
		if (newItemObject.TryGetComponent(out ItemObject itemObject))
			itemObject.SetItemObject(newItemInstance);

		// 4. Grant test gold
		if (GoldManager.Instance != null)
			GoldManager.Instance.AddGold(500);
	}
}
