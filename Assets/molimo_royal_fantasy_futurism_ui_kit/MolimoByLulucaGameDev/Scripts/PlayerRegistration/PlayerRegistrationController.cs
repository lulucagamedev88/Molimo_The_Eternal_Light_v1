using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MolimoByLulucaGameDev
{
    /// <summary>
    /// Controlador oficial da tela PLAYER REGISTRATION.
    /// Integra campo de nome, contador de caracteres, botão Clear, botão NEW GAME,
    /// teclado temático virtual + físico e gravação da sessão antes de avançar para o Loading.
    /// </summary>
    public class PlayerRegistrationController : MonoBehaviour
    {
        [Header("Cabeçalho & Textos")]
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private TMP_Text instructionText;
        [SerializeField] private TMP_Text nameDisplayText;
        [SerializeField] private TMP_Text characterCounterText;
        [SerializeField] private TMP_Text validationFeedbackText;

        [Header("Ações Principais")]
        [SerializeField] private Button clearButton;
        [SerializeField] private Button backButton;
        [SerializeField] private Button newGameButton;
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

        public event Action<string> OnRegistrationConfirmed;
        public event Action OnBackRequested;

        private void Awake()
        {
            if (titleText != null) titleText.text = "PLAYER REGISTRATION";
            if (instructionText != null) instructionText.text = "ENTER YOUR NAME";

            if (clearButton != null) clearButton.onClick.AddListener(ClearName);
            if (backButton != null) backButton.onClick.AddListener(HandleBack);
            if (newGameButton != null) newGameButton.onClick.AddListener(ConfirmRegistration);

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

        private void Start()
        {
            RefreshUI(null, isError: false);

#if ENABLE_INPUT_SYSTEM
            EventSystem es = EventSystem.current;
            if (es != null && es.currentSelectedGameObject == null && newGameButton != null && newGameButton.IsActive())
                es.SetSelectedGameObject(newGameButton.gameObject);
#endif
        }

        private void OnDestroy()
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

        public void ClearName()
        {
            _currentName = string.Empty;
            UIAudioManager.Instance?.Play(UISoundId.UI_Back);
            RefreshUI("Nome limpo. Introduza a sua alcunha real.", isError: false);
        }

        public void ConfirmRegistration()
        {
            if (!ValidateName(_currentName, out string errorMsg))
            {
                UIAudioManager.Instance?.Play(UISoundId.UI_Item_Reject);
                RefreshUI(errorMsg, isError: true);
                return;
            }

            string finalName = _currentName.Trim();
            UIAudioManager.Instance?.Play(UISoundId.UI_Confirm);

            OnRegistrationConfirmed?.Invoke(finalName);

            if (autoNavigateWithSessionManager)
            {
                GameSessionManager session = GameSessionManager.EnsureExists();
                session.StartNewGameFlowAfterRegistration(finalName);
            }
        }

        public void HandleBack()
        {
            UIAudioManager.Instance?.Play(UISoundId.UI_Back);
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
                validationMessage = "O nome não pode ficar vazio.";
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
                               ch == ' ';
                if (!isValid)
                {
                    validationMessage = "Remova caracteres inválidos antes de continuar.";
                    return false;
                }
            }

            validationMessage = $"Guardiã registada: {trimmed}";
            return true;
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
            if (_currentName.Length == 0)
            {
                virtualKeyboard?.TriggerInvalidFeedback("O nome não pode começar com espaço.");
                return;
            }

            if (_currentName[_currentName.Length - 1] == ' ')
            {
                virtualKeyboard?.TriggerInvalidFeedback("Evite espaços consecutivos.");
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
                nameDisplayText.text = string.IsNullOrEmpty(_currentName) ? "_" : _currentName;
                nameDisplayText.color = string.IsNullOrEmpty(_currentName) ? MolimoPalette.SandDust : MolimoPalette.RoyalIvory;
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
                PixelButtonVisuals visuals = newGameButton.GetComponent<PixelButtonVisuals>();
                visuals?.SyncInteractableVisuals();
            }

            if (validationFeedbackText != null)
            {
                string messageToShow = !string.IsNullOrEmpty(overrideMessage)
                    ? overrideMessage
                    : (string.IsNullOrEmpty(_currentName) ? "Utilize o teclado MOLIMO ou o teclado físico." : defaultMessage);

                validationFeedbackText.text = messageToShow;
                validationFeedbackText.color = isError
                    ? MolimoPalette.CriticalAlert
                    : (valid ? MolimoPalette.GuardianSage : MolimoPalette.AgedParchment);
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
                          (upper == ' ' && result.Length > 0 && result[result.Length - 1] != ' ');
                if (ok) result += upper;
            }
            return result;
        }
    }
}
