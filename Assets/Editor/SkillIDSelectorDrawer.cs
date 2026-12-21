using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.IMGUI.Controls;
using UnityEngine;
using Object = UnityEngine.Object;
/// <summary>
/// Draws any string field tagged with <see cref="SkillIDSelectorAttribute"/> as a searchable dropdown
/// populated with every <see cref="SkillData"/> ID in the project.
/// </summary>
[CustomPropertyDrawer(typeof(SkillIDSelectorAttribute))]
public class SkillIDSelectorDrawer : PropertyDrawer
{
	private const string NoneOption = "<None>";

	public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
	{
		// 1. Validate that the attribute is placed on a string field
		if (property.propertyType != SerializedPropertyType.String)
		{
			EditorGUI.LabelField(position, label.text, "[SkillIDSelector] requires a string field.");
			return;
		}

		EditorGUI.BeginProperty(position, label, property);
		position = EditorGUI.PrefixLabel(position, label);

		// 2. Display the current skill ID (or a placeholder when empty / mixed)
		string current = property.stringValue;
		string buttonLabel = property.hasMultipleDifferentValues
			? "—"
			: (string.IsNullOrEmpty(current) ? "— Select Skill —" : current);

		// 3. Open the searchable SkillData dropdown on click
		if (GUI.Button(position, buttonLabel, EditorStyles.popup))
		{
			List<string> skillIDs = LoadAllSkillIDs();
			skillIDs.Insert(0, NoneOption);

			string propertyPath = property.propertyPath;
			Object[] targetObjects = property.serializedObject.targetObjects;

			StringSearchDropdown dropdown = new StringSearchDropdown(
				new AdvancedDropdownState(),
				"Skill Data IDs",
				skillIDs,
				selected =>
				{
					EditorApplication.delayCall += () =>
					{
						if (targetObjects == null || targetObjects.Length == 0 || targetObjects[0] == null)
							return;

						SerializedObject serializedObject = new SerializedObject(targetObjects);
						SerializedProperty targetProperty = serializedObject.FindProperty(propertyPath);
						if (targetProperty == null)
							return;

						targetProperty.stringValue = selected == NoneOption ? string.Empty : selected;
						serializedObject.ApplyModifiedProperties();
					};
				});

			dropdown.Show(position);
		}

		EditorGUI.EndProperty();
	}

	private static List<string> LoadAllSkillIDs()
	{
		// 1. Find every SkillData asset in the project via AssetDatabase
		string[] guids = AssetDatabase.FindAssets($"t:{nameof(SkillData)}");
		HashSet<string> uniqueIDs = new HashSet<string>(StringComparer.Ordinal);

		// 2. Collect each asset's configured ID (falling back to asset name if blank)
		foreach (string guid in guids)
		{
			string path = AssetDatabase.GUIDToAssetPath(guid);
			SkillData skill = AssetDatabase.LoadAssetAtPath<SkillData>(path);
			if (skill == null)
				continue;

			string id = string.IsNullOrWhiteSpace(skill.ID) ? skill.name : skill.ID;
			if (!string.IsNullOrWhiteSpace(id))
				uniqueIDs.Add(id);
		}

		// 3. Return sorted list for clean searching
		return uniqueIDs.OrderBy(id => id, StringComparer.OrdinalIgnoreCase).ToList();
	}
}
