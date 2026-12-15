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
	[SerializeField] private GameObject dialogueOptionPanel;
	[SerializeField] private GameObject buttonPrefab;

	private readonly List<GameObject> _buttons = new List<GameObject>();

	public int ButtonCount => _buttons.Count;

	#region OPTION_BUTTONS

	/// <summary>
	/// Instantiates a button for each dialogue option and binds its click callback.
	/// </summary>
	public void CreateButtons(DialogueOption[] options, Action<DialogueOption> onSelected)
	{
		ClearOptions();

		if (options == null || buttonPrefab == null || dialogueOptionPanel == null)
			return;

		for (int i = 0; i < options.Length; i++)
		{
			DialogueOption currentOption = options[i];
			if (currentOption == null) continue;

			// 1. Instantiate the option button under the option container
			GameObject buttonObj = Instantiate(buttonPrefab, dialogueOptionPanel.transform);

			// 2. Populate the option label text
			TextMeshProUGUI label = buttonObj.GetComponentInChildren<TextMeshProUGUI>();
			if (label != null)
				label.text = currentOption.optionName;

			// 3. Disable automatic UGUI navigation (DialogueManager owns W/S cycling) and bind click callback
			Button button = buttonObj.GetComponent<Button>();
			if (button != null)
			{
				Navigation navigation = button.navigation;
				navigation.mode = Navigation.Mode.None;
				button.navigation = navigation;

				if (onSelected != null)
					button.onClick.AddListener(() => onSelected(currentOption));
			}

			// 4. Clear keyboard selection on pointer hover so mouse and keyboard highlights never overlap
			if (!buttonObj.TryGetComponent<DialogueOptionHoverHandler>(out _))
				buttonObj.AddComponent<DialogueOptionHoverHandler>();

			_buttons.Add(buttonObj);
		}
	}

	/// <summary>
	/// Returns the first spawned option button, or null if none exist.
	/// </summary>
	public GameObject GetFirstButton() => _buttons.Count > 0 ? _buttons[0] : null;

	/// <summary>
	/// Returns the spawned option button at <paramref name="index"/>, or null if out of range.
	/// </summary>
	public GameObject GetButton(int index) => index >= 0 && index < _buttons.Count ? _buttons[index] : null;

	/// <summary>
	/// Returns the index of <paramref name="buttonObj"/> in the spawned option list, or -1 if not found.
	/// </summary>
	public int GetButtonIndex(GameObject buttonObj) => buttonObj != null ? _buttons.IndexOf(buttonObj) : -1;

	/// <summary>
	/// Destroys all currently spawned option buttons and resets the tracked list.
	/// </summary>
	public void ClearOptions()
	{
		if (EventSystem.current != null && _buttons.Contains(EventSystem.current.currentSelectedGameObject))
			EventSystem.current.SetSelectedGameObject(null);

		foreach (GameObject button in _buttons)
		{
			if (button != null)
				Destroy(button);
		}

		_buttons.Clear();
	}

	#endregion
}
