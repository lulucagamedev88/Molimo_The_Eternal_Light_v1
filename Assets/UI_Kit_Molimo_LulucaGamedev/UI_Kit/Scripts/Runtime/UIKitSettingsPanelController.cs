using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace MolimoByLulucaGameDev
{
    /// <summary>
    /// Controlador partilhado da janela DEFINIÇÕES (usado identicamente no Main Menu e no Pause Menu).
    /// Espelha rigorosamente o estilo HLD outline-free do Preview:
    /// - Navegação lateral sem contorno (fundo #DFCFA6 / texto #0D0B09 quando ativo/focado)
    /// - Sliders thin-track com leitura numérica mono (ou MUTE quando silenciado)
    /// - Toggles outline-free ("LIGADO" / "DESATIVADO")
    /// - Diagramas reais Gamepad vs Teclado + Rato com colunas de atalhos coloridos
    /// - Suporte completo a Gamepad (LB/RB, D-Pad Esquerda/Direita, B Voltar) + Rato/Teclado.
    /// </summary>
    public class UIKitSettingsPanelController : MonoBehaviour
    {
        private static readonly string[] Languages = { "pt-PT", "en-US", "es-ES" };
        private static readonly string[] LanguageLabels = { "PORTUGUÊS", "ENGLISH", "ESPAÑOL" };
        private static readonly string[] Resolutions = { "1920x1080", "1366x768", "2560x1440", "3840x2160", "3440x1440", "2560x1080" };
        private static readonly string[] DisplayModes = { "Fullscreen", "Windowed", "Borderless" };

        [Header("Cabeçalho")]
        public TextMeshProUGUI titleText;
        public TextMeshProUGUI metaText;

        [Header("Navegação Lateral (4 Secções)")]
        public Button[] navButtons = new Button[4];
        public GameObject[] sectionPanels = new GameObject[4];

        [Header("Controlo")]
        public Button schemeRowButton;
        public Button schemePrevButton;
        public Button schemeNextButton;
        public TextMeshProUGUI schemeValueText;
        public GameObject gamepadOptionsGroup;
        public Button sensitivityRowButton;
        public Slider sensitivitySlider;
        public TextMeshProUGUI sensitivityValueText;
        public Button deadzoneRowButton;
        public Slider deadzoneSlider;
        public TextMeshProUGUI deadzoneValueText;
        public Button vibrationToggleButton;
        public TextMeshProUGUI vibrationValueText;
        public GameObject gamepadGuideContainer;
        public GameObject kmGuideContainer;

        [Header("Áudio")]
        public Button mutedToggleButton;
        public TextMeshProUGUI mutedValueText;
        public Button masterRowButton;
        public Slider masterSlider;
        public TextMeshProUGUI masterValueText;
        public Button musicRowButton;
        public Slider musicSlider;
        public TextMeshProUGUI musicValueText;
        public Button sfxRowButton;
        public Slider sfxSlider;
        public TextMeshProUGUI sfxValueText;
        public Button uiRowButton;
        public Slider uiSlider;
        public TextMeshProUGUI uiValueText;

        [Header("Idioma")]
        public Button languageRowButton;
        public Button languagePrevButton;
        public Button languageNextButton;
        public TextMeshProUGUI languageValueText;
        public TextMeshProUGUI languageCodeText;

        [Header("Ecrã")]
        public Button resRowButton;
        public Button resPrevButton;
        public Button resNextButton;
        public TextMeshProUGUI resValueText;
        public Button modeRowButton;
        public Button modePrevButton;
        public Button modeNextButton;
        public TextMeshProUGUI modeValueText;
        public Button vsyncToggleButton;
        public TextMeshProUGUI vsyncValueText;

        [Header("Rodapé")]
        public Button resetButton;
        public Button backButton;

        public event Action OnBackRequested;

        private int _activeSection;
        private bool _wired;
        private readonly Dictionary<Slider, Action<float>> _thinTrackSyncs = new Dictionary<Slider, Action<float>>();

        public int ActiveSection => _activeSection;

        private void Awake()
        {
            WireEventsOnce();
        }

        private void Start()
        {
            WireEventsOnce();
            SetSection(0, playSound: false);
            RefreshUI();
            if (UIKitSession.Instance != null)
                UIKitSession.Instance.OnSessionChanged += RefreshUI;
        }

        private void OnEnable()
        {
            WireEventsOnce();
            RefreshUI();
        }

        private void OnDestroy()
        {
            if (UIKitSession.Instance != null)
                UIKitSession.Instance.OnSessionChanged -= RefreshUI;
        }

        private void Update()
        {
            if (!gameObject.activeInHierarchy) return;

            var gp = Gamepad.current;
            var kb = Keyboard.current;

            if (gp != null)
            {
                if (gp.leftShoulder.wasPressedThisFrame)
                    SetSection((_activeSection + 3) % 4, playSound: true);
                else if (gp.rightShoulder.wasPressedThisFrame)
                    SetSection((_activeSection + 1) % 4, playSound: true);

                int dir = 0;
                if (gp.dpad.left.wasPressedThisFrame) dir = -1;
                else if (gp.dpad.right.wasPressedThisFrame) dir = 1;
                if (dir != 0)
                    HandleHorizontalStep(dir);
            }

            if (kb != null)
            {
                if (kb.qKey.wasPressedThisFrame)
                    SetSection((_activeSection + 3) % 4, playSound: true);
                else if (kb.eKey.wasPressedThisFrame)
                    SetSection((_activeSection + 1) % 4, playSound: true);

                int kDir = 0;
                if (kb.leftArrowKey.wasPressedThisFrame) kDir = -1;
                else if (kb.rightArrowKey.wasPressedThisFrame) kDir = 1;
                if (kDir != 0)
                    HandleHorizontalStep(kDir);
            }
        }

        private void WireEventsOnce()
        {
            if (_wired) return;
            _wired = true;

            for (int i = 0; i < navButtons.Length; i++)
            {
                int sec = i;
                if (navButtons[i] != null)
                    navButtons[i].onClick.AddListener(() => SetSection(sec, playSound: true));
            }

            // Controlo
            if (schemeRowButton != null) schemeRowButton.onClick.AddListener(ToggleControlScheme);
            if (schemePrevButton != null) schemePrevButton.onClick.AddListener(ToggleControlScheme);
            if (schemeNextButton != null) schemeNextButton.onClick.AddListener(ToggleControlScheme);

            BindSlider(sensitivitySlider, 0.5f, 2.0f, v =>
            {
                if (UIKitSession.Instance == null) return;
                UIKitSession.Instance.settings.sensitivity = Mathf.Round(Mathf.Clamp(v, 0.5f, 2.0f) * 20f) / 20f;
                UIKitSession.Instance.SaveSettings();
            });
            BindSlider(deadzoneSlider, 0.05f, 0.4f, v =>
            {
                if (UIKitSession.Instance == null) return;
                UIKitSession.Instance.settings.deadzone = Mathf.Round(Mathf.Clamp(v, 0.05f, 0.4f) * 100f) / 100f;
                UIKitSession.Instance.SaveSettings();
            });
            if (vibrationToggleButton != null)
                vibrationToggleButton.onClick.AddListener(() =>
                {
                    if (UIKitSession.Instance == null) return;
                    UIKitSession.Instance.settings.vibration = !UIKitSession.Instance.settings.vibration;
                    UIKitAudioManager.PlaySafe(UIKitSoundId.Select);
                    UIKitSession.Instance.SaveSettings();
                });

            // Áudio
            if (mutedToggleButton != null)
                mutedToggleButton.onClick.AddListener(() =>
                {
                    if (UIKitSession.Instance == null) return;
                    UIKitSession.Instance.settings.muted = !UIKitSession.Instance.settings.muted;
                    UIKitAudioManager.PlaySafe(UIKitSoundId.Select);
                    UIKitSession.Instance.SaveSettings();
                });

            BindSlider(masterSlider, 0f, 100f, v =>
            {
                if (UIKitSession.Instance == null) return;
                UIKitSession.Instance.settings.masterVolume = Mathf.RoundToInt(Mathf.Clamp(v, 0f, 100f));
                UIKitSession.Instance.SaveSettings();
            });
            BindSlider(musicSlider, 0f, 100f, v =>
            {
                if (UIKitSession.Instance == null) return;
                UIKitSession.Instance.settings.musicVolume = Mathf.RoundToInt(Mathf.Clamp(v, 0f, 100f));
                UIKitSession.Instance.SaveSettings();
            });
            BindSlider(sfxSlider, 0f, 100f, v =>
            {
                if (UIKitSession.Instance == null) return;
                UIKitSession.Instance.settings.sfxVolume = Mathf.RoundToInt(Mathf.Clamp(v, 0f, 100f));
                UIKitSession.Instance.SaveSettings();
            });
            BindSlider(uiSlider, 0f, 100f, v =>
            {
                if (UIKitSession.Instance == null) return;
                UIKitSession.Instance.settings.uiVolume = Mathf.RoundToInt(Mathf.Clamp(v, 0f, 100f));
                UIKitSession.Instance.SaveSettings();
            });

            // Idioma
            if (languageRowButton != null) languageRowButton.onClick.AddListener(() => StepLanguage(1));
            if (languagePrevButton != null) languagePrevButton.onClick.AddListener(() => StepLanguage(-1));
            if (languageNextButton != null) languageNextButton.onClick.AddListener(() => StepLanguage(1));

            // Ecrã
            if (resRowButton != null) resRowButton.onClick.AddListener(() => StepResolution(1));
            if (resPrevButton != null) resPrevButton.onClick.AddListener(() => StepResolution(-1));
            if (resNextButton != null) resNextButton.onClick.AddListener(() => StepResolution(1));
            if (modeRowButton != null) modeRowButton.onClick.AddListener(() => StepDisplayMode(1));
            if (modePrevButton != null) modePrevButton.onClick.AddListener(() => StepDisplayMode(-1));
            if (modeNextButton != null) modeNextButton.onClick.AddListener(() => StepDisplayMode(1));
            if (vsyncToggleButton != null)
                vsyncToggleButton.onClick.AddListener(() =>
                {
                    if (UIKitSession.Instance == null) return;
                    UIKitSession.Instance.settings.vSync = !UIKitSession.Instance.settings.vSync;
                    UIKitAudioManager.PlaySafe(UIKitSoundId.Select);
                    UIKitSession.Instance.SaveSettings(false);
                });

            if (resetButton != null)
                resetButton.onClick.AddListener(() =>
                {
                    UIKitAudioManager.PlaySafe(UIKitSoundId.Select);
                    UIKitSession.Instance?.ResetSettings();
                    RefreshUI();
                });

            if (backButton != null)
                backButton.onClick.AddListener(() =>
                {
                    UIKitAudioManager.PlaySafe(UIKitSoundId.Exit);
                    OnBackRequested?.Invoke();
                });
        }

        private void BindSlider(Slider sl, float min, float max, Action<float> onChanged)
        {
            if (sl == null) return;
            sl.minValue = min;
            sl.maxValue = max;
            sl.onValueChanged.AddListener(v =>
            {
                SyncThinTrackVisual(sl, v);
                onChanged?.Invoke(v);
            });
            _thinTrackSyncs[sl] = v => SyncThinTrackVisual(sl, v);
        }

        private static void SyncThinTrackVisual(Slider sl, float value)
        {
            if (sl == null) return;
            float norm = sl.maxValue > sl.minValue ? Mathf.Clamp01((value - sl.minValue) / (sl.maxValue - sl.minValue)) : 0f;
            if (sl.fillRect != null)
            {
                sl.fillRect.anchorMin = new Vector2(0f, 0f);
                sl.fillRect.anchorMax = new Vector2(norm, 1f);
                sl.fillRect.offsetMin = Vector2.zero;
                sl.fillRect.offsetMax = Vector2.zero;
            }
            if (sl.handleRect != null)
            {
                sl.handleRect.anchorMin = new Vector2(norm, 0.5f);
                sl.handleRect.anchorMax = new Vector2(norm, 0.5f);
                sl.handleRect.anchoredPosition = Vector2.zero;
            }
        }

        public void SetSection(int index, bool playSound = false)
        {
            _activeSection = Mathf.Clamp(index, 0, sectionPanels.Length - 1);
            if (playSound) UIKitAudioManager.PlaySafe(UIKitSoundId.TabSwitch);

            for (int i = 0; i < sectionPanels.Length; i++)
            {
                if (sectionPanels[i] != null)
                    sectionPanels[i].SetActive(i == _activeSection);

                if (i < navButtons.Length && navButtons[i] != null)
                {
                    var fx = navButtons[i].GetComponent<UIKitButtonFX>();
                    if (fx != null) fx.SetSelected(i == _activeSection);
                }
            }
        }

        public Button GetDefaultFocusTarget()
        {
            if (_activeSection >= 0 && _activeSection < navButtons.Length && navButtons[_activeSection] != null)
                return navButtons[_activeSection];
            return backButton;
        }

        private void HandleHorizontalStep(int dir)
        {
            if (EventSystem.current == null || UIKitSession.Instance == null) return;
            var cur = EventSystem.current.currentSelectedGameObject;
            if (cur == null) return;

            var s = UIKitSession.Instance.settings;
            if (IsTargetOrChild(cur, schemeRowButton, schemePrevButton, schemeNextButton))
                ToggleControlScheme();
            else if (IsTargetOrChild(cur, sensitivityRowButton) || (sensitivitySlider != null && cur == sensitivitySlider.gameObject))
            {
                s.sensitivity = Mathf.Round(Mathf.Clamp(s.sensitivity + dir * 0.05f, 0.5f, 2.0f) * 20f) / 20f;
                UIKitAudioManager.PlaySafe(UIKitSoundId.Select);
                UIKitSession.Instance.SaveSettings();
            }
            else if (IsTargetOrChild(cur, deadzoneRowButton) || (deadzoneSlider != null && cur == deadzoneSlider.gameObject))
            {
                s.deadzone = Mathf.Round(Mathf.Clamp(s.deadzone + dir * 0.02f, 0.05f, 0.4f) * 100f) / 100f;
                UIKitAudioManager.PlaySafe(UIKitSoundId.Select);
                UIKitSession.Instance.SaveSettings();
            }
            else if (IsTargetOrChild(cur, vibrationToggleButton))
            {
                s.vibration = !s.vibration;
                UIKitAudioManager.PlaySafe(UIKitSoundId.Select);
                UIKitSession.Instance.SaveSettings();
            }
            else if (IsTargetOrChild(cur, mutedToggleButton))
            {
                s.muted = !s.muted;
                UIKitAudioManager.PlaySafe(UIKitSoundId.Select);
                UIKitSession.Instance.SaveSettings();
            }
            else if (IsTargetOrChild(cur, masterRowButton) || (masterSlider != null && cur == masterSlider.gameObject))
            {
                s.masterVolume = Mathf.Clamp(s.masterVolume + dir * 5, 0, 100);
                UIKitAudioManager.PlaySafe(UIKitSoundId.Select);
                UIKitSession.Instance.SaveSettings();
            }
            else if (IsTargetOrChild(cur, musicRowButton) || (musicSlider != null && cur == musicSlider.gameObject))
            {
                s.musicVolume = Mathf.Clamp(s.musicVolume + dir * 5, 0, 100);
                UIKitAudioManager.PlaySafe(UIKitSoundId.Select);
                UIKitSession.Instance.SaveSettings();
            }
            else if (IsTargetOrChild(cur, sfxRowButton) || (sfxSlider != null && cur == sfxSlider.gameObject))
            {
                s.sfxVolume = Mathf.Clamp(s.sfxVolume + dir * 5, 0, 100);
                UIKitAudioManager.PlaySafe(UIKitSoundId.Select);
                UIKitSession.Instance.SaveSettings();
            }
            else if (IsTargetOrChild(cur, uiRowButton) || (uiSlider != null && cur == uiSlider.gameObject))
            {
                s.uiVolume = Mathf.Clamp(s.uiVolume + dir * 5, 0, 100);
                UIKitAudioManager.PlaySafe(UIKitSoundId.Select);
                UIKitSession.Instance.SaveSettings();
            }
            else if (IsTargetOrChild(cur, languageRowButton, languagePrevButton, languageNextButton))
                StepLanguage(dir);
            else if (IsTargetOrChild(cur, resRowButton, resPrevButton, resNextButton))
                StepResolution(dir);
            else if (IsTargetOrChild(cur, modeRowButton, modePrevButton, modeNextButton))
                StepDisplayMode(dir);
            else if (IsTargetOrChild(cur, vsyncToggleButton))
            {
                s.vSync = !s.vSync;
                UIKitAudioManager.PlaySafe(UIKitSoundId.Select);
                UIKitSession.Instance.SaveSettings(false);
            }
        }

        private static bool IsTargetOrChild(GameObject cur, params Component[] comps)
        {
            for (int i = 0; i < comps.Length; i++)
            {
                if (comps[i] == null) continue;
                if (cur == comps[i].gameObject || cur.transform.IsChildOf(comps[i].transform))
                    return true;
            }
            return false;
        }

        private void ToggleControlScheme()
        {
            if (UIKitSession.Instance == null) return;
            UIKitSession.Instance.settings.isGamepad = !UIKitSession.Instance.settings.isGamepad;
            UIKitAudioManager.PlaySafe(UIKitSoundId.Select);
            UIKitSession.Instance.SaveSettings();
        }

        private void StepLanguage(int step)
        {
            if (UIKitSession.Instance == null) return;
            int idx = Array.IndexOf(Languages, UIKitSession.Instance.settings.languageCode);
            if (idx < 0) idx = 0;
            UIKitSession.Instance.settings.languageCode = Languages[(idx + step + Languages.Length) % Languages.Length];
            UIKitAudioManager.PlaySafe(UIKitSoundId.Select);
            UIKitSession.Instance.SaveSettings();
        }

        private void StepResolution(int step)
        {
            if (UIKitSession.Instance == null) return;
            int idx = Array.IndexOf(Resolutions, UIKitSession.Instance.settings.resolution);
            if (idx < 0) idx = 0;
            UIKitSession.Instance.settings.resolution = Resolutions[(idx + step + Resolutions.Length) % Resolutions.Length];
            UIKitAudioManager.PlaySafe(UIKitSoundId.Select);
            UIKitSession.Instance.SaveSettings(true);
        }

        private void StepDisplayMode(int step)
        {
            if (UIKitSession.Instance == null) return;
            int idx = Array.IndexOf(DisplayModes, UIKitSession.Instance.settings.displayMode);
            if (idx < 0) idx = 0;
            UIKitSession.Instance.settings.displayMode = DisplayModes[(idx + step + DisplayModes.Length) % DisplayModes.Length];
            UIKitAudioManager.PlaySafe(UIKitSoundId.Select);
            UIKitSession.Instance.SaveSettings(true);
        }

        public void RefreshUI()
        {
            var s = UIKitSession.Instance != null ? UIKitSession.Instance.settings : new UIKitSettingsData();
            string modeLabel = s.displayMode == "Fullscreen" ? "Ecrã Inteiro" : s.displayMode == "Windowed" ? "Janela" : "Sem Bordas";
            string meta = $"{s.resolution} · {modeLabel}";

            if (metaText != null) metaText.text = meta;

            // Controlo
            if (schemeValueText != null) schemeValueText.text = s.isGamepad ? "GAMEPAD" : "TECLADO + RATO";
            if (gamepadOptionsGroup != null) gamepadOptionsGroup.SetActive(s.isGamepad);
            if (gamepadGuideContainer != null) gamepadGuideContainer.SetActive(s.isGamepad);
            if (kmGuideContainer != null) kmGuideContainer.SetActive(!s.isGamepad);

            SetSliderWithoutNotify(sensitivitySlider, s.sensitivity);
            if (sensitivityValueText != null) sensitivityValueText.text = $"{s.sensitivity:0.00}x";

            SetSliderWithoutNotify(deadzoneSlider, s.deadzone);
            if (deadzoneValueText != null) deadzoneValueText.text = $"{s.deadzone:0.00}";

            ApplyOutlineFreeToggle(vibrationValueText, s.vibration);

            // Áudio
            ApplyOutlineFreeToggle(mutedValueText, s.muted);
            SetSliderWithoutNotify(masterSlider, s.masterVolume);
            if (masterValueText != null) masterValueText.text = s.muted ? "MUTE" : $"{s.masterVolume}%";

            SetSliderWithoutNotify(musicSlider, s.musicVolume);
            if (musicValueText != null) musicValueText.text = $"{s.musicVolume}%";

            SetSliderWithoutNotify(sfxSlider, s.sfxVolume);
            if (sfxValueText != null) sfxValueText.text = $"{s.sfxVolume}%";

            SetSliderWithoutNotify(uiSlider, s.uiVolume);
            if (uiValueText != null) uiValueText.text = $"{s.uiVolume}%";

            // Idioma
            int langIdx = Array.IndexOf(Languages, s.languageCode);
            if (langIdx < 0) langIdx = 0;
            if (languageValueText != null) languageValueText.text = LanguageLabels[langIdx];
            if (languageCodeText != null) languageCodeText.text = Languages[langIdx];

            // Ecrã
            if (resValueText != null) resValueText.text = s.resolution;
            if (modeValueText != null) modeValueText.text = modeLabel.ToUpperInvariant();
            ApplyOutlineFreeToggle(vsyncValueText, s.vSync);
        }

        private static void SetSliderWithoutNotify(Slider sl, float value)
        {
            if (sl == null) return;
            sl.SetValueWithoutNotify(value);
            SyncThinTrackVisual(sl, value);
        }

        private static void ApplyOutlineFreeToggle(TextMeshProUGUI lbl, bool isOn)
        {
            if (lbl == null) return;
            lbl.text = isOn ? "LIGADO" : "DESATIVADO";
            lbl.color = isOn ? UIKitPalette.ChampagneStam : new Color(0.651f, 0.584f, 0.471f, 0.55f);
            lbl.fontStyle = isOn ? FontStyles.Bold : FontStyles.Normal;
        }
    }
}
