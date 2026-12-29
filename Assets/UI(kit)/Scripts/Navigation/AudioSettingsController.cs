using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MolimoByLulucaGameDev
{
    /// <summary>
    /// Controlador da secção Audio em Settings:
    /// Master Volume, Music Volume, SFX Volume e UI Volume ligados em tempo real aos canais de áudio.
    /// </summary>
    public class AudioSettingsController : MonoBehaviour
    {
        [SerializeField] private Slider masterVolumeSlider;
        [SerializeField] private Slider musicVolumeSlider;
        [SerializeField] private Slider sfxVolumeSlider;
        [SerializeField] private Slider uiVolumeSlider;

        [SerializeField] private TMP_Text masterValueText;
        [SerializeField] private TMP_Text musicValueText;
        [SerializeField] private TMP_Text sfxValueText;
        [SerializeField] private TMP_Text uiValueText;

        public event Action OnValuesChanged;

        private bool _suppressCallbacks;

        private void Awake()
        {
            if (masterVolumeSlider != null) masterVolumeSlider.onValueChanged.AddListener(_ => NotifyLivePreview());
            if (musicVolumeSlider != null) musicVolumeSlider.onValueChanged.AddListener(_ => NotifyLivePreview());
            if (sfxVolumeSlider != null) sfxVolumeSlider.onValueChanged.AddListener(_ => NotifyLivePreview());
            if (uiVolumeSlider != null) uiVolumeSlider.onValueChanged.AddListener(_ => NotifyLivePreview());
        }

        public void BindFromData(MolimoGameSettingsData data)
        {
            if (data == null) return;
            _suppressCallbacks = true;
            if (masterVolumeSlider != null) masterVolumeSlider.value = data.masterVolume;
            if (musicVolumeSlider != null) musicVolumeSlider.value = data.musicVolume;
            if (sfxVolumeSlider != null) sfxVolumeSlider.value = data.sfxVolume;
            if (uiVolumeSlider != null) uiVolumeSlider.value = data.uiVolume;
            _suppressCallbacks = false;
            RefreshLabels();
        }

        public void WriteToData(MolimoGameSettingsData data)
        {
            if (data == null) return;
            if (masterVolumeSlider != null) data.masterVolume = masterVolumeSlider.value;
            if (musicVolumeSlider != null) data.musicVolume = musicVolumeSlider.value;
            if (sfxVolumeSlider != null) data.sfxVolume = sfxVolumeSlider.value;
            if (uiVolumeSlider != null) data.uiVolume = uiVolumeSlider.value;
        }

        private void NotifyLivePreview()
        {
            RefreshLabels();
            if (_suppressCallbacks) return;

            float m = masterVolumeSlider != null ? masterVolumeSlider.value : 0.85f;
            float mu = musicVolumeSlider != null ? musicVolumeSlider.value : 0.75f;
            float sfx = sfxVolumeSlider != null ? sfxVolumeSlider.value : 0.85f;
            float ui = uiVolumeSlider != null ? uiVolumeSlider.value : 0.85f;

            AudioListener.volume = Mathf.Clamp01(m);
            UIAudioSettings uiAudio = FindFirstObjectByType<UIAudioSettings>();
            if (uiAudio != null)
            {
                uiAudio.ApplyAllChannels(m, mu, sfx, ui, true);
            }

            OnValuesChanged?.Invoke();
        }

        private void RefreshLabels()
        {
            if (masterValueText != null && masterVolumeSlider != null)
                masterValueText.text = $"{Mathf.RoundToInt(masterVolumeSlider.value * 100f)}%";
            if (musicValueText != null && musicVolumeSlider != null)
                musicValueText.text = $"{Mathf.RoundToInt(musicVolumeSlider.value * 100f)}%";
            if (sfxValueText != null && sfxVolumeSlider != null)
                sfxValueText.text = $"{Mathf.RoundToInt(sfxVolumeSlider.value * 100f)}%";
            if (uiValueText != null && uiVolumeSlider != null)
                uiValueText.text = $"{Mathf.RoundToInt(uiVolumeSlider.value * 100f)}%";
        }
    }
}
