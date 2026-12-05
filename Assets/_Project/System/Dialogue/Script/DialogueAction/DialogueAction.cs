using System;
/// <summary>
/// Base class for serializable actions executed on dialogue node completion or option selection.
/// </summary>
[Serializable]
public abstract class DialogueAction
{
	/// <summary>
	/// Executes this dialogue action's behavior.
	/// </summary>
	public abstract void Execute();
}
