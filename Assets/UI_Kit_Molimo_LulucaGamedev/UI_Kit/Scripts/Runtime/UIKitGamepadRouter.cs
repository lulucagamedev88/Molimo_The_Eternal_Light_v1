using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace MolimoByLulucaGameDev
{
    /// <summary>
    /// Binding contextual de um ecra: que acoes do action map "UI" ficam ativas
    /// enquanto a janela correspondant estiver activa.
    /// </summary>
    [Serializable]
    public class UIKitGamepadScreenBinding
    {
        public string screenName;
        public GameObject windowRoot;
        public bool navigate = true;
        public bool submit = true;
        public bool cancel = true;
        public bool tabPrev;
        public bool tabNext;
        public bool actionWest;
        public bool actionNorth;
        public bool mapCenter;
        public bool zoom;
        public bool pause;
    }

    /// <summary>
    /// Modal que faz push/pop do foco do EventSystem, restaurando o botao
    /// anteriormente selecionado ao fechar.
    /// </summary>
    [Serializable]
    public class UIKitGamepadModalBinding
    {
        public GameObject root;
        public GameObject initialFocus;
    }

    /// <summary>
    /// Router de Gamepad do MOLIMO UI_Kit (action map "UI" do asset
    /// MolimoUIInputActions). Mantém o foco no EventSystem durante a abertura/
    /// fecho de modais, restaura o último botão ao voltar de um modal, aplica o
    /// mapeamento contextual por ecrã e dispara os sons do Sound Kit sem
    /// duplicar chamadas dos UIKitButtonFX.
    /// </summary>
    [DisallowMultipleComponent]
    public class UIKitGamepadRouter : MonoBehaviour
    {
        [Header("Input Actions (MolimoUIInputActions / UI)")]
        [SerializeField] private InputActionAsset actionAsset;
        [SerializeField] private InputActionReference navigateAction;
        [SerializeField] private InputActionReference submitAction;
        [SerializeField] private InputActionReference cancelAction;
        [SerializeField] private InputActionReference tabPrevAction;
        [SerializeField] private InputActionReference tabNextAction;
        [SerializeField] private InputActionReference actionWestAction;
        [SerializeField] private InputActionReference actionNorthAction;
        [SerializeField] private InputActionReference mapCenterAction;
        [SerializeField] private InputActionReference zoomAction;
        [SerializeField] private InputActionReference pauseAction;

        [Header("EventSystem / Focus")]
        [SerializeField] private EventSystem eventSystem;
        [SerializeField] private GameObject defaultSelected;
        [SerializeField] private bool keepFocus = true;

        [Header("Screens (mapeamento contextual por ecra)")]
        [SerializeField] private UIKitGamepadScreenBinding[] screens =
        {
            new UIKitGamepadScreenBinding { screenName = "MainMenu", navigate = true, submit = true, cancel = false },
            new UIKitGamepadScreenBinding { screenName = "Registration", navigate = true, submit = true, cancel = true, actionWest = true },
            new UIKitGamepadScreenBinding { screenName = "Cutscene", navigate = false, submit = true, cancel = false },
            new UIKitGamepadScreenBinding { screenName = "HUD", navigate = true, submit = false, cancel = false, actionWest = true, zoom = true, pause = true },
            new UIKitGamepadScreenBinding { screenName = "WorldMap", navigate = true, submit = true, cancel = true, tabPrev = true, tabNext = true, actionWest = true, actionNorth = true, mapCenter = true, zoom = true },
            new UIKitGamepadScreenBinding { screenName = "Inventory", navigate = true, submit = true, cancel = true, tabPrev = true, tabNext = true, actionWest = true, actionNorth = true },
            new UIKitGamepadScreenBinding { screenName = "Equipment", navigate = true, submit = true, cancel = true, actionWest = true },
            new UIKitGamepadScreenBinding { screenName = "Shop", navigate = true, submit = true, cancel = true, tabPrev = true, tabNext = true },
        };
        [SerializeField] private bool autoDetectScreens = true;

        [Header("Modals (push/pop de foco)")]
        [SerializeField] private UIKitGamepadModalBinding[] modals;
        [SerializeField] private bool autoDetectModals = true;

        [Header("Sound Kit (sem duplicar sons do UIKitButtonFX)")]
        [SerializeField] private bool playNavigationSounds = true;
        [SerializeField] private bool playSubmitSounds = true;
        [SerializeField] private bool playCancelSounds = true;

        public event Action<Vector2> Navigated;
        public event Action Submitted;
        public event Action Cancelled;
        public event Action TabPrevious;
        public event Action TabNext;
        public event Action WestAction;
        public event Action NorthAction;
        public event Action MapCentered;
        public event Action<Vector2> Zoomed;
        public event Action PauseRequested;

        public UIKitGamepadScreenBinding ActiveScreen { get; private set; }

        private readonly Stack<GameObject> _focusStack = new Stack<GameObject>();
        private GameObject _lastObservedSelected;
        private GameObject _lastNonNullSelected;
        private Vector2 _lastNavigate;
        private Vector2 _lastZoom;
        private bool[] _modalStates = new bool[0];
        private int _lastSoundFrame = -1;
        private UIKitSoundId _lastSoundId;

        private void OnEnable()
        {
            ResolveActionReferences();

            if (HasAction(submitAction)) submitAction.action.performed += HandleSubmit;
            if (HasAction(cancelAction)) cancelAction.action.performed += HandleCancel;
            if (HasAction(tabPrevAction)) tabPrevAction.action.performed += HandleTabPrev;
            if (HasAction(tabNextAction)) tabNextAction.action.performed += HandleTabNext;
            if (HasAction(actionWestAction)) actionWestAction.action.performed += HandleActionWest;
            if (HasAction(actionNorthAction)) actionNorthAction.action.performed += HandleActionNorth;
            if (HasAction(mapCenterAction)) mapCenterAction.action.performed += HandleMapCenter;
            if (HasAction(pauseAction)) pauseAction.action.performed += HandlePause;

            if (modals != null)
                _modalStates = new bool[modals.Length];

            if (HasScreens())
                ApplyScreen(null);
        }

        private void OnDisable()
        {
            if (HasAction(submitAction)) submitAction.action.performed -= HandleSubmit;
            if (HasAction(cancelAction)) cancelAction.action.performed -= HandleCancel;
            if (HasAction(tabPrevAction)) tabPrevAction.action.performed -= HandleTabPrev;
            if (HasAction(tabNextAction)) tabNextAction.action.performed -= HandleTabNext;
            if (HasAction(actionWestAction)) actionWestAction.action.performed -= HandleActionWest;
            if (HasAction(actionNorthAction)) actionNorthAction.action.performed -= HandleActionNorth;
            if (HasAction(mapCenterAction)) mapCenterAction.action.performed -= HandleMapCenter;
            if (HasAction(pauseAction)) pauseAction.action.performed -= HandlePause;

            _focusStack.Clear();
            ActiveScreen = null;
        }

        private void Update()
        {
            if (IsEnabled(navigateAction))
            {
                Vector2 value = navigateAction.action.ReadValue<Vector2>();
                if (value != _lastNavigate)
                {
                    _lastNavigate = value;
                    Navigated?.Invoke(value);
                }
            }
            else
            {
                _lastNavigate = Vector2.zero;
            }

            if (IsEnabled(zoomAction))
            {
                Vector2 value = zoomAction.action.ReadValue<Vector2>();
                if (value != _lastZoom)
                {
                    _lastZoom = value;
                    Zoomed?.Invoke(value);
                }
            }
            else
            {
                _lastZoom = Vector2.zero;
            }
        }

        private void LateUpdate()
        {
            EventSystem es = ResolveEventSystem();
            if (es == null)
                return;

            GameObject selected = es.currentSelectedGameObject;
            if (selected != _lastObservedSelected)
            {
                _lastObservedSelected = selected;
                if (selected != null)
                {
                    _lastNonNullSelected = selected;
                    PlayNavigateSound(selected);
                }
                else if (keepFocus && ActiveScreen != null && _focusStack.Count == 0 && _lastNonNullSelected != null)
                {
                    es.SetSelectedGameObject(_lastNonNullSelected);
                }
            }

            if (autoDetectModals)
                DetectModals();
            if (autoDetectScreens)
                DetectScreen();
        }

        public void SetScreen(string screenName)
        {
            if (!HasScreens())
                return;
            for (int i = 0; i < screens.Length; i++)
            {
                if (screens[i] != null && screens[i].screenName == screenName)
                {
                    ApplyScreen(screens[i]);
                    return;
                }
            }
        }

        public void OpenModal(GameObject root, GameObject initialFocus)
        {
            EventSystem es = ResolveEventSystem();
            if (es == null)
                return;
            _focusStack.Push(es.currentSelectedGameObject);
            SetFocus(initialFocus != null ? initialFocus : FindFirstSelectable(root));
        }

        public void CloseModal()
        {
            EventSystem es = ResolveEventSystem();
            if (es == null)
                return;
            GameObject restore = _focusStack.Count > 0 ? _focusStack.Pop() : defaultSelected;
            if (restore == null)
                restore = _lastNonNullSelected;
            SetFocus(restore);
        }

        public void SetFocus(GameObject target)
        {
            EventSystem es = ResolveEventSystem();
            if (es == null || target == null)
                return;
            es.SetSelectedGameObject(target);
            _lastNonNullSelected = target;
        }

        private void DetectModals()
        {
            if (modals == null)
                return;
            if (_modalStates.Length != modals.Length)
                _modalStates = new bool[modals.Length];

            for (int i = 0; i < modals.Length; i++)
            {
                UIKitGamepadModalBinding binding = modals[i];
                if (binding == null || binding.root == null)
                    continue;

                bool active = binding.root.activeInHierarchy;
                if (active && !_modalStates[i])
                {
                    _modalStates[i] = true;
                    OpenModal(binding.root, binding.initialFocus);
                }
                else if (!active && _modalStates[i])
                {
                    _modalStates[i] = false;
                    CloseModal();
                }
            }
        }

        private void DetectScreen()
        {
            if (!HasScreens())
                return;

            UIKitGamepadScreenBinding active = null;
            for (int i = 0; i < screens.Length; i++)
            {
                UIKitGamepadScreenBinding binding = screens[i];
                if (binding != null && binding.windowRoot != null && binding.windowRoot.activeInHierarchy)
                    active = binding;
            }

            if (active != ActiveScreen)
                ApplyScreen(active);
        }

        private void ApplyScreen(UIKitGamepadScreenBinding screen)
        {
            ActiveScreen = screen;
            SetEnabled(navigateAction, screen != null && screen.navigate);
            SetEnabled(submitAction, screen != null && screen.submit);
            SetEnabled(cancelAction, screen != null && screen.cancel);
            SetEnabled(tabPrevAction, screen != null && screen.tabPrev);
            SetEnabled(tabNextAction, screen != null && screen.tabNext);
            SetEnabled(actionWestAction, screen != null && screen.actionWest);
            SetEnabled(actionNorthAction, screen != null && screen.actionNorth);
            SetEnabled(mapCenterAction, screen != null && screen.mapCenter);
            SetEnabled(zoomAction, screen != null && screen.zoom);
            SetEnabled(pauseAction, screen != null && screen.pause);
            _lastNavigate = Vector2.zero;
            _lastZoom = Vector2.zero;
        }

        private void HandleSubmit(InputAction.CallbackContext context)
        {
            Submitted?.Invoke();
            if (!playSubmitSounds)
                return;
            EventSystem es = ResolveEventSystem();
            if (HasButtonFX(es != null ? es.currentSelectedGameObject : null))
                return;
            PlayExclusive(UIKitSoundId.Enter);
        }

        private void HandleCancel(InputAction.CallbackContext context)
        {
            Cancelled?.Invoke();
            if (playCancelSounds)
                PlayExclusive(UIKitSoundId.Exit);
        }

        private void HandleTabPrev(InputAction.CallbackContext context)
        {
            TabPrevious?.Invoke();
            if (playNavigationSounds)
                PlayExclusive(UIKitSoundId.TabSwitch);
        }

        private void HandleTabNext(InputAction.CallbackContext context)
        {
            TabNext?.Invoke();
            if (playNavigationSounds)
                PlayExclusive(UIKitSoundId.TabSwitch);
        }

        private void HandleActionWest(InputAction.CallbackContext context)
        {
            WestAction?.Invoke();
        }

        private void HandleActionNorth(InputAction.CallbackContext context)
        {
            NorthAction?.Invoke();
        }

        private void HandleMapCenter(InputAction.CallbackContext context)
        {
            MapCentered?.Invoke();
        }

        private void HandlePause(InputAction.CallbackContext context)
        {
            PauseRequested?.Invoke();
        }

        private void PlayNavigateSound(GameObject selected)
        {
            if (!playNavigationSounds || HasButtonFX(selected))
                return;
            PlayExclusive(UIKitSoundId.Hover);
        }

        private static bool HasButtonFX(GameObject target)
        {
            return target != null && target.GetComponentInParent<UIKitButtonFX>() != null;
        }

        private void PlayExclusive(UIKitSoundId soundId)
        {
            if (Time.frameCount == _lastSoundFrame && _lastSoundId == soundId)
                return;
            _lastSoundFrame = Time.frameCount;
            _lastSoundId = soundId;
            UIKitAudioManager.PlaySafe(soundId);
        }

        private static GameObject FindFirstSelectable(GameObject root)
        {
            if (root == null)
                return null;
            Selectable[] selectables = root.GetComponentsInChildren<Selectable>(true);
            for (int i = 0; i < selectables.Length; i++)
            {
                if (selectables[i] != null && selectables[i].IsInteractable() && selectables[i].isActiveAndEnabled)
                    return selectables[i].gameObject;
            }
            return null;
        }

        private EventSystem ResolveEventSystem()
        {
            if (eventSystem != null)
                return eventSystem;
            return EventSystem.current;
        }

        private void ResolveActionReferences()
        {
            if (actionAsset == null)
                return;
            if (navigateAction == null) navigateAction = CreateReference(actionAsset.FindAction("UI/Navigate"));
            if (submitAction == null) submitAction = CreateReference(actionAsset.FindAction("UI/Submit"));
            if (cancelAction == null) cancelAction = CreateReference(actionAsset.FindAction("UI/Cancel"));
            if (tabPrevAction == null) tabPrevAction = CreateReference(actionAsset.FindAction("UI/TabPrev"));
            if (tabNextAction == null) tabNextAction = CreateReference(actionAsset.FindAction("UI/TabNext"));
            if (actionWestAction == null) actionWestAction = CreateReference(actionAsset.FindAction("UI/ActionWest"));
            if (actionNorthAction == null) actionNorthAction = CreateReference(actionAsset.FindAction("UI/ActionNorth"));
            if (mapCenterAction == null) mapCenterAction = CreateReference(actionAsset.FindAction("UI/MapCenter"));
            if (zoomAction == null) zoomAction = CreateReference(actionAsset.FindAction("UI/Zoom"));
            if (pauseAction == null) pauseAction = CreateReference(actionAsset.FindAction("UI/Pause"));
        }

        private static InputActionReference CreateReference(InputAction action)
        {
            return action != null ? InputActionReference.Create(action) : null;
        }

        private static bool HasAction(InputActionReference reference)
        {
            return reference != null && reference.action != null;
        }

        private static bool IsEnabled(InputActionReference reference)
        {
            return HasAction(reference) && reference.action.enabled;
        }

        private static void SetEnabled(InputActionReference reference, bool enabled)
        {
            if (!HasAction(reference))
                return;

            if (enabled)
                reference.action.Enable();
            else
                reference.action.Disable();
        }

        private bool HasScreens()
        {
            return screens != null && screens.Length > 0;
        }
    }
}
