using System;
using UnityEngine;
/// <summary>
/// Base polymorphic condition evaluated by quests, dialogues, skills, and NPC override states.
/// </summary>
[Serializable]
public abstract class Requirement
{
	/// <summary>
	/// Evaluates whether this requirement is currently satisfied.
	/// </summary>
	public abstract bool IsMet(GameObject context = null);

	/// <summary>
	/// Formats a human-readable progress string for UI displays such as quest logs.
	/// </summary>
	public virtual string GetProgressText(GameObject context = null) => IsMet(context) ? "Completed" : "Incomplete";
}
