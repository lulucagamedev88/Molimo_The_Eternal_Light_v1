using System;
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
        public float UiVolume;
        public int LanguageIndex;
    }

    /// <summary>
    /// Painel completo de Settings de MOLIMO — A Luz Eterna:
    /// Categorias: Control (Gamepad + Keyboard + Deadzone + Sensitivity + Reset),
    /// Audio (Master, Music, SFX, UI), Language (Português / English marcados como Temporarily Unavailable),
    /// e Display (Resolution, Fullscreen / Windowed / Borderless, VSync, Apply / Cancel).
    /// </summary>
    public class MolimoSettingsPanel : MonoBehaviour
    {
        [Header("Controladores Modulares")]
        [SerializeField] private SettingsNavigationController navigationController;
        [SerializeField] private AudioSettingsController audioController;
        [SerializeField] private DisplaySettingsController displayController;

        [Header("Secção Control")]
        [SerializeField] private Slider leftDeadzoneSlider;
        [SerializeField] private Slider sensitivitySlider;
        [SerializeField] private Toggle vibrationToggle;
        [SerializeField] private Button restoreDefaultControlsButton;

        [Header("Secção Language (Temporariamente Indisponível)")]
        [SerializeField] private TMP_Text languageNoticeText;
        [SerializeField] private Button portugueseOptionDisabledButton;
        [SerializeField] private Button englishOptionDisabledButton;

        [Header("Fallback Legado (Compatibilidade)")]
        [SerializeField] private TMP_Dropdown resolutionDropdown;
        [SerializeField] private Toggle fullscreenToggle;
        [SerializeField] private Toggle vsyncToggle;
        [SerializeField] private Slider masterVolumeSlider;
        [SerializeField] private Slider musicVolumeSlider;
        [SerializeField] private Slider sfxVolumeSlider;

        [Header("Ações Globais")]
        [SerializeField] private Button applyButton;
        [SerializeField] private Button backButton;

        private MolimoGameSettingsData _snapshotBeforeEdit;

        public event Action<MolimoSettingsData> OnSettingsApplied;
        public event Action OnClosed;

        private void Awake()
        {
            if (applyButton != null) applyButton.onClick.AddListener(ApplySettings);
            if (backButton != null) backButton.onClick.AddListener(CloseWithoutSaving);
            if (restoreDefaultControlsButton != null) restoreDefaultControlsButton.onClick.AddListener(RestoreDefaultControls);

            ConfigureLanguageUnavailableVisuals();
        }

        private void OnEnable()
        {
            if (MolimoInputManager.Instance != null)
            {
                MolimoInputManager.Instance.OnUIPreviousTabPressed += HandlePrevTab;
                MolimoInputManager.Instance.OnUINextTabPressed += HandleNextTab;
            }
        }

        private void OnDisable()
        {
            if (MolimoInputManager.Instance != null)
            {
                MolimoInputManager.Instance.OnUIPreviousTabPressed -= HandlePrevTab;
                MolimoInputManager.Instance.OnUINextTabPressed -= HandleNextTab;
            }
        }

        public void Open()
        {
            gameObject.SetActive(true);
            SettingsManager mgr = SettingsManager.EnsureExists();
            _snapshotBeforeEdit = mgr.Current.Clone();

            BindAllSections(_snapshotBeforeEdit);
            if (navigationController != null)
            {
                navigationController.SelectCategory(MolimoSettingsCategory.Control, false);
            }
            ConfigureLanguageUnavailableVisuals();
            MolimoInputManager.Instance?.SetState(MolimoInputState.Settings);
        }

        public void RestoreDefaultControls()
        {
            SettingsManager mgr = SettingsManager.EnsureExists();
            mgr.RestoreDefaultControls();
            BindControlSection(mgr.Current);
            UIAudioManager.Instance?.PlayEnter();
        }

        public void ApplySettings()
        {
            SettingsManager mgr = SettingsManager.EnsureExists();
            MolimoGameSettingsData next = mgr.Current.Clone();

            ReadControlSection(next);
            if (audioController != null)
            {
                audioController.WriteToData(next);
            }
            else
            {
                if (masterVolumeSlider != null) next.masterVolume = masterVolumeSlider.value;
                if (musicVolumeSlider != null) next.musicVolume = musicVolumeSlider.value;
                if (sfxVolumeSlider != null) next.sfxVolume = sfxVolumeSlider.value;
            }

            if (displayController != null)
            {
                displayController.WriteToData(next);
            }
            else
            {
                if (fullscreenToggle != null) next.displayMode = fullscreenToggle.isOn ? MolimoDisplayMode.Borderless : MolimoDisplayMode.Windowed;
                if (vsyncToggle != null) next.vSyncEnabled = vsyncToggle.isOn;
            }

            mgr.ApplyAndSave(next, applyDisplay: true);
            _snapshotBeforeEdit = mgr.Current.Clone();

            UIAudioManager.Instance?.PlayEnter();
            OnSettingsApplied?.Invoke(new MolimoSettingsData
            {
                ResolutionIndex = resolutionDropdown != null ? resolutionDropdown.value : 0,
                Fullscreen = next.displayMode != MolimoDisplayMode.Windowed,
                VSync = next.vSyncEnabled,
                MasterVolume = next.masterVolume,
                MusicVolume = next.musicVolume,
                SfxVolume = next.sfxVolume,
                UiVolume = next.uiVolume,
                LanguageIndex = 0
            });
        }

        public void CloseWithoutSaving()
        {
            UIAudioManager.Instance?.PlayExit();
            if (_snapshotBeforeEdit != null)
            {
                SettingsManager.EnsureExists().ApplyAndSave(_snapshotBeforeEdit, applyDisplay: false);
                BindAllSections(_snapshotBeforeEdit);
            }

            UITransitionController.EnsureExists().FadeBetweenUIActions(() =>
            {
                gameObject.SetActive(false);
                MolimoUIInputController.Instance?.PopAndRestoreFocus();
                OnClosed?.Invoke();
            });
        }

        private void BindAllSections(MolimoGameSettingsData data)
        {
            BindControlSection(data);
            audioController?.BindFromData(data);
            displayController?.BindFromData(data);
        }

        private void BindControlSection(MolimoGameSettingsData data)
        {
            if (data == null) return;
            if (leftDeadzoneSlider != null) leftDeadzoneSlider.value = data.leftStickDeadzone;
            if (sensitivitySlider != null) sensitivitySlider.value = data.movementSensitivity;
            if (vibrationToggle != null) vibrationToggle.isOn = data.vibrationEnabled;
        }

        private void ReadControlSection(MolimoGameSettingsData data)
        {
            if (data == null) return;
            if (leftDeadzoneSlider != null)
            {
                data.leftStickDeadzone = leftDeadzoneSlider.value;
                data.rightStickDeadzone = leftDeadzoneSlider.value;
            }
            if (sensitivitySlider != null) data.movementSensitivity = sensitivitySlider.value;
            if (vibrationToggle != null) data.vibrationEnabled = vibrationToggle.isOn;
        }

        private void ConfigureLanguageUnavailableVisuals()
        {
            if (languageNoticeText != null)
            {
                languageNoticeText.text = "TEMPORARILY UNAVAILABLE — Localização ainda não implementada nesta versão.";
            }
            if (portugueseOptionDisabledButton != null)
            {
                portugueseOptionDisabledButton.interactable = false;
            }
            if (englishOptionDisabledButton != null)
            {
                englishOptionDisabledButton.interactable = false;
            }
        }

        private void HandlePrevTab()
        {
            if (gameObject.activeInHierarchy) navigationController?.CycleCategory(-1);
        }

        private void HandleNextTab()
        {
            if (gameObject.activeInHierarchy) navigationController?.CycleCategory(1);
        }
    }
}
