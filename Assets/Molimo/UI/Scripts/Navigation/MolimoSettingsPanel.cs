using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MolimoByLulucaGameDev
{
    [Serializable]
    public struct MolimoSettingsData
    {
        public int ResolutionIndex;
        public bool Fullscreen;
        public bool VSync;
        public float MasterVolume;
        public float MusicVolume;
        public float SfxVolume;
        public int LanguageIndex;
    }

    /// <summary>
    /// Painel de Settings essencial do Main Menu (Video, Audio, Gameplay + Apply / Back).
    /// </summary>
    public class MolimoSettingsPanel : MonoBehaviour
    {
        [Header("Video")]
        [SerializeField] private TMP_Dropdown resolutionDropdown;
        [SerializeField] private Toggle fullscreenToggle;
        [SerializeField] private Toggle vsyncToggle;

        [Header("Audio")]
        [SerializeField] private Slider masterVolumeSlider;
        [SerializeField] private Slider musicVolumeSlider;
        [SerializeField] private Slider sfxVolumeSlider;

        [Header("Gameplay")]
        [SerializeField] private TMP_Dropdown languageDropdown;

        [Header("Ações")]
        [SerializeField] private Button applyButton;
        [SerializeField] private Button backButton;

        private static readonly Vector2Int[] SupportedResolutions =
        {
            new Vector2Int(1920, 1080),
            new Vector2Int(2560, 1080),
            new Vector2Int(3440, 1440)
        };

        private MolimoSettingsData _appliedSettings = new MolimoSettingsData
        {
            ResolutionIndex = 0,
            Fullscreen = true,
            VSync = true,
            MasterVolume = 0.85f,
            MusicVolume = 0.75f,
            SfxVolume = 0.85f,
            LanguageIndex = 0
        };

        public event Action<MolimoSettingsData> OnSettingsApplied;
        public event Action OnClosed;

        private void Awake()
        {
            if (resolutionDropdown != null && resolutionDropdown.options.Count == 0)
            {
                resolutionDropdown.AddOptions(new List<string>
                {
                    "1920 × 1080 (16:9)",
                    "2560 × 1080 (21:9)",
                    "3440 × 1440 (21:9)"
                });
            }

            if (languageDropdown != null && languageDropdown.options.Count == 0)
            {
                languageDropdown.AddOptions(new List<string> { "Português", "English" });
            }

            if (applyButton != null) applyButton.onClick.AddListener(ApplySettings);
            if (backButton != null) backButton.onClick.AddListener(CloseWithoutSaving);
        }

        public void Open()
        {
            gameObject.SetActive(true);
            SyncControlsFromData(_appliedSettings);
        }

        public void ApplySettings()
        {
            _appliedSettings = ReadControlsToData();

            int idx = Mathf.Clamp(_appliedSettings.ResolutionIndex, 0, SupportedResolutions.Length - 1);
            Vector2Int res = SupportedResolutions[idx];
            Screen.SetResolution(res.x, res.y, _appliedSettings.Fullscreen ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed);
            QualitySettings.vSyncCount = _appliedSettings.VSync ? 1 : 0;
            AudioListener.volume = Mathf.Clamp01(_appliedSettings.MasterVolume);

            UIAudioSettings uiAudioSettings = FindFirstObjectByType<UIAudioSettings>();
            if (uiAudioSettings != null)
            {
                uiAudioSettings.ApplyGameAudioSettings(_appliedSettings.MasterVolume, _appliedSettings.SfxVolume, true);
            }

            UIAudioManager.Instance?.Play(UISoundId.UI_Confirm);
            OnSettingsApplied?.Invoke(_appliedSettings);
        }

        public void CloseWithoutSaving()
        {
            UIAudioManager.Instance?.Play(UISoundId.UI_Back);
            SyncControlsFromData(_appliedSettings);
            gameObject.SetActive(false);
            MolimoUIInputController.Instance?.PopAndRestoreFocus();
            OnClosed?.Invoke();
        }

        private void SyncControlsFromData(MolimoSettingsData data)
        {
            if (resolutionDropdown != null) resolutionDropdown.value = data.ResolutionIndex;
            if (fullscreenToggle != null) fullscreenToggle.isOn = data.Fullscreen;
            if (vsyncToggle != null) vsyncToggle.isOn = data.VSync;
            if (masterVolumeSlider != null) masterVolumeSlider.value = data.MasterVolume;
            if (musicVolumeSlider != null) musicVolumeSlider.value = data.MusicVolume;
            if (sfxVolumeSlider != null) sfxVolumeSlider.value = data.SfxVolume;
            if (languageDropdown != null) languageDropdown.value = data.LanguageIndex;
        }

        private MolimoSettingsData ReadControlsToData()
        {
            return new MolimoSettingsData
            {
                ResolutionIndex = resolutionDropdown != null ? resolutionDropdown.value : 0,
                Fullscreen = fullscreenToggle == null || fullscreenToggle.isOn,
                VSync = vsyncToggle == null || vsyncToggle.isOn,
                MasterVolume = masterVolumeSlider != null ? masterVolumeSlider.value : 0.85f,
                MusicVolume = musicVolumeSlider != null ? musicVolumeSlider.value : 0.75f,
                SfxVolume = sfxVolumeSlider != null ? sfxVolumeSlider.value : 0.85f,
                LanguageIndex = languageDropdown != null ? languageDropdown.value : 0
            };
        }
    }
}
