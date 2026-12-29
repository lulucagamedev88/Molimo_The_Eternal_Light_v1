using System;
using UnityEngine;
using UnityEngine.UI;

namespace MolimoByLulucaGameDev
{
    /// <summary>
    /// Controlador do Main Menu de MOLIMO — A Luz Eterna.
    /// Contém exatamente as 5 opções oficiais: NEW GAME, CONTINUE, SETTINGS, CREDITS e QUIT GAME.
    /// NEW GAME abre o ecrã de Seleção de Save Slot (4 slots) via Fade UI silencioso.
    /// </summary>
    public class MolimoMainMenuController : MonoBehaviour
    {
        [Header("Botões Principais (Ordem Vertical)")]
        [SerializeField] private Button newGameButton;
        [SerializeField] private Button continueButton;
        [SerializeField] private Button settingsButton;
        [SerializeField] private Button creditsButton;
        [SerializeField] private Button quitGameButton;

        [Header("Submenus & Modais")]
        [SerializeField] private GameObject mainButtonsContainer;
        [SerializeField] private GameObject logoLockup;
        [SerializeField] private SaveSlotSelectionController saveSlotsPanel;
        [SerializeField] private MolimoSettingsPanel settingsPanel;
        [SerializeField] private MolimoCreditsPanel creditsPanel;
        [SerializeField] private MolimoQuitConfirmModal quitConfirmModal;

        [Header("Integração de Gravação (Save) & Navegação")]
        [SerializeField] private bool hasValidSaveFile = false;
        [SerializeField] private bool autoNavigateWithSessionManager = true;

        public event Action OnNewGameRequested;
        public event Action OnContinueRequested;

        private void Awake()
        {
            if (logoLockup == null)
            {
                Transform foundLogo = transform.Find("LogoLockup");
                if (foundLogo != null) logoLockup = foundLogo.gameObject;
            }
            if (newGameButton != null)
                newGameButton.onClick.AddListener(HandleNewGame);
            if (continueButton != null)
                continueButton.onClick.AddListener(HandleContinue);
            if (settingsButton != null)
                settingsButton.onClick.AddListener(OpenSettings);
            if (creditsButton != null)
                creditsButton.onClick.AddListener(OpenCredits);
            if (quitGameButton != null)
                quitGameButton.onClick.AddListener(OpenQuitConfirmation);

            if (saveSlotsPanel != null)
                saveSlotsPanel.OnClosed += ShowMainMenu;
            if (settingsPanel != null)
                settingsPanel.OnClosed += ShowMainMenu;
            if (creditsPanel != null)
                creditsPanel.OnClosed += ShowMainMenu;
            if (quitConfirmModal != null)
                quitConfirmModal.OnCancelled += ShowMainMenu;
        }

        private void Start()
        {
            hasValidSaveFile = SaveSystemManager.EnsureExists().HasAnyOccupiedSave();
            SetSaveAvailable(hasValidSaveFile);
            ShowMainMenu();
        }

        private void OnEnable()
        {
            if (MolimoInputManager.Instance != null)
            {
                MolimoInputManager.Instance.OnUICancelPressed -= HandleCancelPressed;
                MolimoInputManager.Instance.OnUICancelPressed += HandleCancelPressed;
            }
        }

        private void OnDisable()
        {
            if (MolimoInputManager.Instance != null)
            {
                MolimoInputManager.Instance.OnUICancelPressed -= HandleCancelPressed;
            }
        }

        private void OnDestroy()
        {
            if (saveSlotsPanel != null)
                saveSlotsPanel.OnClosed -= ShowMainMenu;
            if (settingsPanel != null)
                settingsPanel.OnClosed -= ShowMainMenu;
            if (creditsPanel != null)
                creditsPanel.OnClosed -= ShowMainMenu;
            if (quitConfirmModal != null)
                quitConfirmModal.OnCancelled -= ShowMainMenu;
        }

        public void SetSaveAvailable(bool saveExists)
        {
            hasValidSaveFile = saveExists;
            if (continueButton != null)
            {
                continueButton.interactable = saveExists;
                MolimoSciFiButtonAnimator visuals = continueButton.GetComponent<MolimoSciFiButtonAnimator>();
                visuals?.SyncInteractableVisuals();
            }
        }

