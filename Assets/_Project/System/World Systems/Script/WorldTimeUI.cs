using TMPro;
using UnityEngine;
/// <summary>
/// Displays the formatted date and time from WorldTimeCalendar in the HUD.
/// </summary>
public class WorldTimeUI : MonoBehaviour
{
	[Header("References")]
	[SerializeField] private TextMeshProUGUI worldTimeText;

	private WorldTimeCalendar _worldTimeCalendar;

	private void Awake()
	{
		_worldTimeCalendar = GetComponent<WorldTimeCalendar>();
	}

	private void OnEnable()
	{
		if (_worldTimeCalendar == null)
		{
			Debug.LogWarning("[WorldTimeUI] Missing WorldTimeCalendar component on this GameObject.", this);
			return;
		}

		// Subscribe to calendar completion so UI never reads stale date/time before WorldTimeCalendar updates
		_worldTimeCalendar.OnCalendarUpdated += HandleCalendarUpdated;

		if (WorldTime.HasInitializedTime)
			HandleCalendarUpdated();
	}

	private void OnDisable()
	{
		if (_worldTimeCalendar != null)
			_worldTimeCalendar.OnCalendarUpdated -= HandleCalendarUpdated;
	}

	private void HandleCalendarUpdated()
	{
		if (worldTimeText == null || _worldTimeCalendar == null) return;

		worldTimeText.text = _worldTimeCalendar.GetDate();
	}
}
