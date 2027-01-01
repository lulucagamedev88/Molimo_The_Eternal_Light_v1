using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace MolimoByLulucaGameDev
{
    /// <summary>
    /// 01. Main Menu (MOLIMO).
    /// Espelha fielmente o GameView: Novo Jogo, Continuar, Definições interativas (Controlo, Áudio, Idioma, Ecrã),
    /// Créditos editáveis persistentes, Janela Save Slots com Limpar Saves, Sair com modal e rodapé LULUCAGAMEDEV 2027.
    /// </summary>
    public class UIKitMainMenuController : MonoBehaviour
    {
        private static readonly string[] Languages = { "pt-PT", "en-US", "es-ES" };
        private static readonly string[] LanguageLabels = { "Português", "English", "Español" };
        private static readonly string[] Resolutions = { "1920x1080", "1366x768", "2560x1440", "3840x2160", "3440x1440", "2560x1080" };
        private static readonly string[] DisplayModes = { "Fullscreen", "Windowed", "Borderless" };

        [Header("Painéis")]
        public UIKitWindowTransition mainPanel;
        public UIKitWindowTransition saveSlotsPanel;
        public UIKitWindowTransition settingsPanel;
        public UIKitWindowTransition creditsPanel;
        public UIKitWindowTransition quitModal;
        public UIKitWindowTransition overwriteModal;

        [Header("Main Buttons")]
        public Button newGameButton;
        public Button continueButton;
        public Button settingsButton;
        public Button creditsButton;
        public Button quitButton;
        public Button clearSavesButton;
        public TextMeshProUGUI resolutionMetaText;

        [Header("Save Slots (01..04)")]
        public List<Button> slotButtons = new List<Button>();
        public List<TextMeshProUGUI> slotTitleTexts = new List<TextMeshProUGUI>();
        public List<TextMeshProUGUI> slotMetaTexts = new List<TextMeshProUGUI>();
        public List<TextMeshProUGUI> slotPctTexts = new List<TextMeshProUGUI>();
        public Button saveSlotsBackButton;

        [Header("Modal Sobrescrever Slot")]
        public TextMeshProUGUI overwriteTitleText;
        public TextMeshProUGUI overwriteMetaText;
        public Button overwriteContinueButton;
        public Button overwriteConfirmButton;
        public Button overwriteCloseButton;

        [Header("Definições (4 Secções)")]
        public Button[] settingsNavButtons = new Button[4];
        public GameObject[] settingsSectionPanels = new GameObject[4];
        // Controlo
        public Button schemePrevButton;
        public Button schemeNextButton;
        public TextMeshProUGUI schemeValueText;
        public GameObject gamepadOptionsGroup;
        public Slider sensitivitySlider;
        public TextMeshProUGUI sensitivityValueText;
        public Slider deadzoneSlider;
        public TextMeshProUGUI deadzoneValueText;
        public Toggle vibrationToggle;
        // Áudio
        public Toggle mutedToggle;
        public Slider masterSlider;
        public TextMeshProUGUI masterValueText;
        public Slider musicSlider;
        public TextMeshProUGUI musicValueText;
        public Slider sfxSlider;
        public TextMeshProUGUI sfxValueText;
        public Slider uiSlider;
        public TextMeshProUGUI uiValueText;
        // Idioma
        public Button languagePrevButton;
        public Button languageNextButton;
        public TextMeshProUGUI languageValueText;
        public TextMeshProUGUI languageCodeText;
        // Ecrã
        public Button resPrevButton;
        public Button resNextButton;
        public TextMeshProUGUI resValueText;
        public Button modePrevButton;
        public Button modeNextButton;
        public TextMeshProUGUI modeValueText;
        public Toggle vsyncToggle;
        // Footer
        public Button settingsResetButton;
        public Button settingsBackButton;
        public TextMeshProUGUI settingsMetaText;

        [Header("Créditos Editáveis")]
        public Button creditsEditButton;
        public TextMeshProUGUI creditsEditButtonLabel;
        public Button creditsBackButton;
        public TMP_InputField[] creditInputs = new TMP_InputField[4];

        [Header("Modal Sair")]
        public Button quitNoButton;
        public Button quitYesButton;

        private enum SubState { Main, SaveSlots, Settings, Credits }
        private SubState _sub = SubState.Main;
        private int _settingsSection;
        private bool _editingCredits;
        private UIKitSaveSlotData _pendingOverwriteSlot;

        private void Start()
        {
            WireEvents();
            ShowSub(SubState.Main, instant: true);
            SetSettingsSection(0);
            RefreshAll();
            if (UIKitSession.Instance != null)
                UIKitSession.Instance.OnSessionChanged += RefreshAll;
        }

        private void OnDestroy()
        {
            if (UIKitSession.Instance != null)
                UIKitSession.Instance.OnSessionChanged -= RefreshAll;
        }

        private void Update()
        {
            bool backPressed = (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) ||
                               (Gamepad.current != null && Gamepad.current.buttonEast.wasPressedThisFrame);

            if (backPressed)
            {
                if (quitModal != null && quitModal.IsOpen)
                {
                    UIKitAudioManager.PlaySafe(UIKitSoundId.Exit);
                    quitModal.Close();
                    FocusIfGamepad(quitButton);
                }
                else if (overwriteModal != null && overwriteModal.IsOpen)
                {
                    UIKitAudioManager.PlaySafe(UIKitSoundId.Exit);
                    overwriteModal.Close();
                }
                else if (_sub != SubState.Main)
                {
                    UIKitAudioManager.PlaySafe(UIKitSoundId.Exit);
                    ShowSub(SubState.Main);
                }
            }

            if (_sub == SubState.Settings && Gamepad.current != null)
            {
                if (Gamepad.current.leftShoulder.wasPressedThisFrame)
                {
                    UIKitAudioManager.PlaySafe(UIKitSoundId.TabSwitch);
                    SetSettingsSection((_settingsSection + 3) % 4);
                }
                else if (Gamepad.current.rightShoulder.wasPressedThisFrame)
                {
                    UIKitAudioManager.PlaySafe(UIKitSoundId.TabSwitch);
                    SetSettingsSection((_settingsSection + 1) % 4);
                }
            }
        }

        private void WireEvents()
        {
            if (newGameButton != null) newGameButton.onClick.AddListener(() => { ShowSub(SubState.SaveSlots); });
            if (continueButton != null) continueButton.onClick.AddListener(OnContinueLatest);
            if (settingsButton != null) settingsButton.onClick.AddListener(() => { ShowSub(SubState.Settings); });
            if (creditsButton != null) creditsButton.onClick.AddListener(() => { ShowSub(SubState.Credits); });
            if (quitButton != null) quitButton.onClick.AddListener(() => { if (quitModal != null) quitModal.Open(); FocusIfGamepad(quitNoButton); });
            if (clearSavesButton != null) clearSavesButton.onClick.AddListener(() => { UIKitSession.Instance?.ClearAllSaves(); RefreshAll(); });
            if (saveSlotsBackButton != null) saveSlotsBackButton.onClick.AddListener(() => { ShowSub(SubState.Main); });

            for (int i = 0; i < slotButtons.Count; i++)
            {
                int slotIndex = i + 1;
                if (slotButtons[i] != null)
                    slotButtons[i].onClick.AddListener(() => OnSlotClicked(slotIndex));
            }

            if (overwriteContinueButton != null)
            {
                overwriteContinueButton.onClick.AddListener(() =>
                {
                    if (overwriteModal != null) overwriteModal.Close();
                    if (_pendingOverwriteSlot != null && UIKitSession.Instance != null)
                    {
                        UIKitSession.Instance.activeSlotId = _pendingOverwriteSlot.slotId;
                        UIKitSession.Instance.activePlayerName = _pendingOverwriteSlot.playerName;
                        UIKitSession.Instance.LoadSceneIfAvailable(UIKitSession.Instance.hudSceneName);
                    }
                });
            }
            if (overwriteConfirmButton != null)
            {
                overwriteConfirmButton.onClick.AddListener(() =>
                {
                    if (overwriteModal != null) overwriteModal.Close();
                    if (_pendingOverwriteSlot != null && UIKitSession.Instance != null)
                    {
                        UIKitSession.Instance.activeSlotId = _pendingOverwriteSlot.slotId;
                        UIKitSession.Instance.LoadSceneIfAvailable(UIKitSession.Instance.registrationSceneName);
                    }
                });
            }
            if (overwriteCloseButton != null) overwriteCloseButton.onClick.AddListener(() => { if (overwriteModal != null) overwriteModal.Close(); });

            for (int i = 0; i < settingsNavButtons.Length; i++)
            {
                int sec = i;
                if (settingsNavButtons[i] != null)
                    settingsNavButtons[i].onClick.AddListener(() => SetSettingsSection(sec));
            }

            // Controlo
            if (schemePrevButton != null) schemePrevButton.onClick.AddListener(ToggleControlScheme);
            if (schemeNextButton != null) schemeNextButton.onClick.AddListener(ToggleControlScheme);
            if (sensitivitySlider != null) sensitivitySlider.onValueChanged.AddListener(v =>
            {
                if (UIKitSession.Instance == null) return;
                UIKitSession.Instance.settings.sensitivity = Mathf.Round(v * 20f) / 20f;
                UIKitSession.Instance.SaveSettings();
            });
            if (deadzoneSlider != null) deadzoneSlider.onValueChanged.AddListener(v =>
            {
                if (UIKitSession.Instance == null) return;
                UIKitSession.Instance.settings.deadzone = Mathf.Round(v * 100f) / 100f;
                UIKitSession.Instance.SaveSettings();
            });
            if (vibrationToggle != null) vibrationToggle.onValueChanged.AddListener(v =>
            {
                if (UIKitSession.Instance == null) return;
                UIKitSession.Instance.settings.vibration = v;
                UIKitSession.Instance.SaveSettings();
            });

            // Áudio
            if (mutedToggle != null) mutedToggle.onValueChanged.AddListener(v => { if (UIKitSession.Instance == null) return; UIKitSession.Instance.settings.muted = v; UIKitSession.Instance.SaveSettings(); });
            if (masterSlider != null) masterSlider.onValueChanged.AddListener(v => { if (UIKitSession.Instance == null) return; UIKitSession.Instance.settings.masterVolume = Mathf.RoundToInt(v); UIKitSession.Instance.SaveSettings(); });
            if (musicSlider != null) musicSlider.onValueChanged.AddListener(v => { if (UIKitSession.Instance == null) return; UIKitSession.Instance.settings.musicVolume = Mathf.RoundToInt(v); UIKitSession.Instance.SaveSettings(); });
            if (sfxSlider != null) sfxSlider.onValueChanged.AddListener(v => { if (UIKitSession.Instance == null) return; UIKitSession.Instance.settings.sfxVolume = Mathf.RoundToInt(v); UIKitSession.Instance.SaveSettings(); });
            if (uiSlider != null) uiSlider.onValueChanged.AddListener(v => { if (UIKitSession.Instance == null) return; UIKitSession.Instance.settings.uiVolume = Mathf.RoundToInt(v); UIKitSession.Instance.SaveSettings(); });

            // Idioma
            if (languagePrevButton != null) languagePrevButton.onClick.AddListener(() => StepLanguage(-1));
            if (languageNextButton != null) languageNextButton.onClick.AddListener(() => StepLanguage(1));

            // Ecrã
            if (resPrevButton != null) resPrevButton.onClick.AddListener(() => StepResolution(-1));
            if (resNextButton != null) resNextButton.onClick.AddListener(() => StepResolution(1));
            if (modePrevButton != null) modePrevButton.onClick.AddListener(() => StepDisplayMode(-1));
            if (modeNextButton != null) modeNextButton.onClick.AddListener(() => StepDisplayMode(1));
            if (vsyncToggle != null) vsyncToggle.onValueChanged.AddListener(v => { if (UIKitSession.Instance == null) return; UIKitSession.Instance.settings.vSync = v; UIKitSession.Instance.SaveSettings(false); });

            if (settingsResetButton != null) settingsResetButton.onClick.AddListener(() => { UIKitSession.Instance?.ResetSettings(); RefreshSettingsUI(); });
            if (settingsBackButton != null) settingsBackButton.onClick.AddListener(() => { ShowSub(SubState.Main); });

            // Créditos editáveis
            if (creditsEditButton != null)
            {
                creditsEditButton.onClick.AddListener(() =>
                {
                    if (_editingCredits) PersistCredits();
                    _editingCredits = !_editingCredits;
                    ApplyCreditsInteractable();
                });
            }
            if (creditsBackButton != null) creditsBackButton.onClick.AddListener(() =>
            {
                if (_editingCredits)
                {
                    PersistCredits();
                    _editingCredits = false;
                    ApplyCreditsInteractable();
                }
                ShowSub(SubState.Main);
            });

            if (UIKitSession.Instance != null && UIKitSession.Instance.credits != null)
            {
                var c = UIKitSession.Instance.credits;
                if (creditInputs.Length > 0 && creditInputs[0] != null) creditInputs[0].text = c.programming;
                if (creditInputs.Length > 1 && creditInputs[1] != null) creditInputs[1].text = c.artDirection;
                if (creditInputs.Length > 2 && creditInputs[2] != null) creditInputs[2].text = c.musicAndSound;
                if (creditInputs.Length > 3 && creditInputs[3] != null) creditInputs[3].text = c.acknowledgements;
            }

            if (quitNoButton != null) quitNoButton.onClick.AddListener(() => { if (quitModal != null) quitModal.Close(); FocusIfGamepad(quitButton); });
            if (quitYesButton != null)
            {
                quitYesButton.onClick.AddListener(() =>
                {
                    if (quitModal != null) quitModal.Close();
#if UNITY_EDITOR
                    UnityEditor.EditorApplication.isPlaying = false;
#else
                    Application.Quit();
#endif
                });
            }

            ApplyCreditsInteractable();
        }

        private void ToggleControlScheme()
        {
            if (UIKitSession.Instance == null) return;
            UIKitSession.Instance.settings.isGamepad = !UIKitSession.Instance.settings.isGamepad;
            UIKitSession.Instance.SaveSettings();
        }

        private void StepLanguage(int step)
        {
            if (UIKitSession.Instance == null) return;
            int idx = System.Array.IndexOf(Languages, UIKitSession.Instance.settings.languageCode);
            if (idx < 0) idx = 0;
            UIKitSession.Instance.settings.languageCode = Languages[(idx + step + Languages.Length) % Languages.Length];
            UIKitSession.Instance.SaveSettings();
        }

        private void StepResolution(int step)
        {
            if (UIKitSession.Instance == null) return;
            int idx = System.Array.IndexOf(Resolutions, UIKitSession.Instance.settings.resolution);
            if (idx < 0) idx = 0;
            UIKitSession.Instance.settings.resolution = Resolutions[(idx + step + Resolutions.Length) % Resolutions.Length];
            UIKitSession.Instance.SaveSettings(true);
        }

        private void StepDisplayMode(int step)
        {
            if (UIKitSession.Instance == null) return;
            int idx = System.Array.IndexOf(DisplayModes, UIKitSession.Instance.settings.displayMode);
            if (idx < 0) idx = 0;
            UIKitSession.Instance.settings.displayMode = DisplayModes[(idx + step + DisplayModes.Length) % DisplayModes.Length];
            UIKitSession.Instance.SaveSettings(true);
        }

        private void PersistCredits()
        {
            var s = UIKitSession.Instance;
            if (s == null) return;
            if (creditInputs.Length > 0 && creditInputs[0] != null) s.credits.programming = creditInputs[0].text;
            if (creditInputs.Length > 1 && creditInputs[1] != null) s.credits.artDirection = creditInputs[1].text;
            if (creditInputs.Length > 2 && creditInputs[2] != null) s.credits.musicAndSound = creditInputs[2].text;
            if (creditInputs.Length > 3 && creditInputs[3] != null) s.credits.acknowledgements = creditInputs[3].text;
            s.SaveCredits();
        }

        private void ShowSub(SubState next, bool instant = false)
        {
            _sub = next;
            TogglePanel(mainPanel, next == SubState.Main, instant);
            TogglePanel(saveSlotsPanel, next == SubState.SaveSlots, instant);
            TogglePanel(settingsPanel, next == SubState.Settings, instant);
            TogglePanel(creditsPanel, next == SubState.Credits, instant);
            if (instant)
            {
                if (quitModal != null) quitModal.Close(true);
                if (overwriteModal != null) overwriteModal.Close(true);
            }
            if (!instant)
            {
                if (next == SubState.Main) FocusIfGamepad(newGameButton);
                else if (next == SubState.SaveSlots && slotButtons.Count > 0) FocusIfGamepad(slotButtons[0]);
                else if (next == SubState.Settings && settingsNavButtons.Length > 0) FocusIfGamepad(settingsNavButtons[_settingsSection]);
                else if (next == SubState.Credits) FocusIfGamepad(creditsEditButton);
            }
        }

        private static void FocusIfGamepad(Button target)
        {
            if (target == null || EventSystem.current == null || Gamepad.current == null) return;
            EventSystem.current.SetSelectedGameObject(target.gameObject);
        }

        private void TogglePanel(UIKitWindowTransition panel, bool open, bool instant)
        {
            if (panel == null) return;
            if (open) panel.Open(instant);
            else panel.Close(instant);
        }

        private void SetSettingsSection(int index)
        {
            _settingsSection = Mathf.Clamp(index, 0, settingsSectionPanels.Length - 1);
            for (int i = 0; i < settingsSectionPanels.Length; i++)
            {
                if (settingsSectionPanels[i] != null)
                    settingsSectionPanels[i].SetActive(i == _settingsSection);
                if (i < settingsNavButtons.Length && settingsNavButtons[i] != null)
                {
                    var fx = settingsNavButtons[i].GetComponent<UIKitButtonFX>();
                    if (fx != null) fx.SetSelected(i == _settingsSection);
                }
            }
        }

        private void ApplyCreditsInteractable()
        {
            for (int i = 0; i < creditInputs.Length; i++)
            {
                if (creditInputs[i] != null)
                    creditInputs[i].interactable = _editingCredits;
            }
            if (creditsEditButtonLabel != null)
                creditsEditButtonLabel.text = _editingCredits ? "Concluir" : "Editar";
        }

        private void OnContinueLatest()
        {
            if (UIKitSession.Instance == null) return;
            var occupied = UIKitSession.Instance.saveSlots.Find(s => s.slotId == UIKitSession.Instance.activeSlotId && s.isOccupied)
                           ?? UIKitSession.Instance.saveSlots.Find(s => s.isOccupied);
            if (occupied != null)
            {
                UIKitSession.Instance.activeSlotId = occupied.slotId;
                UIKitSession.Instance.activePlayerName = occupied.playerName;
                UIKitSession.Instance.LoadSceneIfAvailable(UIKitSession.Instance.hudSceneName);
            }
        }

        private void OnSlotClicked(int slotId)
        {
            if (UIKitSession.Instance == null) return;
            var slot = UIKitSession.Instance.saveSlots.Find(s => s.slotId == slotId);
            if (slot == null || !slot.isOccupied)
            {
                UIKitSession.Instance.activeSlotId = slotId;
                UIKitSession.Instance.LoadSceneIfAvailable(UIKitSession.Instance.registrationSceneName);
            }
            else
            {
                _pendingOverwriteSlot = slot;
                if (overwriteTitleText != null)
                    overwriteTitleText.text = $"{slot.playerName} · {slot.progressPercent}%";
                if (overwriteMetaText != null)
                    overwriteMetaText.text = $"{slot.currentLevelDisplayName} · {slot.FormatPlaytime()} · {slot.aurumBalance} Aurum";
                if (overwriteModal != null) overwriteModal.Open();
                FocusIfGamepad(overwriteContinueButton);
            }
        }

        public void RefreshAll()
        {
            var session = UIKitSession.Instance;
            bool hasOccupied = false;
            if (session != null)
            {
                for (int i = 0; i < session.saveSlots.Count; i++)
                {
                    var slot = session.saveSlots[i];
                    if (slot.isOccupied) hasOccupied = true;
                    if (i < slotTitleTexts.Count && slotTitleTexts[i] != null)
                        slotTitleTexts[i].text = slot.isOccupied
                            ? $"SLOT 0{slot.slotId} · {slot.playerName}"
                            : $"SLOT 0{slot.slotId} · VAZIO";
                    if (i < slotMetaTexts.Count && slotMetaTexts[i] != null)
                        slotMetaTexts[i].text = slot.isOccupied
                            ? $"{slot.currentLevelDisplayName} · {slot.FormatPlaytime()}"
                            : "";
                    if (i < slotPctTexts.Count && slotPctTexts[i] != null)
                        slotPctTexts[i].text = slot.isOccupied ? $"{slot.progressPercent}%" : "";
                }
            }

            if (continueButton != null) continueButton.gameObject.SetActive(hasOccupied);
            if (clearSavesButton != null) clearSavesButton.gameObject.SetActive(hasOccupied);
            RefreshSettingsUI();
        }

        private void RefreshSettingsUI()
        {
            var s = UIKitSession.Instance != null ? UIKitSession.Instance.settings : new UIKitSettingsData();
            string modeLabel = s.displayMode == "Fullscreen" ? "Ecrã Inteiro" : s.displayMode == "Windowed" ? "Janela" : "Sem Bordas";
            string meta = $"{s.resolution} · {modeLabel}";
            if (resolutionMetaText != null) resolutionMetaText.text = meta;
            if (settingsMetaText != null) settingsMetaText.text = meta;

            // Controlo
            if (schemeValueText != null) schemeValueText.text = s.isGamepad ? "GAMEPAD" : "TECLADO + RATO";
            if (gamepadOptionsGroup != null) gamepadOptionsGroup.SetActive(s.isGamepad);
            if (sensitivitySlider != null) sensitivitySlider.SetValueWithoutNotify(s.sensitivity);
            if (sensitivityValueText != null) sensitivityValueText.text = $"{s.sensitivity:0.00}x";
            if (deadzoneSlider != null) deadzoneSlider.SetValueWithoutNotify(s.deadzone);
            if (deadzoneValueText != null) deadzoneValueText.text = $"{s.deadzone:0.00}";
            if (vibrationToggle != null) vibrationToggle.SetIsOnWithoutNotify(s.vibration);

            // Áudio
            if (mutedToggle != null) mutedToggle.SetIsOnWithoutNotify(s.muted);
            if (masterSlider != null) masterSlider.SetValueWithoutNotify(s.masterVolume);
            if (masterValueText != null) masterValueText.text = $"{s.masterVolume}%";
            if (musicSlider != null) musicSlider.SetValueWithoutNotify(s.musicVolume);
            if (musicValueText != null) musicValueText.text = $"{s.musicVolume}%";
            if (sfxSlider != null) sfxSlider.SetValueWithoutNotify(s.sfxVolume);
            if (sfxValueText != null) sfxValueText.text = $"{s.sfxVolume}%";
            if (uiSlider != null) uiSlider.SetValueWithoutNotify(s.uiVolume);
            if (uiValueText != null) uiValueText.text = $"{s.uiVolume}%";

            // Idioma
            int langIdx = System.Array.IndexOf(Languages, s.languageCode);
            if (langIdx < 0) langIdx = 0;
            if (languageValueText != null) languageValueText.text = LanguageLabels[langIdx].ToUpperInvariant();
            if (languageCodeText != null) languageCodeText.text = Languages[langIdx];

            // Ecrã
            if (resValueText != null) resValueText.text = s.resolution;
            if (modeValueText != null) modeValueText.text = modeLabel.ToUpperInvariant();
            if (vsyncToggle != null) vsyncToggle.SetIsOnWithoutNotify(s.vSync);
        }
    }
}
