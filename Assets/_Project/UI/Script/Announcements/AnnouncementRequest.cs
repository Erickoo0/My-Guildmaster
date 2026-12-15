using System;
using UnityEngine;
/// <summary>
/// Preset styles mapped in <see cref="AnnouncementUI"/> to <see cref="AnnouncementStyleSo"/> assets.
/// </summary>
public enum AnnouncementPreset
{
	DefaultBanner,
	Danger,
	Toast,
	Unlock
}

/// <summary>
/// Payload describing a banner or corner notification toast dispatched via <see cref="EventBus"/>
/// </summary>
[Serializable]
public struct AnnouncementRequest
{
	public string Title;
	public string Message;
	public Sprite Icon;
	public AnnouncementPreset Preset;
	public AnnouncementStyleSo StyleOverride;
	public bool InterruptCurrent;

	public bool HasContent => !string.IsNullOrWhiteSpace(Title) || !string.IsNullOrWhiteSpace(Message);

	/// <summary>
	/// Creates a center/top banner announcement request (e.g., fainting, round start, location name, level-up).
	/// </summary>
	public static AnnouncementRequest Banner(
		string title,
		string message = null,
		AnnouncementPreset preset = AnnouncementPreset.DefaultBanner,
		Sprite icon = null,
		bool interruptCurrent = false,
		AnnouncementStyleSo styleOverride = null
	)
	{
		return new AnnouncementRequest
		{
			Title = title,
			Message = message,
			Icon = icon,
			Preset = preset,
			StyleOverride = styleOverride,
			InterruptCurrent = interruptCurrent
		};
	}

	/// <summary>
	/// Creates a smaller corner notification toast request (e.g., research finished, recipe unlocked, quest update).
	/// </summary>
	public static AnnouncementRequest Toast(
		string title,
		string message = null,
		Sprite icon = null,
		AnnouncementPreset preset = AnnouncementPreset.Toast,
		AnnouncementStyleSo styleOverride = null
	)
	{
		return new AnnouncementRequest
		{
			Title = title,
			Message = message,
			Icon = icon,
			Preset = preset,
			StyleOverride = styleOverride,
			InterruptCurrent = false
		};
	}
}
