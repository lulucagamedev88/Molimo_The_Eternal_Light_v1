using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MolimoByLulucaGameDev
{
    /// <summary>
    /// Controlador do Main Menu de MOLIMO — A Luz Eterna.
    /// Contém exatamente as 5 opções oficiais: NEW GAME, CONTINUE, SETTINGS, CREDITS e QUIT GAME.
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

            if (settingsPanel != null)
                settingsPanel.OnClosed += ShowMainMenu;
            if (creditsPanel != null)
                creditsPanel.OnClosed += ShowMainMenu;
            if (quitConfirmModal != null)
                quitConfirmModal.OnCancelled += ShowMainMenu;
        }

        private void Start()
        {
            if (GameSessionManager.Instance != null)
            {
                hasValidSaveFile = GameSessionManager.Instance.HasValidSave();
            }

            SetSaveAvailable(hasValidSaveFile);
            ShowMainMenu();
            FocusFirstButton();
            UIAudioManager.Instance?.Play(UISoundId.UI_Menu_Open);
        }

        private void OnDestroy()
        {
            if (settingsPanel != null)
                settingsPanel.OnClosed -= ShowMainMenu;
            if (creditsPanel != null)
                creditsPanel.OnClosed -= ShowMainMenu;
            if (quitConfirmModal != null)
                quitConfirmModal.OnCancelled -= ShowMainMenu;
        }

        /// <summary>
        /// Define se existe gravação válida para ativar ou desativar o botão CONTINUE.
        /// </summary>
        public void SetSaveAvailable(bool saveExists)
        {
            hasValidSaveFile = saveExists;
            if (continueButton != null)
            {
                continueButton.interactable = saveExists;
                PixelButtonVisuals visuals = continueButton.GetComponent<PixelButtonVisuals>();
                visuals?.SyncInteractableVisuals();
            }
        }

        public void ShowMainMenu()
        {
            if (mainButtonsContainer != null) mainButtonsContainer.SetActive(true);
            if (settingsPanel != null) settingsPanel.gameObject.SetActive(false);
            if (creditsPanel != null) creditsPanel.gameObject.SetActive(false);
            if (quitConfirmModal != null) quitConfirmModal.gameObject.SetActive(false);
            FocusFirstButton();
        }

        private void FocusFirstButton()
        {
#if ENABLE_INPUT_SYSTEM
            EventSystem es = EventSystem.current;
            if (es == null || es.currentSelectedGameObject != null) return;

            Button first = newGameButton != null && newGameButton.IsActive()
                ? newGameButton
                : GetComponentInChildren<Button>();
            if (first != null) es.SetSelectedGameObject(first.gameObject);
#endif
        }

        public void OpenSettings()
        {
            UIAudioManager.Instance?.Play(UISoundId.UI_Panel_Open);
            if (mainButtonsContainer != null) mainButtonsContainer.SetActive(false);
            if (creditsPanel != null) creditsPanel.gameObject.SetActive(false);
            if (quitConfirmModal != null) quitConfirmModal.gameObject.SetActive(false);
            if (settingsPanel != null) settingsPanel.Open();
        }

        public void OpenCredits()
        {
            UIAudioManager.Instance?.Play(UISoundId.UI_Panel_Open);
            if (mainButtonsContainer != null) mainButtonsContainer.SetActive(false);
            if (settingsPanel != null) settingsPanel.gameObject.SetActive(false);
            if (quitConfirmModal != null) quitConfirmModal.gameObject.SetActive(false);
            if (creditsPanel != null) creditsPanel.Open();
        }

        public void OpenQuitConfirmation()
        {
            UIAudioManager.Instance?.Play(UISoundId.UI_Button_Click);
            if (quitConfirmModal != null)
            {
                quitConfirmModal.Open();
            }
        }

        private void HandleNewGame()
        {
            UIAudioManager.Instance?.Play(UISoundId.UI_Confirm);
            OnNewGameRequested?.Invoke();

            if (autoNavigateWithSessionManager)
            {
                GameSessionManager.EnsureExists().OpenPlayerRegistrationAsync();
            }
        }

        private void HandleContinue()
        {
            if (!hasValidSaveFile)
            {
                UIAudioManager.Instance?.Play(UISoundId.UI_Button_Disabled);
                return;
            }

            UIAudioManager.Instance?.Play(UISoundId.UI_Confirm);
            OnContinueRequested?.Invoke();

            if (autoNavigateWithSessionManager)
            {
                GameSessionManager.EnsureExists().ContinueExistingGameAsync();
            }
        }
    }
}
