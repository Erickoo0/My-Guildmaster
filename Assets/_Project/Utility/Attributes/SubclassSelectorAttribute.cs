using System;
using UnityEngine;
/// <summary>
/// Marks a <c>[SerializeReference]</c> field to render a concrete subclass picker dropdown in the Inspector.
/// </summary>
[AttributeUsage(AttributeTargets.Field)]
public class SubclassSelectorAttribute : PropertyAttribute
{}
