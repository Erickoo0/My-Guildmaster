using UnityEngine;
/// <summary>
/// Contract for components that can orient an entity toward a cardinal FacingDirection.
/// </summary>
public interface IFaceable
{
	public void FaceDirection(FacingDirection faceDirection);
}

/// <summary>
/// Cardinal facing orientations for 2D top-down entities.
/// </summary>
public enum FacingDirection
{
	Up,
	Down,
	Left,
	Right,
	None // Preserves current orientation without forcing a change
}

/// <summary>
/// Conversion helpers for FacingDirection values.
/// </summary>
public static class FacingDirectionExtension
{
	/// <summary>
	/// Converts a FacingDirection enum Value into its unit Vector2 direction.
	/// </summary>
	public static Vector2 ToVector2(this FacingDirection facingDirection)
	{
		return facingDirection switch
		{
			FacingDirection.Up => Vector2.up,
			FacingDirection.Down => Vector2.down,
			FacingDirection.Left => Vector2.left,
			FacingDirection.Right => Vector2.right,
			_ => Vector2.zero,
		};
	}
}
