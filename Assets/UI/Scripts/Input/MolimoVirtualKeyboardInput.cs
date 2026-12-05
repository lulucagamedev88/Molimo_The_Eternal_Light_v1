using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace MolimoByLulucaGameDev
{
    /// <summary>
    /// Ponte híbrida (Gamepad + Keyboard + Mouse) para o Teclado Virtual temático de Player Name Entry.
    /// Suporta D-Pad/Stick/Setas, escrita direta por teclado físico (A–Z, '-', Space, Backspace, Enter, Esc)
    /// e clique/hover por rato, preservando destaque visual fiel à referência oficial.
    /// </summary>
    public class MolimoVirtualKeyboardInput : MonoBehaviour
    {
        [Header("Referências do Ecrã de Registo")]
        [SerializeField] private VirtualKeyboardController virtualKeyboard;
        [SerializeField] private PlayerRegistrationController registrationController;

        [Header("Destaque Visual da Tecla Selecionada")]
        [SerializeField] private Sprite focusedKeySprite;
        [SerializeField] private Color focusedBackgroundColor = new Color(0.957f, 0.894f, 0.737f, 1f); // #F4E4BC
        [SerializeField] private Color focusedLabelColor = new Color(0.067f, 0.059f, 0.051f, 1f);    // #110F0D
        [SerializeField] private float focusedScaleMultiplier = 1.06f;

        private readonly List<VirtualKeyBinding> _orderedKeys = new List<VirtualKeyBinding>();
        private GameObject _lastSelectedObject;
        private VirtualKeyBinding _lastFocusedKey;
        private Sprite _cachedOriginalSprite;
        private Color _cachedOriginalBgColor = Color.white;
        private Color _cachedOriginalLabelColor = Color.white;
        private bool _subscribed;
        private bool _textInputHooked;

        private void Awake()
        {
            if (virtualKeyboard == null) virtualKeyboard = GetComponent<VirtualKeyboardController>();
            if (registrationController == null) registrationController = GetComponentInParent<PlayerRegistrationController>();
        }

        private void Start()
        {
            RebuildExplicitNavigation();
            FocusFirstKey();
        }

        private void OnEnable()
        {
            SubscribeInput();
            SubscribePhysicalKeyboard();
            RebuildExplicitNavigation();
            FocusFirstKey();
        }

        private void OnDisable()
        {
            ClearFocusedVisual();
            UnsubscribePhysicalKeyboard();
            UnsubscribeInput();
        }

        private void Update()
        {
            if (EventSystem.current == null) return;
            GameObject selected = EventSystem.current.currentSelectedGameObject;
            if (selected != _lastSelectedObject)
            {
                _lastSelectedObject = selected;
                ApplyFocusVisual(selected);
            }

            // Backspace físico (Key.backspaceKey) funciona mesmo que onTextInput não envie '\b'
            if (Keyboard.current != null && Keyboard.current.backspaceKey.wasPressedThisFrame)
            {
                virtualKeyboard?.TriggerBackspace();
            }
        }

        public void FocusFirstKey()
        {
            if (virtualKeyboard == null) return;
            IReadOnlyList<VirtualKeyBinding> keys = virtualKeyboard.KeyBindings;
            if (keys == null || keys.Count == 0) return;

            for (int i = 0; i < keys.Count; i++)
            {
                if (keys[i] != null && keys[i].button != null && keys[i].button.IsActive() && keys[i].button.IsInteractable())
                {
                    if (MolimoUIInputController.Instance != null)
                    {
                        MolimoUIInputController.Instance.SetFocus(keys[i].button.gameObject, gameObject);
                    }
                    else if (EventSystem.current != null)
                    {
                        EventSystem.current.SetSelectedGameObject(null);
                        EventSystem.current.SetSelectedGameObject(keys[i].button.gameObject);
                    }
                    ApplyFocusVisual(keys[i].button.gameObject);
                    break;
                }
            }
        }

        /// <summary>
        /// Gera Navigation.Mode.Explicit para as 3 linhas oficiais (Q–P, A–L, Z–M - ENT)
        /// mais os botões inferiores ([A] CONFIRM, [X] DELETE, [B] CANCEL).
        /// </summary>
        public void RebuildExplicitNavigation()
        {
            if (virtualKeyboard == null) return;

            _orderedKeys.Clear();
            IReadOnlyList<VirtualKeyBinding> keys = virtualKeyboard.KeyBindings;
            if (keys == null || keys.Count == 0) return;

            List<List<Button>> rows = new List<List<Button>>();
            Transform currentParent = null;
            List<Button> currentRow = null;

            for (int i = 0; i < keys.Count; i++)
            {
                VirtualKeyBinding k = keys[i];
                if (k == null || k.button == null) continue;
                _orderedKeys.Add(k);

                Transform p = k.button.transform.parent;
                if (p != currentParent)
                {
                    currentParent = p;
                    currentRow = new List<Button>();
                    rows.Add(currentRow);
                }
                currentRow.Add(k.button);
            }

            if (rows.Count == 0) return;

            Button confirmBtn = registrationController != null ? registrationController.NewGameButton : null;
            Button deleteBtn = registrationController != null ? registrationController.DeleteButton : null;
            Button cancelBtn = registrationController != null ? registrationController.BackButton : null;

            List<Button> bottomExternal = new List<Button>();
            if (confirmBtn != null) bottomExternal.Add(confirmBtn);
            if (deleteBtn != null) bottomExternal.Add(deleteBtn);
            if (cancelBtn != null) bottomExternal.Add(cancelBtn);
            if (bottomExternal.Count > 0)
            {
                rows.Add(bottomExternal);
            }

            for (int r = 0; r < rows.Count; r++)
            {
                List<Button> row = rows[r];
                for (int c = 0; c < row.Count; c++)
                {
                    Button btn = row[c];
                    if (btn == null) continue;

                    Navigation nav = btn.navigation;
                    nav.mode = Navigation.Mode.Explicit;
                    nav.selectOnLeft = row[(c - 1 + row.Count) % row.Count];
                    nav.selectOnRight = row[(c + 1) % row.Count];

                    List<Button> upRow = rows[(r - 1 + rows.Count) % rows.Count];
                    nav.selectOnUp = PickClosestColumnButton(c, row.Count, upRow);

                    List<Button> downRow = rows[(r + 1) % rows.Count];
                    nav.selectOnDown = PickClosestColumnButton(c, row.Count, downRow);

                    btn.navigation = nav;
                }
            }
        }

        private static Button PickClosestColumnButton(int colIndex, int sourceRowCount, List<Button> targetRow)
        {
            if (targetRow == null || targetRow.Count == 0) return null;
            if (sourceRowCount <= 1) return targetRow[0];

            float normalized = (float)colIndex / (sourceRowCount - 1);
            int targetIndex = Mathf.RoundToInt(normalized * (targetRow.Count - 1));
            targetIndex = Mathf.Clamp(targetIndex, 0, targetRow.Count - 1);
            return targetRow[targetIndex];
        }

        private void SubscribePhysicalKeyboard()
        {
            if (_textInputHooked || Keyboard.current == null) return;
            Keyboard.current.onTextInput += HandlePhysicalTextInput;
            _textInputHooked = true;
        }

        private void UnsubscribePhysicalKeyboard()
        {
            if (!_textInputHooked || Keyboard.current == null) return;
            Keyboard.current.onTextInput -= HandlePhysicalTextInput;
            _textInputHooked = false;
        }

        private void HandlePhysicalTextInput(char ch)
        {
            if (virtualKeyboard == null || !isActiveAndEnabled) return;
            if (ch == '\b') return; // Handled in Update via Keyboard.current.backspaceKey
            if (ch == '\r' || ch == '\n') return; // Handled via Submit/Confirm actions

            if (ch == ' ')
            {
                virtualKeyboard.TriggerSpace();
                return;
            }

            if (virtualKeyboard.IsAllowedCharacter(ch))
            {
                virtualKeyboard.TriggerCharacter(ch);
            }
        }

        private void SubscribeInput()
        {
            if (_subscribed || MolimoInputManager.Instance == null) return;

            MolimoInputManager.Instance.OnRegistrationBackspaceOrBackPressed += HandleGamepadBackspaceOrBack;
            MolimoInputManager.Instance.OnRegistrationSpacePressed += HandleGamepadSpace;
            MolimoInputManager.Instance.OnRegistrationClearPressed += HandleGamepadDelete;
            MolimoInputManager.Instance.OnRegistrationConfirmPressed += HandleGamepadConfirm;
            MolimoInputManager.Instance.OnRegistrationPreviousSectionPressed += HandleGamepadSectionJump;

            _subscribed = true;
        }

        private void UnsubscribeInput()
        {
            if (!_subscribed || MolimoInputManager.Instance == null) return;

            MolimoInputManager.Instance.OnRegistrationBackspaceOrBackPressed -= HandleGamepadBackspaceOrBack;
            MolimoInputManager.Instance.OnRegistrationSpacePressed -= HandleGamepadSpace;
            MolimoInputManager.Instance.OnRegistrationClearPressed -= HandleGamepadDelete;
            MolimoInputManager.Instance.OnRegistrationConfirmPressed -= HandleGamepadConfirm;
            MolimoInputManager.Instance.OnRegistrationPreviousSectionPressed -= HandleGamepadSectionJump;

            _subscribed = false;
        }

        private void HandleGamepadBackspaceOrBack()
        {
            if (registrationController == null || virtualKeyboard == null) return;
            registrationController.HandleBack();
        }

        private void HandleGamepadSpace()
        {
            virtualKeyboard?.TriggerSpace();
        }

        private void HandleGamepadDelete()
        {
            virtualKeyboard?.TriggerBackspace();
        }

        private void HandleGamepadConfirm()
        {
            if (registrationController != null)
            {
                registrationController.ConfirmRegistration();
            }
            else
            {
                virtualKeyboard?.TriggerConfirm();
            }
        }

        private void HandleGamepadSectionJump()
        {
            if (registrationController == null) return;

            GameObject current = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
            bool isOnConfirm = registrationController.NewGameButton != null && current == registrationController.NewGameButton.gameObject;

            if (!isOnConfirm && registrationController.NewGameButton != null && registrationController.NewGameButton.interactable)
            {
                MolimoUIInputController.Instance?.SetFocus(registrationController.NewGameButton.gameObject, gameObject);
            }
            else if (!isOnConfirm && registrationController.BackButton != null)
            {
                MolimoUIInputController.Instance?.SetFocus(registrationController.BackButton.gameObject, gameObject);
            }
            else
            {
                FocusFirstKey();
            }
        }

        private void ApplyFocusVisual(GameObject selectedGo)
        {
            ClearFocusedVisual();
            if (selectedGo == null) return;

            VirtualKeyBinding match = _orderedKeys.Find(k => k != null && k.button != null && k.button.gameObject == selectedGo);
            if (match == null) return;

            _lastFocusedKey = match;
            if (match.backgroundImage != null)
            {
                _cachedOriginalSprite = match.backgroundImage.sprite;
                _cachedOriginalBgColor = match.backgroundImage.color;
                if (focusedKeySprite != null)
                {
                    match.backgroundImage.sprite = focusedKeySprite;
                    match.backgroundImage.color = Color.white;
                }
                else
                {
                    match.backgroundImage.color = focusedBackgroundColor;
                }
            }

            if (match.labelText != null)
            {
                _cachedOriginalLabelColor = match.labelText.color;
                match.labelText.color = focusedLabelColor;
            }

            match.button.transform.localScale = Vector3.one * focusedScaleMultiplier;
        }

        private void ClearFocusedVisual()
        {
            if (_lastFocusedKey == null) return;

            if (_lastFocusedKey.backgroundImage != null)
            {
                if (focusedKeySprite != null && _cachedOriginalSprite != null)
                {
                    _lastFocusedKey.backgroundImage.sprite = _cachedOriginalSprite;
                }
                _lastFocusedKey.backgroundImage.color = _cachedOriginalBgColor;
            }

            if (_lastFocusedKey.labelText != null)
            {
                _lastFocusedKey.labelText.color = _cachedOriginalLabelColor;
            }

            if (_lastFocusedKey.button != null)
            {
                _lastFocusedKey.button.transform.localScale = Vector3.one;
            }

            _lastFocusedKey = null;
            _cachedOriginalSprite = null;
        }
    }
}
