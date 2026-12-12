using UnityEngine;
/// <summary>
/// Optional interface for <see cref="IInteractable"/> objects that provide a custom world-space
/// interaction anchor for proximity checks instead of using their root transform Position.
/// </summary>
public interface IInteractionPointProvider
{
	Vector2 GetInteractionPoint();
}
