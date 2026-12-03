using System;
using UnityEngine;
using UnityEngine.Audio;

namespace MolimoByLulucaGameDev
{
    /// <summary>
    /// Controla e persiste as preferências de volume e ativação dos sons da interface,
    /// integrando com o AudioMixer oficial (Master / Music / SFX / UI).
    /// </summary>
    public class UIAudioSettings : MonoBehaviour
    {
        private const string PrefUiMasterVol = "Molimo_UI_MasterVolume";
        private const string PrefUiSfxVol = "Molimo_UI_SfxVolume";
        private const string PrefUiEnabled = "Molimo_UI_AudioEnabled";

        [Header("Audio Mixer")]
        [SerializeField] private AudioMixer targetMixer;
        [SerializeField] private string masterVolumeParam = "MasterVolume";
        [SerializeField] private string uiVolumeParam = "UIVolume";

        [Header("Valores Padrão (0..1)")]
        [Range(0f, 1f)] [SerializeField] private float masterUiVolume = 1.0f;
        [Range(0f, 1f)] [SerializeField] private float uiEffectsVolume = 0.85f;
        [SerializeField] private bool uiAudioEnabled = true;

        public float MasterUiVolume => masterUiVolume;
        public float UiEffectsVolume => uiEffectsVolume;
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
            return Mathf.Clamp01(masterUiVolume) * Mathf.Clamp01(uiEffectsVolume);
        }

        public void SetMasterUiVolume(float normalized01)
        {
            masterUiVolume = Mathf.Clamp01(normalized01);
            SaveAndApply();
        }

        public void SetUiEffectsVolume(float normalized01)
        {
            uiEffectsVolume = Mathf.Clamp01(normalized01);
            SaveAndApply();
        }

        public void SetUiAudioEnabled(bool enabled)
        {
            uiAudioEnabled = enabled;
            SaveAndApply();
        }

        /// <summary>
        /// Sincroniza com o painel Settings do jogo (ex.: MolimoSettingsPanel).
        /// </summary>
        public void ApplyGameAudioSettings(float gameMaster01, float gameUi01, bool enabled)
        {
            masterUiVolume = Mathf.Clamp01(gameMaster01);
            uiEffectsVolume = Mathf.Clamp01(gameUi01);
            uiAudioEnabled = enabled;
            SaveAndApply();
        }

        public void ApplyToMixer()
        {
            if (targetMixer == null) return;

            if (!string.IsNullOrEmpty(masterVolumeParam))
            {
                targetMixer.SetFloat(masterVolumeParam, LinearToDecibels(masterUiVolume));
            }

            if (!string.IsNullOrEmpty(uiVolumeParam))
            {
                float uiLinear = uiAudioEnabled ? uiEffectsVolume : 0f;
                targetMixer.SetFloat(uiVolumeParam, LinearToDecibels(uiLinear));
            }
        }

        private void SaveAndApply()
        {
            PlayerPrefs.SetFloat(PrefUiMasterVol, masterUiVolume);
            PlayerPrefs.SetFloat(PrefUiSfxVol, uiEffectsVolume);
            PlayerPrefs.SetInt(PrefUiEnabled, uiAudioEnabled ? 1 : 0);
            PlayerPrefs.Save();

            ApplyToMixer();
            OnSettingsChanged?.Invoke();
        }

        private void LoadPreferences()
        {
            if (PlayerPrefs.HasKey(PrefUiMasterVol))
                masterUiVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(PrefUiMasterVol, masterUiVolume));
            if (PlayerPrefs.HasKey(PrefUiSfxVol))
                uiEffectsVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(PrefUiSfxVol, uiEffectsVolume));
            if (PlayerPrefs.HasKey(PrefUiEnabled))
                uiAudioEnabled = PlayerPrefs.GetInt(PrefUiEnabled, 1) == 1;
        }

        private static float LinearToDecibels(float linear)
        {
            if (linear <= 0.0001f) return -80f;
            return Mathf.Log10(Mathf.Clamp(linear, 0.0001f, 1f)) * 20f;
        }
    }
}
