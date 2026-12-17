using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.IMGUI.Controls;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;
// Required for AdvancedDropdown

/// <summary>
/// Property drawer for <see cref="HierarchySelectorAttribute"/> that displays a searchable dropdown
/// of scene objects matching the target type. Scans all loaded scenes directly so it also works
/// while editing prefabs in Prefab Isolation Mode, and resolves <see cref="PointOfInterest.ID"/>
/// and <see cref="ControllerBase.GetTargetID"/> automatically.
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
			// 1. Scan active & inactive objects across all loaded scenes (works even while editing inside Prefab Mode)
			HierarchySelectorAttribute selectorAttribute = (HierarchySelectorAttribute)attribute;
			Type typeToFind = selectorAttribute.TargetType;

			List<Object> foundObjects = FindObjectsInLoadedScenes(typeToFind);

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

			string emptyHint = $"No {typeToFind.Name} found in open scene(s) — open Main Scene";
			var dropdown = new SearchableHierarchyDropdown(new AdvancedDropdownState(), objectIdentifiers, emptyHint, (selectedValue) =>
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

	private static List<Object> FindObjectsInLoadedScenes(Type typeToFind)
	{
		List<Object> results = new List<Object>();
		if (typeToFind == null)
			return results;

		// 1. Walk every loaded scene's roots directly so Prefab Isolation Mode still finds objects in Main Scene
		if (typeof(Component).IsAssignableFrom(typeToFind))
		{
			int sceneCount = SceneManager.sceneCount;
			for (int i = 0; i < sceneCount; i++)
			{
				Scene scene = SceneManager.GetSceneAt(i);
				if (!scene.isLoaded)
					continue;

				GameObject[] roots = scene.GetRootGameObjects();
				for (int r = 0; r < roots.Length; r++)
				{
					Component[] components = roots[r].GetComponentsInChildren(typeToFind, includeInactive: true);
					for (int c = 0; c < components.Length; c++)
					{
						if (components[c] != null)
							results.Add(components[c]);
					}
				}
			}

			return results;
		}

		// 2. Fallback for non-Component UnityEngine.Object types
		Object[] foundObjects = Object.FindObjectsByType(typeToFind, FindObjectsInactive.Include, FindObjectsSortMode.None);
		results.AddRange(foundObjects);
		return results;
	}
}

// Seamless Search Window Implementation
public class SearchableHierarchyDropdown : AdvancedDropdown
{
	private readonly string _emptyHint;
	private readonly List<string> _items;
	private readonly Action<string> _onItemSelected;

	public SearchableHierarchyDropdown(AdvancedDropdownState state, List<string> items, string emptyHint, Action<string> onItemSelected) : base(state)
	{
		_items = items;
		_emptyHint = emptyHint;
		_onItemSelected = onItemSelected;
		this.minimumSize = new Vector2(280, 300);
	}

	protected override AdvancedDropdownItem BuildRoot()
	{
		var root = new AdvancedDropdownItem("Scene Objects");
		root.AddChild(new AdvancedDropdownItem("None / Empty"));

		if (_items == null || _items.Count == 0)
		{
			var hintItem = new AdvancedDropdownItem(_emptyHint)
			{
				enabled = false
			};
			root.AddChild(hintItem);
			return root;
		}

		foreach (string itemName in _items)
		{
			root.AddChild(new AdvancedDropdownItem(itemName));
		}

		return root;
	}

	protected override void ItemSelected(AdvancedDropdownItem item)
	{
		base.ItemSelected(item);
		if (!item.enabled)
			return;

		_onItemSelected?.Invoke(item.name == "None / Empty" ? "" : item.name);
	}
}
