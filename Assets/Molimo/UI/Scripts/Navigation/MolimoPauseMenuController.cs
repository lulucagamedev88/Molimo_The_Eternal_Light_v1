using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MolimoByLulucaGameDev
{
    /// <summary>
    /// Controlador do Pause Menu integrado no Gameplay UI.
    /// Exibe o nome da guardiã da sessão atual e permite Resume, Settings, Main Menu e Quit.
    /// </summary>
    public class MolimoPauseMenuController : MonoBehaviour
    {
        [Header("Indicadores da Sessão")]
        [SerializeField] private TMP_Text pauseTitleText;
        [SerializeField] private TMP_Text playerSessionLabel;

        [Header("Botões do Pause Menu")]
        [SerializeField] private Button resumeButton;
        [SerializeField] private Button settingsButton;
        [SerializeField] private Button mainMenuButton;
        [SerializeField] private Button quitGameButton;

        [Header("Subpainéis Opcionais")]
        [SerializeField] private GameObject pauseButtonsContainer;
        [SerializeField] private MolimoSettingsPanel settingsPanel;
        [SerializeField] private MolimoQuitConfirmModal quitConfirmModal;

        private bool _isPaused;
        public bool IsPaused => _isPaused;
        public bool HasOpenSubpanel =>
            (settingsPanel != null && settingsPanel.gameObject.activeSelf) ||
            (quitConfirmModal != null && quitConfirmModal.gameObject.activeSelf);

        public event Action OnResumed;

        private void Awake()
        {
            if (pauseTitleText != null) pauseTitleText.text = "PAUSED";
            if (resumeButton != null) resumeButton.onClick.AddListener(ResumeGame);
            if (settingsButton != null) settingsButton.onClick.AddListener(OpenSettings);
            if (mainMenuButton != null) mainMenuButton.onClick.AddListener(ReturnToMainMenu);
            if (quitGameButton != null) quitGameButton.onClick.AddListener(OpenQuitConfirm);

            if (settingsPanel != null) settingsPanel.OnClosed += ShowPauseRoot;
            if (quitConfirmModal != null) quitConfirmModal.OnCancelled += ShowPauseRoot;
        }

        private void OnDestroy()
        {
            Time.timeScale = 1f;
            if (settingsPanel != null) settingsPanel.OnClosed -= ShowPauseRoot;
            if (quitConfirmModal != null) quitConfirmModal.OnCancelled -= ShowPauseRoot;
        }

        public void OpenPause()
        {
            _isPaused = true;
            Time.timeScale = 0f;
            gameObject.SetActive(true);
            RefreshPlayerSessionLabel();
            ShowPauseRoot();
            UIAudioManager.Instance?.Play(UISoundId.UI_Menu_Open);
        }

        public void ResumeGame()
        {
            _isPaused = false;
            Time.timeScale = 1f;
            if (settingsPanel != null) settingsPanel.gameObject.SetActive(false);
            if (quitConfirmModal != null) quitConfirmModal.gameObject.SetActive(false);
            gameObject.SetActive(false);
            UIAudioManager.Instance?.Play(UISoundId.UI_Menu_Close);
            OnResumed?.Invoke();
        }

        public void OpenSettings()
        {
            UIAudioManager.Instance?.Play(UISoundId.UI_Panel_Open);
            if (pauseButtonsContainer != null) pauseButtonsContainer.SetActive(false);
            if (settingsPanel != null)
            {
                settingsPanel.Open();
                MolimoUIInputController.Instance?.PushFocusAndSelect(settingsPanel.gameObject, settingsPanel.gameObject);
            }
        }

        public void ReturnToMainMenu()
        {
            UIAudioManager.Instance?.Play(UISoundId.UI_Confirm);
            Time.timeScale = 1f;
            _isPaused = false;
            GameSessionManager.EnsureExists().ReturnToMainMenuAsync();
        }

        public void OpenQuitConfirm()
        {
            UIAudioManager.Instance?.Play(UISoundId.UI_Button_Click);
            if (quitConfirmModal != null) quitConfirmModal.Open();
        }

        public void CloseActiveSubpanel()
        {
            if (quitConfirmModal != null && quitConfirmModal.gameObject.activeSelf)
            {
                quitConfirmModal.Cancel();
                return;
            }
            if (settingsPanel != null && settingsPanel.gameObject.activeSelf)
            {
                settingsPanel.CloseWithoutSaving();
            }
        }

        private void ShowPauseRoot()
        {
            if (pauseButtonsContainer != null) pauseButtonsContainer.SetActive(true);
            if (settingsPanel != null) settingsPanel.gameObject.SetActive(false);
            if (quitConfirmModal != null) quitConfirmModal.gameObject.SetActive(false);

            GameObject target = resumeButton != null ? resumeButton.gameObject : pauseButtonsContainer;
            MolimoUIInputController.Instance?.SetFocus(target, pauseButtonsContainer);
        }

        private void RefreshPlayerSessionLabel()
        {
            if (playerSessionLabel == null) return;
            string pName = GameSessionManager.Instance != null && !string.IsNullOrWhiteSpace(GameSessionManager.Instance.PlayerName)
                ? GameSessionManager.Instance.PlayerName
                : "Guardiã";
            playerSessionLabel.text = $"Guardiã Ativa: {pName}";
        }
    }
}
