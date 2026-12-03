using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace MolimoByLulucaGameDev
{
    public enum VirtualKeyAction
    {
        Character = 0,
        Space = 1,
        Backspace = 2,
        Clear = 3,
        Confirm = 4
    }

    [Serializable]
    public class VirtualKeyBinding
    {
        public string keyLabel;
        public VirtualKeyAction action = VirtualKeyAction.Character;
        public Button button;
        public Image backgroundImage;
        public TMP_Text labelText;
    }

    /// <summary>
    /// Teclado virtual temático MOLIMO (A-Z, 0-9 opcional, Space, Backspace, Enter/Confirm).
    /// Suporta clique com rato e entrada simultânea por teclado físico com feedback visual e sonoro.
    /// </summary>
    public class VirtualKeyboardController : MonoBehaviour
    {
        [Header("Regras de Validação")]
        [SerializeField] [Range(4, 24)] private int maxCharacters = 16;
        [SerializeField] private bool includeNumbers = true;
        [SerializeField] private bool allowSpaces = true;
        [SerializeField] private bool listenPhysicalKeyboard = true;

        [Header("Visuais das Teclas (UI Kit Aprovado)")]
        [SerializeField] private Sprite normalKeySprite;
        [SerializeField] private Sprite pressedKeySprite;
        [SerializeField] private Sprite confirmNormalSprite;
        [SerializeField] private Sprite confirmPressedSprite;
        [SerializeField] [Min(0.05f)] private float pressedVisualDuration = 0.12f;

        [Header("Áudio (Reutiliza UIAudioManager existente)")]
        [SerializeField] private UISoundId keyPressSound = UISoundId.UI_Item_Select;
        [SerializeField] private UISoundId spaceSound = UISoundId.UI_Button_Click;
        [SerializeField] private UISoundId backspaceSound = UISoundId.UI_Back;
        [SerializeField] private UISoundId confirmSound = UISoundId.UI_Confirm;
        [SerializeField] private UISoundId invalidInputSound = UISoundId.UI_Item_Reject;

        [Header("Teclas Ligadas na Hierarquia")]
        [SerializeField] private List<VirtualKeyBinding> keyBindings = new List<VirtualKeyBinding>();

        private readonly Dictionary<string, VirtualKeyBinding> _keyLookup = new Dictionary<string, VirtualKeyBinding>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<VirtualKeyBinding, Coroutine> _pulseRoutines = new Dictionary<VirtualKeyBinding, Coroutine>();

        public int MaxCharacters => maxCharacters;
        public bool IncludeNumbers => includeNumbers;

        public event Action<char> OnCharacterInput;
        public event Action OnBackspaceInput;
        public event Action OnSpaceInput;
        public event Action OnClearInput;
        public event Action OnConfirmInput;
        public event Action<string> OnInvalidInput;

        private void Awake()
        {
            BindAllKeys();
        }

        private void OnEnable()
        {
#if ENABLE_INPUT_SYSTEM
            if (listenPhysicalKeyboard && Keyboard.current != null)
            {
                Keyboard.current.onTextInput += HandleInputSystemChar;
            }
#endif
        }

        private void OnDisable()
        {
#if ENABLE_INPUT_SYSTEM
            if (Keyboard.current != null)
            {
                Keyboard.current.onTextInput -= HandleInputSystemChar;
            }
#endif
        }

        private void Update()
        {
            if (!listenPhysicalKeyboard) return;

#if ENABLE_INPUT_SYSTEM
            Keyboard kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.backspaceKey.wasPressedThisFrame)
                {
                    TriggerBackspace(fromPhysicalKeyboard: true);
                }
                else if (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame)
                {
                    TriggerConfirm(fromPhysicalKeyboard: true);
                }
                else if (kb.spaceKey.wasPressedThisFrame)
                {
                    TriggerSpace(fromPhysicalKeyboard: true);
                }
            }
#elif ENABLE_LEGACY_INPUT_MANAGER
            if (!string.IsNullOrEmpty(Input.inputString))
            {
                foreach (char c in Input.inputString)
                {
                    if (c == '\b')
                    {
                        TriggerBackspace(fromPhysicalKeyboard: true);
                    }
                    else if (c == '\n' || c == '\r')
                    {
                        TriggerConfirm(fromPhysicalKeyboard: true);
                    }
                    else if (c == ' ')
                    {
                        TriggerSpace(fromPhysicalKeyboard: true);
                    }
                    else
                    {
                        ProcessIncomingCharacter(c, fromPhysicalKeyboard: true);
                    }
                }
            }
#endif
        }

        public void SetMaxCharacters(int max)
        {
            maxCharacters = Mathf.Clamp(max, 4, 24);
        }

        public void SetPhysicalKeyboardListening(bool active)
        {
            listenPhysicalKeyboard = active;
        }

        public void BindAllKeys()
        {
            _keyLookup.Clear();
            foreach (VirtualKeyBinding binding in keyBindings)
            {
                if (binding == null || binding.button == null) continue;

                string lookupKey = NormalizeLookupKey(binding);
                if (!string.IsNullOrEmpty(lookupKey))
                {
                    _keyLookup[lookupKey] = binding;
                }

                VirtualKeyBinding captured = binding;
                captured.button.onClick.RemoveAllListeners();
                captured.button.onClick.AddListener(() => HandleVirtualButtonClicked(captured));
            }
        }

        public void RegisterKeyBinding(VirtualKeyBinding binding)
        {
            if (binding == null) return;
            keyBindings.Add(binding);
            BindAllKeys();
        }

        public bool IsAllowedCharacter(char rawChar)
        {
            char upper = char.ToUpperInvariant(rawChar);
            if (upper >= 'A' && upper <= 'Z') return true;
            if (includeNumbers && upper >= '0' && upper <= '9') return true;
            return false;
        }

        public void TriggerInvalidFeedback(string reason)
        {
            UIAudioManager.Instance?.Play(invalidInputSound);
            OnInvalidInput?.Invoke(reason);
        }

        private void HandleVirtualButtonClicked(VirtualKeyBinding binding)
        {
            PulseKeyVisual(binding);

            switch (binding.action)
            {
                case VirtualKeyAction.Character:
                    if (!string.IsNullOrEmpty(binding.keyLabel))
                    {
                        ProcessIncomingCharacter(binding.keyLabel[0], fromPhysicalKeyboard: false);
                    }
                    break;

                case VirtualKeyAction.Space:
                    TriggerSpace(fromPhysicalKeyboard: false);
                    break;

                case VirtualKeyAction.Backspace:
                    TriggerBackspace(fromPhysicalKeyboard: false);
                    break;

                case VirtualKeyAction.Clear:
                    UIAudioManager.Instance?.Play(backspaceSound);
                    OnClearInput?.Invoke();
                    break;

                case VirtualKeyAction.Confirm:
                    TriggerConfirm(fromPhysicalKeyboard: false);
                    break;
            }
        }

