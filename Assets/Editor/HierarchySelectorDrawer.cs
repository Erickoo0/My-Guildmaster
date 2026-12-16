using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.IMGUI.Controls;
using UnityEngine;
using Object = UnityEngine.Object;
// Required for AdvancedDropdown

/// <summary>
/// Property drawer for <see cref="HierarchySelectorAttribute"/> that displays a searchable dropdown
/// of scene objects matching the target type. Now resolves <see cref="ControllerBase.GetTargetID"/> for NPCs/entities
/// in addition to <see cref="PointOfInterest.ID"/> so cutscene steps can pick NPCs without manual string typing.
/// </summary>
[CustomPropertyDrawer(typeof(HierarchySelectorAttribute))]
public class HierarchySelectorDrawer : PropertyDrawer
{
	public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
	{
		if (property.propertyType != SerializedPropertyType.String)
		{
			EditorGUI.LabelField(position, label.text, "Use [HierarchySelector] only on strings!");
			return;
		}

		label = EditorGUI.BeginProperty(position, label, property);

		position = EditorGUI.PrefixLabel(position, GUIUtility.GetControlID(FocusType.Passive), label);

		string buttonText = string.IsNullOrEmpty(property.stringValue) ? "None / Empty" : property.stringValue;

		if (GUI.Button(position, buttonText, EditorStyles.popup))
		{
			// 1. Scan active & inactive scene objects ONLY when the popup is actually clicked
			HierarchySelectorAttribute selectorAttribute = (HierarchySelectorAttribute)attribute;
			Type typeToFind = selectorAttribute.TargetType;

			Object[] foundObjects = Object.FindObjectsByType(typeToFind, FindObjectsInactive.Include, FindObjectsSortMode.None);

			// 2. Prefer PointOfInterest.ID for POIs and ControllerBase.GetTargetID() for NPCs/entities
			List<string> objectIdentifiers = foundObjects
				.Select(obj =>
				{
					if (obj is PointOfInterest poi && !string.IsNullOrEmpty(poi.ID))
						return poi.ID;

					if (obj is ControllerBase controller && !string.IsNullOrEmpty(controller.GetTargetID()))
						return controller.GetTargetID();

					return obj.name;
				})
				.Where(id => !string.IsNullOrWhiteSpace(id))
				.OrderBy(id => id)
				.Distinct()
				.ToList();

			// 3. Capture the exact serialized path and target object safely before opening the searchable dropdown
			string propertyPath = property.propertyPath;
			Object targetObject = property.serializedObject.targetObject;

			var dropdown = new SearchableHierarchyDropdown(new AdvancedDropdownState(), objectIdentifiers, (selectedValue) =>
			{
				// DELAY CALL: Pushes the data assignment to a safe, synchronous main-thread frame tick.
				// This guarantees permanent serialization and completely avoids the C++ vector desync crash.
				EditorApplication.delayCall += () =>
				{
					if (targetObject == null) return;

					SerializedObject serializedObject = new SerializedObject(targetObject);
					SerializedProperty targetProperty = serializedObject.FindProperty(propertyPath);

					if (targetProperty != null)
					{
						targetProperty.stringValue = selectedValue;
						serializedObject.ApplyModifiedProperties();
					}
				};
			});

			dropdown.Show(position);
		}

		EditorGUI.EndProperty();
	}
}

// Seamless Search Window Implementation
public class SearchableHierarchyDropdown : AdvancedDropdown
{
	private readonly List<string> _items;
	private readonly Action<string> _onItemSelected;

	public SearchableHierarchyDropdown(AdvancedDropdownState state, List<string> items, Action<string> onItemSelected) : base(state)
	{
		_items = items;
		_onItemSelected = onItemSelected;
		this.minimumSize = new Vector2(250, 300);
	}

	protected override AdvancedDropdownItem BuildRoot()
	{
		var root = new AdvancedDropdownItem("Scene Objects");
		root.AddChild(new AdvancedDropdownItem("None / Empty"));

		foreach (string itemName in _items)
		{
			root.AddChild(new AdvancedDropdownItem(itemName));
		}

		return root;
	}

	protected override void ItemSelected(AdvancedDropdownItem item)
	{
		base.ItemSelected(item);
		_onItemSelected?.Invoke(item.name == "None / Empty" ? "" : item.name);
	}
}
