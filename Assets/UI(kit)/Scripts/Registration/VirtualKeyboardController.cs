using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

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
    /// Teclado virtual oficial MOLIMO (layout QWERTY de 3 linhas conforme referência visual:
    /// Row 1: Q W E R T Y U I O P | Row 2: A S D F G H J K L | Row 3: Z X C V B N M - ENT).
    /// Suporta Gamepad, Teclado físico e Rato com resposta visual e sonora centralizada.
    /// </summary>
    public class VirtualKeyboardController : MonoBehaviour
    {
        [Header("Regras de Validação")]
        [SerializeField] [Range(4, 24)] private int maxCharacters = 16;
        [SerializeField] private bool includeNumbers = false;
        [SerializeField] private bool allowHyphen = true;
        [SerializeField] private bool allowSpaces = true;

        [Header("Visuais das Teclas (UI Kit Aprovado)")]
        [SerializeField] private Sprite normalKeySprite;
        [SerializeField] private Sprite pressedKeySprite;
        [SerializeField] private Sprite confirmNormalSprite;
        [SerializeField] private Sprite confirmPressedSprite;
        [SerializeField] [Min(0.05f)] private float pressedVisualDuration = 0.12f;

        [Header("Áudio UI Oficial (3 Sons Centrais)")]
        [SerializeField] private UISoundId keyPressSound = UISoundId.UI_Select;
        [SerializeField] private UISoundId spaceSound = UISoundId.UI_Select;
        [SerializeField] private UISoundId backspaceSound = UISoundId.UI_Exit;
        [SerializeField] private UISoundId confirmSound = UISoundId.UI_Enter;
        [SerializeField] private UISoundId invalidInputSound = UISoundId.UI_Exit;

        [Header("Teclas Ligadas na Hierarquia")]
        [SerializeField] private List<VirtualKeyBinding> keyBindings = new List<VirtualKeyBinding>();

        private readonly Dictionary<string, VirtualKeyBinding> _keyLookup = new Dictionary<string, VirtualKeyBinding>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<VirtualKeyBinding, Coroutine> _pulseRoutines = new Dictionary<VirtualKeyBinding, Coroutine>();

        public int MaxCharacters => maxCharacters;
        public bool IncludeNumbers => includeNumbers;
        public IReadOnlyList<VirtualKeyBinding> KeyBindings => keyBindings;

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

        public void SetMaxCharacters(int max)
        {
            maxCharacters = Mathf.Clamp(max, 4, 24);
        }

        // Métodos públicos híbridos (Gamepad + Teclado + Rato)
        public void TriggerCharacter(char rawChar) => ProcessIncomingCharacter(rawChar, pulseMatchingVisual: true);
        public void TriggerSpace() => TriggerSpaceInternal(pulseMatchingVisual: true);
        public void TriggerBackspace() => TriggerBackspaceInternal(pulseMatchingVisual: true);
        public void TriggerConfirm() => TriggerConfirmInternal(pulseMatchingVisual: true);

        public void TriggerClear()
        {
            if (_keyLookup.TryGetValue("CLEAR", out VirtualKeyBinding visual))
            {
                PulseKeyVisual(visual);
            }
            UIAudioManager.Instance?.Play(backspaceSound);
            OnClearInput?.Invoke();
        }

        // Aliases de compatibilidade com versões anteriores
        public void TriggerCharacterFromGamepad(char rawChar) => TriggerCharacter(rawChar);
        public void TriggerSpaceFromGamepad() => TriggerSpace();
        public void TriggerBackspaceFromGamepad() => TriggerBackspace();
        public void TriggerClearFromGamepad() => TriggerClear();
        public void TriggerConfirmFromGamepad() => TriggerConfirm();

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
            if (allowHyphen && (upper == '-' || upper == '—')) return true;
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
                        char ch = binding.keyLabel[0] == '—' ? '-' : binding.keyLabel[0];
                        ProcessIncomingCharacter(ch, pulseMatchingVisual: false);
                    }
                    break;

                case VirtualKeyAction.Space:
                    TriggerSpaceInternal(pulseMatchingVisual: false);
                    break;

                case VirtualKeyAction.Backspace:
                    TriggerBackspaceInternal(pulseMatchingVisual: false);
                    break;

                case VirtualKeyAction.Clear:
                    UIAudioManager.Instance?.Play(backspaceSound);
                    OnClearInput?.Invoke();
                    break;

                case VirtualKeyAction.Confirm:
                    TriggerConfirmInternal(pulseMatchingVisual: false);
                    break;
            }
        }

        private void ProcessIncomingCharacter(char rawChar, bool pulseMatchingVisual)
        {
            if (char.IsControl(rawChar)) return;

            char normalizedChar = rawChar == '—' ? '-' : char.ToUpperInvariant(rawChar);

            if (!IsAllowedCharacter(normalizedChar))
            {
                TriggerInvalidFeedback("Caractere inválido. Use letras A–Z ou hífen '-'.");
                return;
            }

            if (pulseMatchingVisual && _keyLookup.TryGetValue(normalizedChar.ToString(), out VirtualKeyBinding visual))
            {
                PulseKeyVisual(visual);
            }

            UIAudioManager.Instance?.Play(keyPressSound);
            OnCharacterInput?.Invoke(normalizedChar);
        }

        private void TriggerSpaceInternal(bool pulseMatchingVisual)
        {
            if (!allowSpaces)
            {
                TriggerInvalidFeedback("Espaços não são permitidos.");
                return;
            }

            if (pulseMatchingVisual && _keyLookup.TryGetValue("SPACE", out VirtualKeyBinding visual))
            {
                PulseKeyVisual(visual);
            }

            UIAudioManager.Instance?.Play(spaceSound);
            OnSpaceInput?.Invoke();
        }

        private void TriggerBackspaceInternal(bool pulseMatchingVisual)
        {
            if (pulseMatchingVisual && _keyLookup.TryGetValue("BACKSPACE", out VirtualKeyBinding visual))
            {
                PulseKeyVisual(visual);
            }

            UIAudioManager.Instance?.Play(backspaceSound);
            OnBackspaceInput?.Invoke();
        }

        private void TriggerConfirmInternal(bool pulseMatchingVisual)
        {
            if (pulseMatchingVisual && _keyLookup.TryGetValue("CONFIRM", out VirtualKeyBinding visual))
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
            if (binding.action == VirtualKeyAction.Space) return "SPACE";
            if (binding.action == VirtualKeyAction.Backspace) return "BACKSPACE";
            if (binding.action == VirtualKeyAction.Clear) return "CLEAR";
            if (binding.action == VirtualKeyAction.Confirm) return "CONFIRM";

            string lbl = string.IsNullOrWhiteSpace(binding.keyLabel) ? string.Empty : binding.keyLabel.Trim().ToUpperInvariant();
            if (lbl == "—") return "-";
            return lbl;
        }
    }
}
