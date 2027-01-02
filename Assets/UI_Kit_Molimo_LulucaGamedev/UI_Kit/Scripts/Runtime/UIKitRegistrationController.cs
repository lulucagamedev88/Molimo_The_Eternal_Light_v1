using System.Collections.Generic;
using System.Text.RegularExpressions;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace MolimoByLulucaGameDev
{
    /// <summary>
    /// 02. Registo / Inserir Nome (100% Português).
    /// Slot 01, limite 0/16, teclado virtual QWERTY + — + ENT, CONFIRMAR / APAGAR / CANCELAR.
    /// </summary>
    public class UIKitRegistrationController : MonoBehaviour
    {
        public const int MaxLength = 16;
        private static readonly Regex ValidRegex = new Regex("^[A-Z0-9\\- ]+$", RegexOptions.Compiled);

        [Header("Cabeçalho & Entrada")]
        public TextMeshProUGUI tabTitleText;
        public TextMeshProUGUI charCountText;
        public TextMeshProUGUI inlineCharCountText;
        public TMP_InputField nameInput;
        public Graphic blockCaret;

        [Header("Teclado Virtual (QWERTY + — + ENT)")]
        public List<Button> keyButtons = new List<Button>();
        public List<string> keyValues = new List<string>();

        [Header("Ações (PT)")]
        public Button confirmButton;
        public Button deleteButton;
        public Button cancelButton;

        [Header("Configuração")]
        public int slotId = 1;
        public float caretBlinkInterval = 0.52f;

        private float _caretTimer;
        private bool _caretVisible = true;
        private bool _suppressInputEvent;
        private int _lastLength = -1;

        private void Start()
        {
            if (UIKitSession.Instance != null)
                slotId = UIKitSession.Instance.activeSlotId;

            if (tabTitleText != null)
                tabTitleText.text = $"INSERIR NOME · SLOT 0{slotId}";

            if (nameInput != null)
            {
                nameInput.characterLimit = MaxLength;
                nameInput.onValueChanged.AddListener(OnInputChanged);
                nameInput.onSubmit.AddListener(_ => ConfirmName());
                nameInput.text = "";
                nameInput.Select();
                nameInput.ActivateInputField();
            }

            for (int i = 0; i < keyButtons.Count && i < keyValues.Count; i++)
            {
                string key = keyValues[i];
                if (keyButtons[i] != null)
                    keyButtons[i].onClick.AddListener(() => HandleVirtualKey(key));
            }

            if (confirmButton != null) confirmButton.onClick.AddListener(ConfirmName);
            if (deleteButton != null) deleteButton.onClick.AddListener(DeleteLastChar);
            if (cancelButton != null) cancelButton.onClick.AddListener(CancelRegistration);

            RefreshUI();
        }

        private void Update()
        {
            // Cursor em bloco piscante quando o campo está vazio
            if (blockCaret != null)
            {
                bool showEmptyCaret = _lastLength <= 0;
                if (!showEmptyCaret)
                {
                    if (blockCaret.gameObject.activeSelf)
                        blockCaret.gameObject.SetActive(false);
                }
                else
                {
                    _caretTimer += Time.unscaledDeltaTime;
                    if (_caretTimer >= caretBlinkInterval)
                    {
                        _caretTimer = 0f;
                        _caretVisible = !_caretVisible;
                        blockCaret.gameObject.SetActive(_caretVisible);
                    }
                    else if (!blockCaret.gameObject.activeSelf && _caretVisible)
                    {
                        blockCaret.gameObject.SetActive(true);
                    }
                }
            }

            if (Keyboard.current != null)
            {
                if (Keyboard.current.escapeKey.wasPressedThisFrame) CancelRegistration();
                else if (Keyboard.current.enterKey.wasPressedThisFrame && (nameInput == null || !nameInput.isFocused)) ConfirmName();
            }
            else if (Gamepad.current != null)
            {
                if (Gamepad.current.buttonEast.wasPressedThisFrame) CancelRegistration();
                else if (Gamepad.current.buttonWest.wasPressedThisFrame) DeleteLastChar();
            }
        }

        private void OnInputChanged(string raw)
        {
            if (_suppressInputEvent) return;
            string upper = (raw ?? "").ToUpperInvariant();
            if (upper.Length > MaxLength) upper = upper.Substring(0, MaxLength);
            if (upper != raw && nameInput != null)
            {
                _suppressInputEvent = true;
                nameInput.text = upper;
                nameInput.caretPosition = upper.Length;
                _suppressInputEvent = false;
            }
            RefreshUI();
        }

        private void HandleVirtualKey(string key)
        {
            if (key == "ENT")
            {
                ConfirmName();
                return;
            }
            string current = GetCurrentName();
            if (current.Length >= MaxLength)
            {
                UIKitAudioManager.PlaySafe(UIKitSoundId.Disabled);
                return;
            }
            string ch = key == "—" ? "-" : key.ToUpperInvariant();
            SetName(current + ch);
        }

        public void DeleteLastChar()
        {
            string current = GetCurrentName();
            if (current.Length > 0)
                SetName(current.Substring(0, current.Length - 1));
        }

        public void ConfirmName()
        {
            string trimmed = GetCurrentName().Trim();
            if (!IsValid(trimmed))
            {
                UIKitAudioManager.PlaySafe(UIKitSoundId.Exit);
                return;
            }
            if (UIKitSession.Instance != null)
            {
                UIKitSession.Instance.SaveRegistration(trimmed, slotId);
                UIKitSession.Instance.LoadSceneIfAvailable(UIKitSession.Instance.cutsceneSceneName);
            }
        }

        public void CancelRegistration()
        {
            if (UIKitSession.Instance != null)
                UIKitSession.Instance.LoadSceneIfAvailable(UIKitSession.Instance.mainMenuSceneName);
        }

        public bool IsValid(string val)
        {
            if (string.IsNullOrWhiteSpace(val)) return false;
            string trimmed = val.Trim();
            return trimmed.Length >= 2 && ValidRegex.IsMatch(trimmed);
        }

        private string GetCurrentName()
        {
            return nameInput != null ? nameInput.text : "";
        }

        private void SetName(string value)
        {
            if (nameInput == null) return;
            _suppressInputEvent = true;
            nameInput.text = value;
            nameInput.caretPosition = value.Length;
            _suppressInputEvent = false;
            RefreshUI();
        }

        private void RefreshUI()
        {
            string current = GetCurrentName();
            _lastLength = current.Length;
            string countStr = $"{current.Length} / {MaxLength}";
            if (charCountText != null)
                charCountText.text = countStr;
            if (inlineCharCountText != null)
                inlineCharCountText.text = countStr;
            if (nameInput != null)
            {
                bool showNativeCaret = current.Length > 0;
                nameInput.customCaretColor = true;
                nameInput.caretWidth = showNativeCaret ? 2 : 0;
                nameInput.caretColor = showNativeCaret
                    ? UIKitPalette.Champagne
                    : new Color(UIKitPalette.Champagne.r, UIKitPalette.Champagne.g, UIKitPalette.Champagne.b, 0f);
            }
            if (confirmButton != null)
                confirmButton.interactable = IsValid(current);
        }
    }
}
