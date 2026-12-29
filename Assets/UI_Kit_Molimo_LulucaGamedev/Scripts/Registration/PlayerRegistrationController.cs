using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MolimoByLulucaGameDev
{
    /// <summary>
    /// Controlador oficial da tela PLAYER NAME ENTRY ("ENTER NAME").
    /// Integra campo de nome dourado/obsidiana com cursor, teclado de 3 linhas (Q-P, A-L, Z-M - ENT),
    /// barra inferior [A] CONFIRM | [X] DELETE | [B] CANCEL e associação automática ao Save Slot pendente.
    /// </summary>
    public class PlayerRegistrationController : MonoBehaviour
    {
        [Header("Cabeçalho & Textos")]
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private TMP_Text slotBadgeText;
        [SerializeField] private TMP_Text instructionText;
        [SerializeField] private TMP_Text nameDisplayText;
        [SerializeField] private TMP_Text characterCounterText;
        [SerializeField] private TMP_Text validationFeedbackText;

        [Header("Ações Principais (Pill Action Bar)")]
        [SerializeField] private Button newGameButton;   // [A] CONFIRM
        [SerializeField] private Button deleteButton;    // [X] DELETE (apaga 1 caractere)
        [SerializeField] private Button backButton;      // [B] CANCEL
        [SerializeField] private Button clearButton;     // Compatibilidade opcional
        [SerializeField] private TMP_Text newGameButtonLabel;

        [Header("Teclado Temático Integrado")]
        [SerializeField] private VirtualKeyboardController virtualKeyboard;

        [Header("Configuração de Validação")]
        [SerializeField] [Range(1, 8)] private int minCharacters = 2;
        [SerializeField] [Range(4, 24)] private int maxCharacters = 16;
        [SerializeField] private bool autoNavigateWithSessionManager = true;

        private string _currentName = string.Empty;

        public string CurrentName => _currentName;
        public bool IsCurrentNameValid => ValidateName(_currentName, out _);
        public Button ClearButton => clearButton;
        public Button DeleteButton => deleteButton;
        public Button BackButton => backButton;
        public Button NewGameButton => newGameButton;

        public event Action<string> OnRegistrationConfirmed;
        public event Action OnBackRequested;

        protected virtual void Awake()
        {
            if (titleText != null) titleText.text = "ENTER NAME";
            if (instructionText != null) instructionText.text = string.Empty;

            if (newGameButton != null) newGameButton.onClick.AddListener(ConfirmRegistration);
            if (deleteButton != null) deleteButton.onClick.AddListener(DeleteLastCharacter);
            if (backButton != null) backButton.onClick.AddListener(HandleBack);
            if (clearButton != null) clearButton.onClick.AddListener(ClearName);

            if (virtualKeyboard != null)
            {
                virtualKeyboard.SetMaxCharacters(maxCharacters);
                virtualKeyboard.OnCharacterInput += HandleCharacterTyped;
                virtualKeyboard.OnSpaceInput += HandleSpaceTyped;
                virtualKeyboard.OnBackspaceInput += HandleBackspace;
                virtualKeyboard.OnClearInput += ClearName;
                virtualKeyboard.OnConfirmInput += ConfirmRegistration;
                virtualKeyboard.OnInvalidInput += HandleInvalidInput;
            }
        }

        protected virtual void Start()
        {
            RefreshSlotContext();
            RefreshUI(null, isError: false);
        }

        protected virtual void OnEnable()
        {
            RefreshSlotContext();
        }

        protected virtual void OnDestroy()
        {
            if (virtualKeyboard != null)
            {
                virtualKeyboard.OnCharacterInput -= HandleCharacterTyped;
                virtualKeyboard.OnSpaceInput -= HandleSpaceTyped;
                virtualKeyboard.OnBackspaceInput -= HandleBackspace;
                virtualKeyboard.OnClearInput -= ClearName;
                virtualKeyboard.OnConfirmInput -= ConfirmRegistration;
                virtualKeyboard.OnInvalidInput -= HandleInvalidInput;
            }
        }

        public void SetName(string value)
        {
            _currentName = SanitizeCandidate(value);
            RefreshUI(null, isError: false);
        }

        public void DeleteLastCharacter()
        {
            if (_currentName.Length == 0)
            {
                UIAudioManager.Instance?.PlayExit();
                return;
            }

            _currentName = _currentName.Substring(0, _currentName.Length - 1);
            UIAudioManager.Instance?.PlayExit();
            RefreshUI(null, isError: false);
        }

        public void ClearName()
        {
            _currentName = string.Empty;
            UIAudioManager.Instance?.PlayExit();
            RefreshUI("Nome limpo.", isError: false);
        }

        public void ConfirmRegistration()
        {
            if (!ValidateName(_currentName, out string errorMsg))
            {
                UIAudioManager.Instance?.PlayExit();
                RefreshUI(errorMsg, isError: true);
                return;
            }

            string finalName = _currentName.Trim();
            UIAudioManager.Instance?.PlayEnter();

            OnRegistrationConfirmed?.Invoke(finalName);

            if (autoNavigateWithSessionManager)
            {
                GameSessionManager session = GameSessionManager.EnsureExists();
                session.StartNewGameFlowAfterRegistration(finalName);
            }
        }

        public void HandleBack()
        {
            UIAudioManager.Instance?.PlayExit();
            OnBackRequested?.Invoke();

            if (autoNavigateWithSessionManager)
            {
                GameSessionManager.EnsureExists().ReturnToMainMenuAsync();
            }
        }

        public bool ValidateName(string candidate, out string validationMessage)
        {
            if (string.IsNullOrWhiteSpace(candidate))
            {
                validationMessage = "Introduza pelo menos 2 caracteres.";
                return false;
            }

            string trimmed = candidate.Trim();
            if (trimmed.Length < minCharacters)
            {
                validationMessage = $"Introduza pelo menos {minCharacters} caracteres.";
                return false;
            }

            if (trimmed.Length > maxCharacters)
            {
                validationMessage = $"O limite máximo é de {maxCharacters} caracteres.";
                return false;
            }

            for (int i = 0; i < trimmed.Length; i++)
            {
                char ch = trimmed[i];
                bool isValid = (ch >= 'A' && ch <= 'Z') ||
                               (ch >= 'a' && ch <= 'z') ||
                               (ch >= '0' && ch <= '9') ||
                               ch == '-' ||
                               ch == ' ';
                if (!isValid)
                {
                    validationMessage = "Remova caracteres inválidos antes de continuar.";
                    return false;
                }
            }

            validationMessage = string.Empty;
            return true;
        }

        private void RefreshSlotContext()
        {
            if (slotBadgeText == null) return;
            int slotId = SaveSystemManager.EnsureExists().PendingTargetSlotId;
            slotBadgeText.text = $"SLOT {slotId:00} — GUARDIAN REGISTRY";
        }

        private void HandleCharacterTyped(char ch)
        {
            if (_currentName.Length >= maxCharacters)
            {
                virtualKeyboard?.TriggerInvalidFeedback($"Limite máximo de {maxCharacters} caracteres atingido.");
                return;
            }

            _currentName += ch;
            RefreshUI(null, isError: false);
        }

        private void HandleSpaceTyped()
        {
            if (_currentName.Length == 0 || _currentName[_currentName.Length - 1] == ' ')
            {
                return;
            }

            if (_currentName.Length >= maxCharacters)
            {
                virtualKeyboard?.TriggerInvalidFeedback($"Limite máximo de {maxCharacters} caracteres atingido.");
                return;
            }

            _currentName += ' ';
            RefreshUI(null, isError: false);
        }

        private void HandleBackspace()
        {
            if (_currentName.Length == 0) return;
            _currentName = _currentName.Substring(0, _currentName.Length - 1);
            RefreshUI(null, isError: false);
        }

        private void HandleInvalidInput(string reason)
        {
            RefreshUI(reason, isError: true);
        }

        private void RefreshUI(string overrideMessage, bool isError)
        {
            if (nameDisplayText != null)
            {
                nameDisplayText.text = string.IsNullOrEmpty(_currentName) ? string.Empty : _currentName;
                nameDisplayText.color = MolimoPalette.RoyalIvory;
            }

            if (characterCounterText != null)
            {
                characterCounterText.text = $"{_currentName.Length} / {maxCharacters}";
                characterCounterText.color = _currentName.Length >= maxCharacters ? MolimoPalette.SolarAmber : MolimoPalette.ChampagneGold;
            }

            bool valid = ValidateName(_currentName, out string defaultMessage);

            if (newGameButton != null)
            {
                newGameButton.interactable = valid;
                MolimoSciFiButtonAnimator visuals = newGameButton.GetComponent<MolimoSciFiButtonAnimator>();
                visuals?.SyncInteractableVisuals();
            }

            if (validationFeedbackText != null)
            {
                string messageToShow = !string.IsNullOrEmpty(overrideMessage) ? overrideMessage : defaultMessage;
                validationFeedbackText.text = messageToShow;
                validationFeedbackText.color = isError ? MolimoPalette.CriticalAlert : MolimoPalette.AgedParchment;
            }
        }

        private string SanitizeCandidate(string raw)
        {
            if (string.IsNullOrEmpty(raw)) return string.Empty;
            string result = string.Empty;
            foreach (char c in raw)
            {
                if (result.Length >= maxCharacters) break;
                char upper = char.ToUpperInvariant(c);
                bool ok = (upper >= 'A' && upper <= 'Z') ||
                          (upper >= '0' && upper <= '9') ||
                          upper == '-' ||
                          (upper == ' ' && result.Length > 0 && result[result.Length - 1] != ' ');
                if (ok) result += upper;
            }
            return result;
        }
    }
}
