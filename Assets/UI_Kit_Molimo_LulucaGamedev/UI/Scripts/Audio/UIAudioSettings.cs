using System;
using UnityEngine;
using UnityEngine.Audio;

namespace MolimoByLulucaGameDev
{
    /// <summary>
    /// Controla e persiste os volumes Master, Music, SFX e UI de MOLIMO,
    /// sincronizando com AudioListener, UIAudioManager e AudioMixer oficial.
    /// </summary>
    public class UIAudioSettings : MonoBehaviour
    {
        private const string PrefMasterVol = "Molimo_Audio_MasterVolume";
        private const string PrefMusicVol = "Molimo_Audio_MusicVolume";
        private const string PrefSfxVol = "Molimo_Audio_SfxVolume";
        private const string PrefUiVol = "Molimo_Audio_UiVolume";
        private const string PrefUiEnabled = "Molimo_UI_AudioEnabled";

        [Header("Audio Mixer")]
        [SerializeField] private AudioMixer targetMixer;
        [SerializeField] private string masterVolumeParam = "MasterVolume";
        [SerializeField] private string musicVolumeParam = "MusicVolume";
        [SerializeField] private string sfxVolumeParam = "SFXVolume";
        [SerializeField] private string uiVolumeParam = "UIVolume";

        [Header("Valores Padrão (0..1)")]
        [Range(0f, 1f)] [SerializeField] private float masterVolume = 0.85f;
        [Range(0f, 1f)] [SerializeField] private float musicVolume = 0.75f;
        [Range(0f, 1f)] [SerializeField] private float sfxVolume = 0.85f;
        [Range(0f, 1f)] [SerializeField] private float uiVolume = 0.85f;
        [SerializeField] private bool uiAudioEnabled = true;

        public float MasterVolume => masterVolume;
        public float MusicVolume => musicVolume;
        public float SfxVolume => sfxVolume;
        public float UiEffectsVolume => uiVolume;
        public float MasterUiVolume => masterVolume;
        public bool UiAudioEnabled => uiAudioEnabled;

        public event Action OnSettingsChanged;

        private void Awake()
        {
            LoadPreferences();
            ApplyToMixer();
        }

        public float GetEffectiveGain()
        {
            if (!uiAudioEnabled) return 0f;
            return Mathf.Clamp01(masterVolume) * Mathf.Clamp01(uiVolume);
        }

        public void SetMasterVolume(float normalized01)
        {
            masterVolume = Mathf.Clamp01(normalized01);
            SaveAndApply();
        }

        public void SetMusicVolume(float normalized01)
        {
            musicVolume = Mathf.Clamp01(normalized01);
            SaveAndApply();
        }

        public void SetSfxVolume(float normalized01)
        {
            sfxVolume = Mathf.Clamp01(normalized01);
            SaveAndApply();
        }

        public void SetUiEffectsVolume(float normalized01)
        {
            uiVolume = Mathf.Clamp01(normalized01);
            SaveAndApply();
        }

        public void SetMasterUiVolume(float normalized01) => SetMasterVolume(normalized01);

        public void SetUiAudioEnabled(bool enabled)
        {
            uiAudioEnabled = enabled;
            SaveAndApply();
        }

        public void ApplyAllChannels(float master01, float music01, float sfx01, float ui01, bool enabled = true)
        {
            masterVolume = Mathf.Clamp01(master01);
            musicVolume = Mathf.Clamp01(music01);
            sfxVolume = Mathf.Clamp01(sfx01);
            uiVolume = Mathf.Clamp01(ui01);
            uiAudioEnabled = enabled;
            SaveAndApply();
        }

        public void ApplyGameAudioSettings(float gameMaster01, float gameUi01, bool enabled)
        {
            masterVolume = Mathf.Clamp01(gameMaster01);
            uiVolume = Mathf.Clamp01(gameUi01);
            uiAudioEnabled = enabled;
            SaveAndApply();
        }

        public void ApplyToMixer()
        {
            AudioListener.volume = Mathf.Clamp01(masterVolume);
            if (targetMixer == null) return;

            if (!string.IsNullOrEmpty(masterVolumeParam))
                targetMixer.SetFloat(masterVolumeParam, LinearToDecibels(masterVolume));
            if (!string.IsNullOrEmpty(musicVolumeParam))
                targetMixer.SetFloat(musicVolumeParam, LinearToDecibels(musicVolume));
            if (!string.IsNullOrEmpty(sfxVolumeParam))
                targetMixer.SetFloat(sfxVolumeParam, LinearToDecibels(sfxVolume));
            if (!string.IsNullOrEmpty(uiVolumeParam))
                targetMixer.SetFloat(uiVolumeParam, LinearToDecibels(uiAudioEnabled ? uiVolume : 0f));
        }

        private void SaveAndApply()
        {
            PlayerPrefs.SetFloat(PrefMasterVol, masterVolume);
            PlayerPrefs.SetFloat(PrefMusicVol, musicVolume);
            PlayerPrefs.SetFloat(PrefSfxVol, sfxVolume);
            PlayerPrefs.SetFloat(PrefUiVol, uiVolume);
            PlayerPrefs.SetInt(PrefUiEnabled, uiAudioEnabled ? 1 : 0);
            PlayerPrefs.Save();

            ApplyToMixer();
            OnSettingsChanged?.Invoke();
        }

        private void LoadPreferences()
        {
            masterVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(PrefMasterVol, masterVolume));
            musicVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(PrefMusicVol, musicVolume));
            sfxVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(PrefSfxVol, sfxVolume));
            uiVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(PrefUiVol, uiVolume));
            uiAudioEnabled = PlayerPrefs.GetInt(PrefUiEnabled, 1) == 1;
        }

        private static float LinearToDecibels(float linear)
        {
            if (linear <= 0.0001f) return -80f;
            return Mathf.Log10(Mathf.Clamp(linear, 0.0001f, 1f)) * 20f;
        }
    }
}
