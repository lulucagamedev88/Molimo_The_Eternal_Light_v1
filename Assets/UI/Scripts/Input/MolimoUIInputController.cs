using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace MolimoByLulucaGameDev
{
    /// <summary>
    /// Controlador centralizado de navegação UI híbrida (Gamepad + Keyboard + Mouse).
    /// Configura EventSystem + InputSystemUIInputModule com ações de ponteiro e navegação
    /// sem conflitos entre rato, teclado e gamepad, mantendo o foco seguro.
    /// </summary>
    [DisallowMultipleComponent]
    public class MolimoUIInputController : MonoBehaviour
    {
        public static MolimoUIInputController Instance { get; private set; }

        [SerializeField] private MolimoInputManager inputManager;
        [SerializeField] private bool maintainFocusWatchdog = true;

        private readonly Stack<GameObject> _focusHistory = new Stack<GameObject>();
        private GameObject _currentFallbackFocusRoot;
        private InputActionReference _moveRef;
        private InputActionReference _submitRef;
        private InputActionReference _cancelRef;
        private InputActionReference _pointRef;
        private InputActionReference _clickRef;
        private InputActionReference _middleClickRef;
        private InputActionReference _rightClickRef;
        private InputActionReference _scrollRef;
        private InputSystemUIInputModule _activeUiModule;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                return;
            }
            Instance = this;
            if (inputManager == null) inputManager = GetComponent<MolimoInputManager>();
        }

        private void Start()
        {
            ConfigureActiveSceneEventSystem();
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
            ReleaseDynamicActionReferences();
        }

        private void LateUpdate()
        {
            if (!maintainFocusWatchdog) return;
            if (inputManager == null) return;

            MolimoInputState state = inputManager.CurrentState;
            if (state == MolimoInputState.Gameplay || state == MolimoInputState.Loading)
            {
                return;
            }

            EventSystem es = EventSystem.current;
            if (es == null) return;

            GameObject current = es.currentSelectedGameObject;
            if (current == null || !current.activeInHierarchy || !IsSelectableInteractable(current))
            {
                GameObject fallback = ResolveFirstSelectable(_currentFallbackFocusRoot);
                if (fallback != null)
                {
                    es.SetSelectedGameObject(null);
                    es.SetSelectedGameObject(fallback);
                }
            }
        }

        public void ConfigureActiveSceneEventSystem()
        {
            EventSystem[] allEventSystems = FindObjectsByType<EventSystem>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            EventSystem primary;

            if (allEventSystems.Length == 0)
            {
                GameObject esGo = new GameObject("EventSystem");
                primary = esGo.AddComponent<EventSystem>();
            }
            else
            {
                primary = allEventSystems[0];
                for (int i = 1; i < allEventSystems.Length; i++)
                {
                    Destroy(allEventSystems[i].gameObject);
                }
            }

            StandaloneInputModule legacyModule = primary.GetComponent<StandaloneInputModule>();
            if (legacyModule != null)
            {
                Destroy(legacyModule);
            }

            _activeUiModule = primary.GetComponent<InputSystemUIInputModule>();
            if (_activeUiModule == null)
            {
                _activeUiModule = primary.gameObject.AddComponent<InputSystemUIInputModule>();
            }

            // Mantém foco quando o jogador clica fora de botões (sem perder navegação teclado/gamepad)
            _activeUiModule.deselectOnBackgroundClick = false;
            _activeUiModule.sendPointerHoverToParent = true;

            ApplyNavigationTiming();

            MolimoInputState state = inputManager != null ? inputManager.CurrentState : MolimoInputState.MainMenu;
            BindModuleForState(state);
        }

        public void ApplyNavigationTiming()
        {
            if (_activeUiModule == null || inputManager == null || inputManager.Settings == null) return;
            _activeUiModule.moveRepeatDelay = inputManager.Settings.UINavigationRepeatDelay;
            _activeUiModule.moveRepeatRate = inputManager.Settings.UINavigationRepeatRate;
        }

        public void BindModuleForState(MolimoInputState state)
        {
            if (_activeUiModule == null || inputManager == null || inputManager.RuntimeActionsAsset == null)
            {
                return;
            }

            _activeUiModule.actionsAsset = inputManager.RuntimeActionsAsset;
            ReleaseDynamicActionReferences();

            InputAction moveAction = null;
            InputAction submitAction = null;
            InputAction cancelAction = null;

            switch (state)
            {
                case MolimoInputState.PlayerRegistration:
                    if (inputManager.PlayerRegistrationMap != null)
                    {
                        moveAction = inputManager.PlayerRegistrationMap.FindAction("Navigate", false);
                        submitAction = inputManager.PlayerRegistrationMap.FindAction("SelectKey", false);
                        cancelAction = null;
                    }
                    break;

                case MolimoInputState.Dialogue:
                    if (inputManager.DialogueMap != null)
                    {
                        moveAction = inputManager.DialogueMap.FindAction("NavigateChoices", false);
                        submitAction = inputManager.DialogueMap.FindAction("Advance", false);
                        cancelAction = inputManager.DialogueMap.FindAction("SkipOrBack", false);
                    }
                    break;

                case MolimoInputState.Loading:
                case MolimoInputState.Gameplay:
                    moveAction = null;
                    submitAction = null;
                    cancelAction = null;
                    break;

                default:
                    if (inputManager.UIMap != null)
                    {
                        moveAction = inputManager.UIMap.FindAction("Navigate", false);
                        submitAction = inputManager.UIMap.FindAction("Submit", false);
                        cancelAction = inputManager.UIMap.FindAction("Cancel", false);
                    }
                    break;
            }

            bool allowPointer = state != MolimoInputState.Loading && state != MolimoInputState.Gameplay;
            if (allowPointer && inputManager.UIMap != null)
            {
                InputAction pt = inputManager.UIMap.FindAction("Point", false);
                InputAction clk = inputManager.UIMap.FindAction("Click", false);
                InputAction mmb = inputManager.UIMap.FindAction("MiddleClick", false);
                InputAction rmb = inputManager.UIMap.FindAction("RightClick", false);
                InputAction scr = inputManager.UIMap.FindAction("ScrollWheel", false);

                _pointRef = pt != null ? InputActionReference.Create(pt) : null;
                _clickRef = clk != null ? InputActionReference.Create(clk) : null;
                _middleClickRef = mmb != null ? InputActionReference.Create(mmb) : null;
                _rightClickRef = rmb != null ? InputActionReference.Create(rmb) : null;
                _scrollRef = scr != null ? InputActionReference.Create(scr) : null;
            }

            _moveRef = moveAction != null ? InputActionReference.Create(moveAction) : null;
            _submitRef = submitAction != null ? InputActionReference.Create(submitAction) : null;
            _cancelRef = cancelAction != null ? InputActionReference.Create(cancelAction) : null;

            _activeUiModule.move = _moveRef;
            _activeUiModule.submit = _submitRef;
            _activeUiModule.cancel = _cancelRef;
            _activeUiModule.point = _pointRef;
            _activeUiModule.leftClick = _clickRef;
            _activeUiModule.middleClick = _middleClickRef;
            _activeUiModule.rightClick = _rightClickRef;
            _activeUiModule.scrollWheel = _scrollRef;
        }

        public void SetFallbackRoot(GameObject root)
        {
            _currentFallbackFocusRoot = root;
        }

        public void ClearFocusHistory()
        {
            _focusHistory.Clear();
        }

        public void SetFocus(GameObject targetOrContainer, GameObject fallbackRoot = null)
        {
            if (fallbackRoot != null)
            {
                _currentFallbackFocusRoot = fallbackRoot;
            }
            else if (targetOrContainer != null)
            {
                _currentFallbackFocusRoot = targetOrContainer;
            }

            GameObject resolved = ResolveFirstSelectable(targetOrContainer);
            if (resolved == null || EventSystem.current == null) return;

            EventSystem.current.SetSelectedGameObject(null);
            EventSystem.current.SetSelectedGameObject(resolved);
        }

        public void PushFocusAndSelect(GameObject targetOrContainer, GameObject fallbackRoot = null)
        {
            if (EventSystem.current != null && EventSystem.current.currentSelectedGameObject != null)
            {
                _focusHistory.Push(EventSystem.current.currentSelectedGameObject);
            }
            SetFocus(targetOrContainer, fallbackRoot);
        }

        public void PopAndRestoreFocus(GameObject fallbackIfStackEmpty = null)
        {
            while (_focusHistory.Count > 0)
            {
                GameObject previous = _focusHistory.Pop();
                if (previous != null && previous.activeInHierarchy && IsSelectableInteractable(previous))
                {
                    SetFocus(previous, fallbackIfStackEmpty);
                    return;
                }
            }

            if (fallbackIfStackEmpty != null)
            {
                SetFocus(fallbackIfStackEmpty, fallbackIfStackEmpty);
            }
        }

        public static GameObject ResolveFirstSelectable(GameObject rootOrTarget)
        {
            if (rootOrTarget == null) return null;

            Selectable direct = rootOrTarget.GetComponent<Selectable>();
            if (direct != null && direct.IsActive() && direct.IsInteractable())
            {
                return direct.gameObject;
            }

            Selectable[] children = rootOrTarget.GetComponentsInChildren<Selectable>(false);
            for (int i = 0; i < children.Length; i++)
            {
                if (children[i] != null && children[i].IsActive() && children[i].IsInteractable() && children[i].navigation.mode != Navigation.Mode.None)
                {
                    return children[i].gameObject;
                }
            }

            return null;
        }

        private static bool IsSelectableInteractable(GameObject go)
        {
            if (go == null) return false;
            Selectable sel = go.GetComponent<Selectable>();
            return sel != null && sel.IsActive() && sel.IsInteractable();
        }

        private void ReleaseDynamicActionReferences()
        {
            if (_moveRef != null) { Destroy(_moveRef); _moveRef = null; }
            if (_submitRef != null) { Destroy(_submitRef); _submitRef = null; }
            if (_cancelRef != null) { Destroy(_cancelRef); _cancelRef = null; }
            if (_pointRef != null) { Destroy(_pointRef); _pointRef = null; }
            if (_clickRef != null) { Destroy(_clickRef); _clickRef = null; }
            if (_middleClickRef != null) { Destroy(_middleClickRef); _middleClickRef = null; }
            if (_rightClickRef != null) { Destroy(_rightClickRef); _rightClickRef = null; }
            if (_scrollRef != null) { Destroy(_scrollRef); _scrollRef = null; }
        }
    }
}
