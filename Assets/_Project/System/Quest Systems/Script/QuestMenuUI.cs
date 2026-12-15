using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
/// <summary>
/// Manages the Quest Log menu panel and spawns <see cref="QuestUI"/> entries for active quests.
/// </summary>
public class QuestMenuUI : MonoBehaviour
{
	[Header("References")]
	[SerializeField] private GameObject _questMenuPanel;
	[SerializeField] private Transform _questSlotContainer;
	[SerializeField] private GameObject _questSlotPrefab;

	private readonly List<GameObject> _spawnedUIElements = new List<GameObject>();
	private bool _isDirty = true;

	#region PUBLIC_API

	/// <summary>
	/// Opens or closes the quest menu panel in response to player input.
	/// </summary>
	public void ToggleMenu(InputAction.CallbackContext context)
	{
		if (!context.performed)
			return;

		ToggleQuestMenu();
	}

	#endregion

	#region LIFECYCLE

	private void OnEnable()
	{
		EventBus.OnUpdateQuestRequested += HandleQuestsUpdated;
		EventBus.OnMenuOpenRequested += HandleMenuOpened;
		EventBus.OnMenuToggleRequested += HandleMenuToggleRequested;

		if (_questMenuPanel != null && _questMenuPanel.activeInHierarchy && _isDirty)
			RefreshUI();
	}

	private void OnDisable()
	{
		EventBus.OnUpdateQuestRequested -= HandleQuestsUpdated;
		EventBus.OnMenuOpenRequested -= HandleMenuOpened;
		EventBus.OnMenuToggleRequested -= HandleMenuToggleRequested;
	}

	private void OnDestroy() => ClearEntries();

	#endregion

	#region UI_REFRESH

	private void ToggleQuestMenu()
	{
		if (_questMenuPanel == null)
			return;

		if (!_questMenuPanel.activeSelf)
		{
			EventBus.RequestOpenMenu(_questMenuPanel);

			if (_questMenuPanel.activeInHierarchy && _isDirty)
				RefreshUI();
		} else
		{
			EventBus.RequestCloseMenu(_questMenuPanel);
		}
	}

	private void HandleMenuToggleRequested(MenuType menuType)
	{
		if (menuType == MenuType.Quest)
			ToggleQuestMenu();
	}

	private void HandleQuestsUpdated()
	{
		// Skip destroying and instantiating UI entries while the quest panel is hidden
		if (_questMenuPanel != null && !_questMenuPanel.activeInHierarchy)
		{
			_isDirty = true;
			return;
		}

		RefreshUI();
	}

	private void HandleMenuOpened(GameObject openedMenu)
	{
		if (openedMenu == _questMenuPanel && _questMenuPanel.activeInHierarchy && _isDirty)
			RefreshUI();
	}

	private void RefreshUI()
	{
		_isDirty = false;

		// 1. Clear previously spawned quest entries
		ClearEntries();

		// 2. Validate manager and UI prefab references
		if (QuestManager.Instance == null || _questSlotPrefab == null || _questSlotContainer == null)
			return;

		// 3. Instantiate and populate an entry for each active quest
		foreach (QuestActive activeQuest in QuestManager.Instance.ActiveQuestDictionary.Values)
		{
			if (activeQuest == null)
				continue;

			GameObject newQuestVisual = Instantiate(_questSlotPrefab, _questSlotContainer);

			if (newQuestVisual.TryGetComponent(out QuestUI questVisualComponent))
				questVisualComponent.Setup(activeQuest);

			_spawnedUIElements.Add(newQuestVisual);
		}
	}

	private void ClearEntries()
	{
		for (int i = 0; i < _spawnedUIElements.Count; i++)
		{
			if (_spawnedUIElements[i] != null)
			{
				// Disable before Destroy so LayoutGroup and ContentSizeFitter ignore it on the same frame
				_spawnedUIElements[i].SetActive(false);
				Destroy(_spawnedUIElements[i]);
			}
		}

		_spawnedUIElements.Clear();
	}

	#endregion
}
