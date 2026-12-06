/// <summary>
/// Contract for any UI element that supplies hover tooltip content to <see cref="MouseManager"/>.
/// </summary>
public interface ITooltipTarget
{
	/// <summary>
	/// Returns true when this UI element currently has valid tooltip data to display.
	/// </summary>
	bool HasTooltipData { get; }

	/// <summary>
	/// Primary heading displayed in the tooltip panel.
	/// </summary>
	string TooltipTitle { get; }

	/// <summary>
	/// Body description displayed in the tooltip panel.
	/// </summary>
	string TooltipDescription { get; }
}
