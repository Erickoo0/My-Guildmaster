using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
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

			// 3. Bind click event to notify DialogueManager with this specific option
			Button button = buttonObj.GetComponent<Button>();
			if (button != null && onSelected != null)
				button.onClick.AddListener(() => onSelected(currentOption));

			_buttons.Add(buttonObj);
		}
	}

	/// <summary>
	/// Returns the first spawned option button for initial keyboard/gamepad focus, or null if none exist.
	/// </summary>
	public GameObject GetFirstButton() => _buttons.Count > 0 ? _buttons[0] : null;

	/// <summary>
	/// Destroys all currently spawned option buttons and resets the tracked list.
	/// </summary>
	public void ClearOptions()
	{
		foreach (GameObject button in _buttons)
		{
			if (button != null)
				Destroy(button);
		}

		_buttons.Clear();
	}

	#endregion
}
