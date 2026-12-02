using System;
/// <summary>
/// Base class for serializable actions executed on dialogue node completion or option selection.
/// </summary>
[Serializable]
public abstract class DialogueAction
{
	public abstract void Execute();
}
