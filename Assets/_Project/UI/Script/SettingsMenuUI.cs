using TMPro;
using UnityEngine;
using UnityEngine.UI;
/// <summary>
/// Central Settings Menu UI Controller.
/// Volume sliders.
/// </summary>
public class SettingsMenuUI : MonoBehaviour
{
	[Header("Volume Sliders")]
	[SerializeField] private Slider _masterSlider;
	[SerializeField] private Slider _bgmSlider;
	[SerializeField] private Slider _sfxSlider;

	[Header("Volume Labels")]
	[SerializeField] private TextMeshProUGUI _masterVolumeLabel;
	[SerializeField] private TextMeshProUGUI _bgmVolumeLabel;
	[SerializeField] private TextMeshProUGUI _sfxVolumeLabel;

	#region UNITY_LIFECYCLE

	private void OnEnable()
	{
		// 1. Sync sliders to saved audio levels 
		RefreshSlidersFromAudioManager();

		// 2. Subscribe to live slider changes
		if (_masterSlider != null)
			_masterSlider.onValueChanged.AddListener(HandleMasterVolumeChanged);
		if (_bgmSlider != null)
			_bgmSlider.onValueChanged.AddListener(HandleBgmVolumeChanged);
		if (_sfxSlider != null)
			_sfxSlider.onValueChanged.AddListener(HandleSfxVolumeChanged);
	}

	private void OnDisable()
	{
		if (_masterSlider != null)
			_masterSlider.onValueChanged.RemoveListener(HandleMasterVolumeChanged);
		if (_bgmSlider != null)
			_bgmSlider.onValueChanged.RemoveListener(HandleBgmVolumeChanged);
		if (_sfxSlider != null)
			_sfxSlider.onValueChanged.RemoveListener(HandleSfxVolumeChanged);
	}

	#endregion

	#region EVENT_HANDLERS

	private void HandleMasterVolumeChanged(float volume)
	{
		AudioManager.Instance?.SetMasterVolume(volume);
		UpdatePercentLabel(_masterVolumeLabel, volume);
	}

	private void HandleBgmVolumeChanged(float volume)
	{
		AudioManager.Instance?.SetBgmVolume(volume);
		UpdatePercentLabel(_bgmVolumeLabel, volume);
	}

	private void HandleSfxVolumeChanged(float volume)
	{
		AudioManager.Instance?.SetSfxVolume(volume);
		UpdatePercentLabel(_sfxVolumeLabel, volume);
	}

	#endregion

	#region HELPERS

	private void RefreshSlidersFromAudioManager()
	{
		float master = AudioManager.Instance != null ? AudioManager.Instance.VolumeMaster : 1f;
		float bgm = AudioManager.Instance != null ? AudioManager.Instance.VolumeBgm : 1f;
		float sfx = AudioManager.Instance != null ? AudioManager.Instance.VolumeSfx : 1f;

		if (_masterSlider != null)
			_masterSlider.SetValueWithoutNotify(master);

		if (_bgmSlider != null)
			_bgmSlider.SetValueWithoutNotify(bgm);

		if (_sfxSlider != null)
			_sfxSlider.SetValueWithoutNotify(sfx);

		UpdatePercentLabel(_masterVolumeLabel, master);
		UpdatePercentLabel(_bgmVolumeLabel, bgm);
		UpdatePercentLabel(_sfxVolumeLabel, sfx);
	}

	private static void UpdatePercentLabel(TextMeshProUGUI label, float volume)
	{
		if (label == null)
			return;

		int percent = Mathf.RoundToInt(Mathf.Clamp01(volume)*100f);
		label.text = $"{percent}%";
	}

	#endregion
}