#if ENABLE_INPUT_SYSTEM
        private void HandleInputSystemChar(char ch)
        {
            if (!listenPhysicalKeyboard || !isActiveAndEnabled) return;
            if (ch == '\b' || ch == '\n' || ch == '\r' || ch == ' ') return;
            ProcessIncomingCharacter(ch, fromPhysicalKeyboard: true);
        }
#endif

        private void ProcessIncomingCharacter(char rawChar, bool fromPhysicalKeyboard)
        {
            if (char.IsControl(rawChar)) return;

            if (!IsAllowedCharacter(rawChar))
            {
                TriggerInvalidFeedback("Caractere inválido. Use apenas letras A–Z" + (includeNumbers ? " e dígitos 0–9." : "."));
                return;
            }

            char normalized = char.ToUpperInvariant(rawChar);
            if (fromPhysicalKeyboard && _keyLookup.TryGetValue(normalized.ToString(), out VirtualKeyBinding visual))
            {
                PulseKeyVisual(visual);
            }

            UIAudioManager.Instance?.Play(keyPressSound);
            OnCharacterInput?.Invoke(normalized);
        }

        private void TriggerSpace(bool fromPhysicalKeyboard)
        {
            if (!allowSpaces)
            {
                TriggerInvalidFeedback("Espaços não são permitidos.");
                return;
            }

            if (fromPhysicalKeyboard && _keyLookup.TryGetValue("SPACE", out VirtualKeyBinding visual))
            {
                PulseKeyVisual(visual);
            }

            UIAudioManager.Instance?.Play(spaceSound);
            OnSpaceInput?.Invoke();
        }

        private void TriggerBackspace(bool fromPhysicalKeyboard)
        {
            if (fromPhysicalKeyboard && _keyLookup.TryGetValue("BACKSPACE", out VirtualKeyBinding visual))
            {
                PulseKeyVisual(visual);
            }

            UIAudioManager.Instance?.Play(backspaceSound);
            OnBackspaceInput?.Invoke();
        }

        private void TriggerConfirm(bool fromPhysicalKeyboard)
        {
            if (fromPhysicalKeyboard && _keyLookup.TryGetValue("CONFIRM", out VirtualKeyBinding visual))
            {
                PulseKeyVisual(visual);
            }

            UIAudioManager.Instance?.Play(confirmSound);
            OnConfirmInput?.Invoke();
        }

        private void PulseKeyVisual(VirtualKeyBinding binding)
        {
            if (binding == null || binding.backgroundImage == null) return;
            if (!gameObject.activeInHierarchy) return;

            if (_pulseRoutines.TryGetValue(binding, out Coroutine running) && running != null)
            {
                StopCoroutine(running);
            }

            _pulseRoutines[binding] = StartCoroutine(PulseKeyRoutine(binding));
        }

        private IEnumerator PulseKeyRoutine(VirtualKeyBinding binding)
        {
            bool isConfirm = binding.action == VirtualKeyAction.Confirm;
            Sprite activePressed = isConfirm && confirmPressedSprite != null ? confirmPressedSprite : pressedKeySprite;
            Sprite activeNormal = isConfirm && confirmNormalSprite != null ? confirmNormalSprite : normalKeySprite;

            RectTransform rt = binding.button != null ? binding.button.GetComponent<RectTransform>() : null;
            Vector2 originalPos = rt != null ? rt.anchoredPosition : Vector2.zero;

            if (activePressed != null) binding.backgroundImage.sprite = activePressed;
            if (rt != null) rt.anchoredPosition = originalPos + new Vector2(0f, -2f);

            yield return new WaitForSecondsRealtime(pressedVisualDuration);

            if (activeNormal != null && binding.backgroundImage != null)
            {
                binding.backgroundImage.sprite = activeNormal;
            }
            if (rt != null) rt.anchoredPosition = originalPos;

            _pulseRoutines[binding] = null;
        }

        private static string NormalizeLookupKey(VirtualKeyBinding binding)
        {
            return binding.action switch
            {
                VirtualKeyAction.Space => "SPACE",
                VirtualKeyAction.Backspace => "BACKSPACE",
                VirtualKeyAction.Clear => "CLEAR",
                VirtualKeyAction.Confirm => "CONFIRM",
                _ => string.IsNullOrWhiteSpace(binding.keyLabel) ? string.Empty : binding.keyLabel.Trim().ToUpperInvariant()
            };
        }
    }
}