        public void ShowMainMenu()
        {
            if (logoLockup != null) logoLockup.SetActive(true);
            if (mainButtonsContainer != null) mainButtonsContainer.SetActive(true);
            if (saveSlotsPanel != null) saveSlotsPanel.gameObject.SetActive(false);
            if (settingsPanel != null) settingsPanel.gameObject.SetActive(false);
            if (creditsPanel != null) creditsPanel.gameObject.SetActive(false);
            if (quitConfirmModal != null) quitConfirmModal.gameObject.SetActive(false);

            MolimoInputManager.Instance?.SetState(MolimoInputState.MainMenu);
            GameObject initialBtn = newGameButton != null ? newGameButton.gameObject : mainButtonsContainer;
            MolimoUIInputController.Instance?.SetFocus(initialBtn, mainButtonsContainer);
        }

        public void OpenSaveSlots()
        {
            if (saveSlotsPanel == null)
            {
                if (autoNavigateWithSessionManager)
                {
                    GameSessionManager.EnsureExists().OpenPlayerRegistrationAsync();
                }
                return;
            }

            UITransitionController.EnsureExists().FadeBetweenUIActions(() =>
            {
                if (logoLockup != null) logoLockup.SetActive(false);
                if (mainButtonsContainer != null) mainButtonsContainer.SetActive(false);
                if (settingsPanel != null) settingsPanel.gameObject.SetActive(false);
                if (creditsPanel != null) creditsPanel.gameObject.SetActive(false);
                if (quitConfirmModal != null) quitConfirmModal.gameObject.SetActive(false);
                saveSlotsPanel.Open();
            });
        }

        public void OpenSettings()
        {
            UIAudioManager.Instance?.PlayEnter();
            UITransitionController.EnsureExists().FadeBetweenUIActions(() =>
            {
                if (logoLockup != null) logoLockup.SetActive(false);
                if (mainButtonsContainer != null) mainButtonsContainer.SetActive(false);
                if (saveSlotsPanel != null) saveSlotsPanel.gameObject.SetActive(false);
                if (creditsPanel != null) creditsPanel.gameObject.SetActive(false);
                if (quitConfirmModal != null) quitConfirmModal.gameObject.SetActive(false);
                if (settingsPanel != null)
                {
                    settingsPanel.Open();
                    MolimoUIInputController.Instance?.PushFocusAndSelect(settingsPanel.gameObject, settingsPanel.gameObject);
                }
            });
        }

        public void OpenCredits()
        {
            UIAudioManager.Instance?.PlayEnter();
            UITransitionController.EnsureExists().FadeBetweenUIActions(() =>
            {
                if (logoLockup != null) logoLockup.SetActive(false);
                if (mainButtonsContainer != null) mainButtonsContainer.SetActive(false);
                if (saveSlotsPanel != null) saveSlotsPanel.gameObject.SetActive(false);
                if (settingsPanel != null) settingsPanel.gameObject.SetActive(false);
                if (quitConfirmModal != null) quitConfirmModal.gameObject.SetActive(false);
                if (creditsPanel != null)
                {
                    creditsPanel.Open();
                    MolimoUIInputController.Instance?.PushFocusAndSelect(creditsPanel.gameObject, creditsPanel.gameObject);
                }
            });
        }

        public void OpenQuitConfirmation()
        {
            UIAudioManager.Instance?.PlayEnter();
            if (quitConfirmModal != null)
            {
                quitConfirmModal.Open();
            }
        }

        private void HandleCancelPressed()
        {
            if (MolimoConfirmationModal.HasActiveModal)
            {
                return;
            }
            if (quitConfirmModal != null && quitConfirmModal.gameObject.activeSelf)
            {
                quitConfirmModal.Cancel();
                return;
            }
            if (saveSlotsPanel != null && saveSlotsPanel.gameObject.activeSelf)
            {
                saveSlotsPanel.CloseToMenu();
                return;
            }
            if (settingsPanel != null && settingsPanel.gameObject.activeSelf)
            {
                settingsPanel.CloseWithoutSaving();
                return;
            }
            if (creditsPanel != null && creditsPanel.gameObject.activeSelf)
            {
                creditsPanel.Close();
            }
        }

        private void HandleNewGame()
        {
            UIAudioManager.Instance?.PlayEnter();
            OnNewGameRequested?.Invoke();
            OpenSaveSlots();
        }

        private void HandleContinue()
        {
            if (!hasValidSaveFile)
            {
                return;
            }

            UIAudioManager.Instance?.PlayEnter();
            OnContinueRequested?.Invoke();

            if (autoNavigateWithSessionManager)
            {
                GameSessionManager.EnsureExists().ContinueExistingGameAsync();
            }
        }
    }
}
