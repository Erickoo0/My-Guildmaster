using System;
using UnityEngine;
/// <summary>
/// Marks a serialized reference field to be selected from a custom hierarchy dropdown filtered by <see cref="TargetType"/>.
/// </summary>
public class HierarchySelectorAttribute : PropertyAttribute
{

	public HierarchySelectorAttribute(Type targetType)
	{
		TargetType = targetType;
	}
	public Type TargetType { get; private set; }
}
