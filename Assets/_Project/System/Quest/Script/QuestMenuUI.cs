using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
/// <summary>
/// Manages the Quest Menu UI panel and spawns <see cref="QuestUI"/> entries for active quests.
/// </summary>
public class QuestMenuUI : MonoBehaviour
{
	[Header("References")]
	[SerializeField] private GameObject questMenuPanel;
	[SerializeField] private GameObject questSoPanel;
	[SerializeField] private GameObject questPrefab;

	private readonly List<GameObject> _spawnedUIElements = new List<GameObject>();
	private bool _isDirty = true;

	#region PUBLIC_API

	/// <summary>
	/// Opens or closes the quest menu panel in response to player input.
	/// </summary>
	public void ToggleMenu(InputAction.CallbackContext context)
	{
		if (!context.performed || questMenuPanel == null)
			return;

		if (!questMenuPanel.activeSelf)
			EventBus.RequestOpenMenu(questMenuPanel);
		else
			EventBus.RequestCloseMenu(questMenuPanel);
	}

	#endregion

	#region LIFECYCLE

	private void OnEnable()
	{
		EventBus.OnUpdateQuestRequested += HandleQuestsUpdated;
		EventBus.OnMenuOpenRequested += HandleMenuOpened;

		if (questMenuPanel != null && questMenuPanel.activeInHierarchy && _isDirty)
			RefreshUI();
	}

	private void OnDisable()
	{
		EventBus.OnUpdateQuestRequested -= HandleQuestsUpdated;
		EventBus.OnMenuOpenRequested -= HandleMenuOpened;
	}

	#endregion

	#region UI_REFRESH

	private void HandleQuestsUpdated()
	{
		// Skip destroying and instantiating UI entries while the quest panel is hidden
		if (questMenuPanel != null && !questMenuPanel.activeInHierarchy)
		{
			_isDirty = true;
			return;
		}

		RefreshUI();
	}

	private void HandleMenuOpened(GameObject openedMenu)
	{
		if (openedMenu == questMenuPanel && _isDirty)
			RefreshUI();
	}

	private void RefreshUI()
	{
		_isDirty = false;

		// 1. Destroy previously spawned quest entries
		for (int i = 0; i < _spawnedUIElements.Count; i++)
		{
			if (_spawnedUIElements[i] != null)
				Destroy(_spawnedUIElements[i]);
		}
		_spawnedUIElements.Clear();

		// 2. Validate manager and UI prefab references
		if (QuestManager.Instance == null || questPrefab == null || questSoPanel == null)
			return;

		// 3. Instantiate and populate an entry for each active quest
		foreach (QuestActive activeQuest in QuestManager.Instance.ActiveQuestDictionary.Values)
		{
			if (activeQuest == null)
				continue;

			GameObject newQuestVisual = Instantiate(questPrefab, questSoPanel.transform);

			if (newQuestVisual.TryGetComponent(out QuestUI questVisualComponent))
				questVisualComponent.Setup(activeQuest);

			_spawnedUIElements.Add(newQuestVisual);
		}
	}

	#endregion
}
