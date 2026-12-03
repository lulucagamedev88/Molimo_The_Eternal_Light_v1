using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MolimoByLulucaGameDev
{
    /// <summary>
    /// Ponte oficial de Gamepad para o Teclado Virtual temático da tela Player Registration.
    /// Constrói navegação explícita entre teclas (D-Pad / Left Stick), destaca a tecla em foco,
    /// define foco inicial automático e mapeia A (selecionar), B (apagar/voltar), X (limpar), Y (espaço) e RB/Start (confirmar).
    /// </summary>
    public class MolimoVirtualKeyboardInput : MonoBehaviour
    {
        [Header("Referências do Ecrã de Registo")]
        [SerializeField] private VirtualKeyboardController virtualKeyboard;
        [SerializeField] private PlayerRegistrationController registrationController;

        [Header("Destaque Visual da Tecla Selecionada")]
        [SerializeField] private Sprite focusedKeySprite;
        [SerializeField] private Color focusedScaleTint = new Color(1f, 0.92f, 0.72f, 1f);
        [SerializeField] private float focusedScaleMultiplier = 1.07f;

        private readonly List<VirtualKeyBinding> _orderedKeys = new List<VirtualKeyBinding>();
        private GameObject _lastSelectedObject;
        private VirtualKeyBinding _lastFocusedKey;
        private Sprite _cachedOriginalSprite;
        private bool _subscribed;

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
            RebuildExplicitNavigation();
            FocusFirstKey();
        }

        private void OnDisable()
        {
            ClearFocusedVisual();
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
        /// Gera Navigation.Mode.Explicit para que o D-Pad e Analógico Esquerdo percorram
        /// linhas de números, QWERTY, ASDF, ZXCV, ações do teclado e botões Clear/Back/New Game sem becos sem saída.
        /// </summary>
        public void RebuildExplicitNavigation()
        {
            if (virtualKeyboard == null) return;

            _orderedKeys.Clear();
            IReadOnlyList<VirtualKeyBinding> keys = virtualKeyboard.KeyBindings;
            if (keys == null || keys.Count == 0) return;

            // Agrupa por linha da hierarquia (parent Transform) para preservar a matriz exata do prefab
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

            Button clearTopBtn = registrationController != null ? registrationController.ClearButton : null;
            Button backBtn = registrationController != null ? registrationController.BackButton : null;
            Button newGameBtn = registrationController != null ? registrationController.NewGameButton : null;

            if (clearTopBtn != null)
            {
                Navigation cNav = clearTopBtn.navigation;
                cNav.mode = Navigation.Mode.Explicit;
                cNav.selectOnDown = rows[0][rows[0].Count - 1];
                cNav.selectOnLeft = rows[0][0];
                clearTopBtn.navigation = cNav;
            }

            List<Button> bottomExternal = new List<Button>();
            if (backBtn != null) bottomExternal.Add(backBtn);
            if (newGameBtn != null) bottomExternal.Add(newGameBtn);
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

                    if (r == 0 && clearTopBtn != null)
                    {
                        nav.selectOnUp = clearTopBtn;
                    }
                    else
                    {
                        List<Button> upRow = rows[(r - 1 + rows.Count) % rows.Count];
                        nav.selectOnUp = PickClosestColumnButton(c, row.Count, upRow);
                    }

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

        private void SubscribeInput()
        {
            if (_subscribed || MolimoInputManager.Instance == null) return;

            MolimoInputManager.Instance.OnRegistrationBackspaceOrBackPressed += HandleGamepadBackspaceOrBack;
            MolimoInputManager.Instance.OnRegistrationSpacePressed += HandleGamepadSpace;
            MolimoInputManager.Instance.OnRegistrationClearPressed += HandleGamepadClear;
            MolimoInputManager.Instance.OnRegistrationConfirmPressed += HandleGamepadConfirm;
            MolimoInputManager.Instance.OnRegistrationPreviousSectionPressed += HandleGamepadSectionJump;

            _subscribed = true;
        }

        private void UnsubscribeInput()
        {
            if (!_subscribed || MolimoInputManager.Instance == null) return;

            MolimoInputManager.Instance.OnRegistrationBackspaceOrBackPressed -= HandleGamepadBackspaceOrBack;
            MolimoInputManager.Instance.OnRegistrationSpacePressed -= HandleGamepadSpace;
            MolimoInputManager.Instance.OnRegistrationClearPressed -= HandleGamepadClear;
            MolimoInputManager.Instance.OnRegistrationConfirmPressed -= HandleGamepadConfirm;
            MolimoInputManager.Instance.OnRegistrationPreviousSectionPressed -= HandleGamepadSectionJump;

            _subscribed = false;
        }

        private void HandleGamepadBackspaceOrBack()
        {
            if (registrationController == null || virtualKeyboard == null) return;

            GameObject current = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
            if (registrationController.BackButton != null && current == registrationController.BackButton.gameObject)
            {
                registrationController.HandleBack();
                return;
            }

            if (!string.IsNullOrEmpty(registrationController.CurrentName))
            {
                virtualKeyboard.TriggerBackspaceFromGamepad();
            }
            else
            {
                registrationController.HandleBack();
            }
        }

        private void HandleGamepadSpace()
        {
            virtualKeyboard?.TriggerSpaceFromGamepad();
        }

        private void HandleGamepadClear()
        {
            virtualKeyboard?.TriggerClearFromGamepad();
        }

        private void HandleGamepadConfirm()
        {
            if (registrationController != null)
            {
                registrationController.ConfirmRegistration();
            }
            else
            {
                virtualKeyboard?.TriggerConfirmFromGamepad();
            }
        }

        private void HandleGamepadSectionJump()
        {
            if (registrationController == null) return;

            GameObject current = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
            bool isOnNewGame = registrationController.NewGameButton != null && current == registrationController.NewGameButton.gameObject;

            if (!isOnNewGame && registrationController.NewGameButton != null && registrationController.NewGameButton.interactable)
            {
                MolimoUIInputController.Instance?.SetFocus(registrationController.NewGameButton.gameObject, gameObject);
            }
            else if (!isOnNewGame && registrationController.BackButton != null)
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
                if (focusedKeySprite != null)
                {
                    match.backgroundImage.sprite = focusedKeySprite;
                }
                match.backgroundImage.color = focusedScaleTint;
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
                _lastFocusedKey.backgroundImage.color = Color.white;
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
