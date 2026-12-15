using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
/// <summary>
/// Spawns, binds, and clears branching dialogue choice buttons inside the option panel.
/// </summary>
public class DialogueOptionController : MonoBehaviour
{
	[Header("References")]
	[SerializeField] private GameObject _dialogueOptionContainer;
	[SerializeField] private GameObject _dialogueOptionPrefab;

	private readonly List<GameObject> _dialogueOptionPrefabsList = new List<GameObject>();

	public int DialogueOptionCount => _dialogueOptionPrefabsList.Count;

	#region DIALOGUE_OPTIONS

	/// <summary>
	/// Instantiates a DialogueOption for each dialogue option whose visibility <see cref="DialogueOption.RequirementsList"/> are met,
	/// binds its click callback, and returns the number of DialogueOptions actually spawned so <see cref="DialogueManager"/>
	/// never locks into choice-wait mode when all options are hidden.
	/// </summary>
	public int CreateDialogueOption(DialogueOption[] options, Action<DialogueOption> onSelected)
	{
		ClearDialogueOptions();

		if (options == null || _dialogueOptionPrefab == null || _dialogueOptionContainer == null)
			return 0;

		for (int i = 0; i < options.Length; i++)
		{
			DialogueOption currentDialogueOption = options[i];
			if (currentDialogueOption == null)
				continue;

			// 1. Skip DialogueOptions whose visibility requirements are not met
			if (!currentDialogueOption.AreRequirementsMet())
				continue;

			// 2. Instantiate DialogueOptions 
			GameObject dialogueOption = Instantiate(_dialogueOptionPrefab, _dialogueOptionContainer.transform);

			// 3. Populate DialogueOptions UI elements
			TextMeshProUGUI dialogueOptionTitle = dialogueOption.GetComponentInChildren<TextMeshProUGUI>();
			if (dialogueOptionTitle != null)
				dialogueOptionTitle.text = currentDialogueOption.OptionName;

			// 4. Disable automatic UGUI navigation (DialogueManager owns W/S cycling) and bind click callback
			Button dialogueOptionButton = dialogueOption.GetComponent<Button>();
			if (dialogueOptionButton != null)
			{
				Navigation navigation = dialogueOptionButton.navigation;
				navigation.mode = Navigation.Mode.None;
				dialogueOptionButton.navigation = navigation;

				if (onSelected != null)
					dialogueOptionButton.onClick.AddListener(() => onSelected(currentDialogueOption));
			}

			// 5. Clear keyboard selection on pointer hover so mouse and keyboard highlights never overlap
			if (!dialogueOption.TryGetComponent<DialogueOptionHoverHandler>(out _))
				dialogueOption.AddComponent<DialogueOptionHoverHandler>();

			_dialogueOptionPrefabsList.Add(dialogueOption);
		}

		return _dialogueOptionPrefabsList.Count;
	}

	/// <summary>
	/// Returns the first spawned DialogueOption, or null if none exist.
	/// </summary>
	public GameObject GetFirstDialogueOption() => _dialogueOptionPrefabsList.Count > 0 ? _dialogueOptionPrefabsList[0] : null;

	/// <summary>
	/// Returns the spawned DialogueOption at <paramref name="index"/>, or null if out of range.
	/// </summary>
	public GameObject GetDialogueOptionByIndex(int index) => index >= 0 && index < _dialogueOptionPrefabsList.Count ? _dialogueOptionPrefabsList[index] : null;

	/// <summary>
	/// Returns the index of <paramref name="dialogueOption"/> in the spawned option list, or -1 if not found.
	/// </summary>
	public int GetDialogueOptionIndex(GameObject dialogueOption) => dialogueOption != null ? _dialogueOptionPrefabsList.IndexOf(dialogueOption) : -1;

	/// <summary>
	/// Destroys all currently spawned DialogueOptions and resets the tracked list.
	/// </summary>
	public void ClearDialogueOptions()
	{
		if (EventSystem.current != null && _dialogueOptionPrefabsList.Contains(EventSystem.current.currentSelectedGameObject))
			EventSystem.current.SetSelectedGameObject(null);

		foreach (GameObject dialogueOption in _dialogueOptionPrefabsList)
		{
			if (dialogueOption != null)
				Destroy(dialogueOption);
		}

		_dialogueOptionPrefabsList.Clear();
	}

	#endregion
}
