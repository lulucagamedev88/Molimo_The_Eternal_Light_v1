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
    /// Espelha fielmente o GameView: Novo Jogo, Continuar, Definições partilhadas (UIKitSettingsPanelController),
    /// Créditos editáveis persistentes, Janela Save Slots com Limpar Saves, Sair com modal e rodapé LULUCAGAMEDEV 2027.
    /// </summary>
    public class UIKitMainMenuController : MonoBehaviour
    {
        [Header("Painéis")]
        public UIKitWindowTransition mainPanel;
        public UIKitWindowTransition saveSlotsPanel;
        public UIKitWindowTransition settingsPanel;
        public UIKitSettingsPanelController settingsController;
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
        private bool _editingCredits;
        private UIKitSaveSlotData _pendingOverwriteSlot;

        private void Start()
        {
            if (UIKitSession.Instance != null)
                UIKitSession.Instance.settings.isGamepad = true;

            WireEvents();
            ShowSub(SubState.Main, instant: true);
            RefreshAll();
            if (settingsController != null) settingsController.RefreshUI();
            FocusIfGamepad(newGameButton, force: true);
            if (UIKitSession.Instance != null)
                UIKitSession.Instance.OnSessionChanged += RefreshAll;
        }

        private void OnDestroy()
        {
            if (UIKitSession.Instance != null)
                UIKitSession.Instance.OnSessionChanged -= RefreshAll;
            if (settingsController != null)
                settingsController.OnBackRequested -= HandleSettingsBack;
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
                    ReturnToMainFromSub(_sub);
                }
            }
        }

        private void HandleSettingsBack()
        {
            ReturnToMainFromSub(SubState.Settings);
        }

        private void ReturnToMainFromSub(SubState fromSub)
        {
            if (fromSub == SubState.Credits && _editingCredits)
            {
                PersistCredits();
                _editingCredits = false;
                ApplyCreditsInteractable();
            }

            ShowSub(SubState.Main);

            Button focusTarget = fromSub == SubState.SaveSlots ? newGameButton
                               : fromSub == SubState.Settings ? settingsButton
                               : fromSub == SubState.Credits ? creditsButton
                               : newGameButton;
            FocusIfGamepad(focusTarget);
        }

        private void WireEvents()
        {
            if (newGameButton != null) newGameButton.onClick.AddListener(() => { ShowSub(SubState.SaveSlots); });
            if (continueButton != null) continueButton.onClick.AddListener(OnContinueLatest);
            if (settingsButton != null) settingsButton.onClick.AddListener(() => { ShowSub(SubState.Settings); });
            if (creditsButton != null) creditsButton.onClick.AddListener(() => { ShowSub(SubState.Credits); });
            if (quitButton != null) quitButton.onClick.AddListener(() => { if (quitModal != null) quitModal.Open(); FocusIfGamepad(quitNoButton); });
            if (clearSavesButton != null) clearSavesButton.onClick.AddListener(() => { UIKitSession.Instance?.ClearAllSaves(); RefreshAll(); });
            if (saveSlotsBackButton != null) saveSlotsBackButton.onClick.AddListener(() => ReturnToMainFromSub(SubState.SaveSlots));

            if (settingsController != null)
                settingsController.OnBackRequested += HandleSettingsBack;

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
                        UIKitSession.Instance.LoadGameplay();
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
            if (creditsBackButton != null) creditsBackButton.onClick.AddListener(() => ReturnToMainFromSub(SubState.Credits));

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
            if (resolutionMetaText != null)
                resolutionMetaText.gameObject.SetActive(next == SubState.Main);
            if (instant)
            {
                if (quitModal != null) quitModal.Close(true);
                if (overwriteModal != null) overwriteModal.Close(true);
            }
            if (!instant)
            {
                if (next == SubState.Main) FocusIfGamepad(newGameButton);
                else if (next == SubState.SaveSlots && slotButtons.Count > 0) FocusIfGamepad(slotButtons[0]);
                else if (next == SubState.Settings && settingsController != null)
                {
                    settingsController.SetSection(settingsController.ActiveSection, playSound: false);
                    settingsController.RefreshUI();
                    FocusIfGamepad(settingsController.GetDefaultFocusTarget());
                }
                else if (next == SubState.Credits) FocusIfGamepad(creditsEditButton);
            }
        }

        private static void FocusIfGamepad(Button target, bool force = false)
        {
            if (target == null || EventSystem.current == null) return;
            if (!force && Gamepad.current == null) return;
            if (force) EventSystem.current.firstSelectedGameObject = target.gameObject;
            EventSystem.current.SetSelectedGameObject(target.gameObject);
        }

        private static void TogglePanel(UIKitWindowTransition panel, bool open, bool instant)
        {
            if (panel == null) return;
            if (open) panel.Open(instant);
            else panel.Close(instant);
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
                UIKitSession.Instance.LoadGameplay();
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
                    {
                        var st = slotTitleTexts[i];
                        st.text = slot.isOccupied
                            ? $"SLOT 0{slot.slotId} · {slot.playerName}"
                            : $"SLOT 0{slot.slotId} · VAZIO";
                        var srt = st.rectTransform;
                        if (slot.isOccupied)
                        {
                            st.alignment = TextAlignmentOptions.Left;
                            srt.anchorMin = new Vector2(0f, 0.5f);
                            srt.anchorMax = new Vector2(0.76f, 1f);
                            srt.pivot = new Vector2(0f, 0.5f);
                            srt.offsetMin = new Vector2(28f, 2f);
                            srt.offsetMax = new Vector2(-8f, -6f);
                        }
                        else
                        {
                            st.alignment = TextAlignmentOptions.Center;
                            srt.anchorMin = Vector2.zero;
                            srt.anchorMax = Vector2.one;
                            srt.pivot = new Vector2(0.5f, 0.5f);
                            srt.offsetMin = new Vector2(20f, 0f);
                            srt.offsetMax = new Vector2(-20f, 0f);
                        }
                    }
                    if (i < slotMetaTexts.Count && slotMetaTexts[i] != null)
                    {
                        slotMetaTexts[i].text = slot.isOccupied
                            ? $"{slot.currentLevelDisplayName} · {slot.FormatPlaytime()}"
                            : "";
                        slotMetaTexts[i].gameObject.SetActive(slot.isOccupied);
                    }
                    if (i < slotPctTexts.Count && slotPctTexts[i] != null)
                    {
                        slotPctTexts[i].text = slot.isOccupied ? $"{slot.progressPercent}%" : "";
                        slotPctTexts[i].gameObject.SetActive(slot.isOccupied);
                    }
                }
            }

            if (continueButton != null) continueButton.gameObject.SetActive(hasOccupied);
            if (clearSavesButton != null) clearSavesButton.gameObject.SetActive(hasOccupied);

            var s = session != null ? session.settings : new UIKitSettingsData();
            string modeLabel = s.displayMode == "Fullscreen" ? "Ecrã Inteiro" : s.displayMode == "Windowed" ? "Janela" : "Sem Bordas";
            if (resolutionMetaText != null)
                resolutionMetaText.text = $"{s.resolution} · {modeLabel}";
            if (settingsController != null)
                settingsController.RefreshUI();
        }
    }
}
