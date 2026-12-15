using UnityEditor;
using UnityEngine;
/// <summary>
/// Custom Inspector drawer for <see cref="DialogueNodeLinkAttribute"/>.
/// Draws a "Find/Create" button beside target node ID fields to jump straight to or create
/// the referenced <see cref="DialogueNode"/> inside the owning <see cref="DialogueGroup"/>.
/// </summary>
[CustomPropertyDrawer(typeof(DialogueNodeLinkAttribute))]
public class DialogueNodeLinkDrawer : PropertyDrawer
{
	public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
	{
		if (property.propertyType != SerializedPropertyType.String)
		{
			EditorGUI.PropertyField(position, property, label);
			return;
		}

		EditorGUI.BeginProperty(position, label, property);

		// 1. Split the field rect into the text field and the "Find/Create" button
		const float buttonWidth = 90f;
		Rect stringRect = new Rect(position.x, position.y, position.width - buttonWidth - 5f, position.height);
		Rect buttonRect = new Rect(position.x + position.width - buttonWidth, position.y, buttonWidth, position.height);

		EditorGUI.PropertyField(stringRect, property, label);

		// 2. Enable the button only when a non-empty target node ID is entered
		string targetID = property.stringValue;
		bool previousGuiEnabled = GUI.enabled;
		GUI.enabled = previousGuiEnabled && !string.IsNullOrWhiteSpace(targetID);

		if (GUI.Button(buttonRect, "Find/Create"))
		{
			SerializedObject serializedObject = property.serializedObject;

			// Defer expansion/creation until after OnGUI completes so Unity doesn't overwrite foldout states
			EditorApplication.delayCall += () => JumpToOrCreateNode(serializedObject, targetID);
		}

		GUI.enabled = previousGuiEnabled;
		EditorGUI.EndProperty();
	}

	private void JumpToOrCreateNode(SerializedObject serializedObject, string targetID)
	{
		if (serializedObject == null || serializedObject.targetObject == null) return;

		serializedObject.Update();

		SerializedProperty nodesProperty = serializedObject.FindProperty("_dialogueNodesList");
		if (nodesProperty == null) return;

		// 1. Search for an existing node with the matching ID
		int targetIndex = -1;
		for (int i = 0; i < nodesProperty.arraySize; i++)
		{
			SerializedProperty nodeProp = nodesProperty.GetArrayElementAtIndex(i);
			SerializedProperty idProp = nodeProp.FindPropertyRelative("NodeID");

			if (idProp != null && idProp.stringValue == targetID)
			{
				targetIndex = i;
				break;
			}
		}

		// 2. Append a clean new node if no existing node matched
		if (targetIndex == -1)
		{
			nodesProperty.arraySize++;
			targetIndex = nodesProperty.arraySize - 1;

			SerializedProperty newNodeProp = nodesProperty.GetArrayElementAtIndex(targetIndex);
			SerializedProperty newIdProp = newNodeProp.FindPropertyRelative("NodeID");
			if (newIdProp != null) newIdProp.stringValue = targetID;

			SerializedProperty linesProp = newNodeProp.FindPropertyRelative("DialogueLines");
			if (linesProp != null) linesProp.arraySize = 0;

			SerializedProperty optionsProp = newNodeProp.FindPropertyRelative("DialogueOptions");
			if (optionsProp != null) optionsProp.arraySize = 0;

			SerializedProperty eventsProp = newNodeProp.FindPropertyRelative("NodeEvents");
			if (eventsProp != null) eventsProp.arraySize = 0;

			SerializedProperty reqProp = newNodeProp.FindPropertyRelative("RequirementsList");
			if (reqProp != null) reqProp.arraySize = 0;

			SerializedProperty isEntryProp = newNodeProp.FindPropertyRelative("IsEntryNode");
			if (isEntryProp != null) isEntryProp.boolValue = false;

			SerializedProperty isImportantProp = newNodeProp.FindPropertyRelative("IsImportant");
			if (isImportantProp != null) isImportantProp.boolValue = false;

			SerializedProperty weightProp = newNodeProp.FindPropertyRelative("SelectionWeight");
			if (weightProp != null) weightProp.floatValue = 10f;

			Debug.Log($"[Dialogue System] Created missing node: '{targetID}'");
		}

		// 3. Expand only the target node and collapse all siblings
		nodesProperty.isExpanded = true;
		for (int i = 0; i < nodesProperty.arraySize; i++)
		{
			SerializedProperty nodeProp = nodesProperty.GetArrayElementAtIndex(i);
			nodeProp.isExpanded = i == targetIndex;
		}

		serializedObject.ApplyModifiedProperties();

		// Force the Inspector to drop its cached UI tree so the new foldout states render immediately
		ActiveEditorTracker.sharedTracker.ForceRebuild();
	}
}
