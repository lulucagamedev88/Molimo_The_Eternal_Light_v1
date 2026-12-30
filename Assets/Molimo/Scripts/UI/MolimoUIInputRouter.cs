using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace MolimoByLulucaGameDev
{
    [DisallowMultipleComponent]
    public sealed class MolimoUIInputRouter : MonoBehaviour
    {
        private const string PlayerMapName = "Player";
        private const string UiMapName = "UI";

        [SerializeField] private InputActionAsset actionsAsset;
        [SerializeField] private EventSystem eventSystem;
        [SerializeField] private InputSystemUIInputModule uiInputModule;

        public event Action OnPauseRequested;
        public event Action OnMapRequested;
        public event Action OnPrevTab;
        public event Action OnNextTab;
        public event Action OnSecondaryAction;
        public event Action OnDetailsOrFilter;
        public event Action<Vector2> OnMapPanZoom;

        public bool HasOpenModals => _modalStack.Count > 0;
        public bool IsPlayerInputBlocked => _playerInputBlocked;
        public bool IsPauseOpen => HasTopModal(ModalKind.Pause);
        public bool IsMapOpen => HasTopModal(ModalKind.Map);

        private readonly List<ModalEntry> _modalStack = new List<ModalEntry>();
        private readonly List<PlayerMapState> _playerMapStates = new List<PlayerMapState>();
        private readonly List<InputActionReference> _dynamicReferences = new List<InputActionReference>();
        private readonly List<InputAction> _enabledActions = new List<InputAction>();

        private InputSystem_Actions _ownedActions;
        private InputActionAsset _runtimeActionsAsset;
        private InputActionMap _playerMap;
        private InputActionMap _uiMap;
        private InputAction _pauseAction;
        private InputAction _mapAction;
        private InputAction _cancelAction;
        private InputAction _secondaryAction;
        private InputAction _detailsOrFilterAction;
        private InputAction _prevTabAction;
        private InputAction _nextTabAction;
        private InputAction _mapPanZoomAction;
        private InputActionReference _cancelReference;
        private ModuleState _originalModuleState;
        private bool _playerInputBlocked;
        private bool _pauseRequested;
        private bool _mapRequested;
        private bool _cancelRequested;
        private bool _subscribed;

        private enum ModalKind
        {
            Generic,
            Pause,
            Map
        }

        private sealed class ModalEntry
        {
            public GameObject Root;
            public GameObject InitialFocus;
            public GameObject PreviousFocus;
            public ModalKind Kind;
        }

        private sealed class PlayerMapState
        {
            public PlayerMapState(InputActionMap map)
            {
                Map = map;
                ActionStates = new Dictionary<InputAction, bool>();
            }

            public InputActionMap Map;
            public bool WasEnabled;
            public Dictionary<InputAction, bool> ActionStates;
        }

        private sealed class ModuleState
        {
            public InputSystemUIInputModule Module;
            public InputActionAsset ActionsAsset;
            public InputActionReference Move;
            public InputActionReference Submit;
            public InputActionReference Cancel;
            public InputActionReference Point;
            public InputActionReference LeftClick;
            public InputActionReference MiddleClick;
            public InputActionReference RightClick;
            public InputActionReference ScrollWheel;
            public InputActionReference TrackedDevicePosition;
            public InputActionReference TrackedDeviceOrientation;

            public static ModuleState Capture(InputSystemUIInputModule module)
            {
                return new ModuleState
                {
                    Module = module,
                    ActionsAsset = module.actionsAsset,
                    Move = module.move,
                    Submit = module.submit,
                    Cancel = module.cancel,
                    Point = module.point,
                    LeftClick = module.leftClick,
                    MiddleClick = module.middleClick,
                    RightClick = module.rightClick,
                    ScrollWheel = module.scrollWheel,
                    TrackedDevicePosition = module.trackedDevicePosition,
                    TrackedDeviceOrientation = module.trackedDeviceOrientation
                };
            }

            public void Restore()
            {
                if (Module == null) return;
                Module.actionsAsset = ActionsAsset;
                Module.move = Move;
                Module.submit = Submit;
                Module.cancel = Cancel;
                Module.point = Point;
                Module.leftClick = LeftClick;
                Module.middleClick = MiddleClick;
                Module.rightClick = RightClick;
                Module.scrollWheel = ScrollWheel;
                Module.trackedDevicePosition = TrackedDevicePosition;
                Module.trackedDeviceOrientation = TrackedDeviceOrientation;
            }
        }

        private void OnEnable()
        {
            EnsureActions();
            Subscribe();
            if (_uiMap != null) _uiMap.Enable();
            ConfigureEventSystem();
        }

        private void Start()
        {
            ConfigureEventSystem();
        }

        private void OnDisable()
        {
            Unsubscribe();
            _pauseRequested = false;
            _mapRequested = false;
            _cancelRequested = false;
            if (_uiMap != null) _uiMap.Disable();
            CloseAllModals();
            if (_playerInputBlocked) RestorePlayerInput();
            RestoreModuleState();
            ReleaseDynamicReferences();
        }

        private void OnDestroy()
        {
            RestoreModuleState();
            ReleaseDynamicReferences();
            if (_ownedActions == null) return;
            _ownedActions.Disable();
            _ownedActions.Dispose();
            _ownedActions = null;
        }

        private void LateUpdate()
        {
            if (!EnsureActions()) return;
            ConfigureEventSystem();
            ProcessQueuedInput();
            KeepPlayerInputDisabled();
            EnsureTopFocus();
        }

        public void PushModal(GameObject modalRoot, GameObject initialFocus = null)
        {
            PushModal(modalRoot, initialFocus, ModalKind.Generic);
        }

        public void PushPause(GameObject modalRoot = null, GameObject initialFocus = null)
        {
            PushModal(modalRoot, initialFocus, ModalKind.Pause);
        }

        public void PushMap(GameObject modalRoot = null, GameObject initialFocus = null)
        {
            PushModal(modalRoot, initialFocus, ModalKind.Map);
        }

        public bool CloseTopModal()
        {
            if (_modalStack.Count == 0) return false;

            int lastIndex = _modalStack.Count - 1;
            ModalEntry entry = _modalStack[lastIndex];
            _modalStack.RemoveAt(lastIndex);

            if (entry.Root != null) entry.Root.SetActive(false);

            if (_modalStack.Count == 0)
            {
                RestorePlayerInput();
                RestoreGameplayFocus(entry.PreviousFocus);
                SetModuleCancelEnabled(true);
            }
            else
            {
                RestoreFocus(entry.PreviousFocus);
            }

            return true;
        }

        public void CloseAllModals()
        {
            while (_modalStack.Count > 0) CloseTopModal();
        }

        private void PushModal(GameObject modalRoot, GameObject initialFocus, ModalKind kind)
        {
            ResolveEventSystem();
            ModalEntry entry = new ModalEntry
            {
                Root = modalRoot,
                InitialFocus = initialFocus,
                PreviousFocus = eventSystem != null ? eventSystem.currentSelectedGameObject : null,
                Kind = kind
            };

            _modalStack.Add(entry);
            if (_modalStack.Count == 1) SetModuleCancelEnabled(false);

            if (modalRoot != null && !modalRoot.activeSelf) modalRoot.SetActive(true);

            if (eventSystem != null)
            {
                GameObject focus = modalRoot != null || initialFocus != null
                    ? ResolveInitialFocus(modalRoot, initialFocus)
                    : null;
                eventSystem.SetSelectedGameObject(focus);
            }

            BlockPlayerInput();
        }

        private bool EnsureActions()
        {
            if (_runtimeActionsAsset != null && _uiMap != null) return true;

            if (actionsAsset != null)
            {
                _runtimeActionsAsset = actionsAsset;
            }
            else
            {
                if (_ownedActions == null) _ownedActions = new InputSystem_Actions();
                _runtimeActionsAsset = _ownedActions.asset;
            }

            _playerMap = _runtimeActionsAsset.FindActionMap(PlayerMapName, false);
            _uiMap = _runtimeActionsAsset.FindActionMap(UiMapName, true);
            _pauseAction = _uiMap.FindAction("Pause", true);
            _mapAction = _uiMap.FindAction("Map", true);
            _cancelAction = _uiMap.FindAction("Cancel", true);
            _secondaryAction = _uiMap.FindAction("SecondaryAction", true);
            _detailsOrFilterAction = _uiMap.FindAction("DetailsOrFilter", true);
            _prevTabAction = _uiMap.FindAction("PrevTab", true);
            _nextTabAction = _uiMap.FindAction("NextTab", true);
            _mapPanZoomAction = _uiMap.FindAction("MapPanZoom", true);
            return true;
        }

        private void Subscribe()
        {
            if (_subscribed) return;
            _pauseAction.performed += OnPausePerformed;
            _mapAction.performed += OnMapPerformed;
            _cancelAction.performed += OnCancelPerformed;
            _secondaryAction.performed += OnSecondaryActionPerformed;
            _detailsOrFilterAction.performed += OnDetailsOrFilterPerformed;
            _prevTabAction.performed += OnPrevTabPerformed;
            _nextTabAction.performed += OnNextTabPerformed;
            _mapPanZoomAction.performed += OnMapPanZoomPerformed;
            _mapPanZoomAction.canceled += OnMapPanZoomCanceled;
            _subscribed = true;
        }

        private void Unsubscribe()
        {
            if (!_subscribed) return;
            _pauseAction.performed -= OnPausePerformed;
            _mapAction.performed -= OnMapPerformed;
            _cancelAction.performed -= OnCancelPerformed;
            _secondaryAction.performed -= OnSecondaryActionPerformed;
            _detailsOrFilterAction.performed -= OnDetailsOrFilterPerformed;
            _prevTabAction.performed -= OnPrevTabPerformed;
            _nextTabAction.performed -= OnNextTabPerformed;
            _mapPanZoomAction.performed -= OnMapPanZoomPerformed;
            _mapPanZoomAction.canceled -= OnMapPanZoomCanceled;
            _subscribed = false;
        }

        private void ConfigureEventSystem()
        {
            ResolveEventSystem();
            if (eventSystem == null) return;
            if (uiInputModule != null && uiInputModule.GetComponent<EventSystem>() != eventSystem) uiInputModule = null;

            if (uiInputModule == null) uiInputModule = eventSystem.GetComponent<InputSystemUIInputModule>();
            if (uiInputModule == null) uiInputModule = eventSystem.gameObject.AddComponent<InputSystemUIInputModule>();
            if (_originalModuleState == null || _originalModuleState.Module != uiInputModule)
            {
                RestoreModuleState();
                ReleaseDynamicReferences();
                _originalModuleState = ModuleState.Capture(uiInputModule);

                uiInputModule.actionsAsset = _runtimeActionsAsset;
                uiInputModule.move = CreateReference(FindUiAction("Navigate"));
                uiInputModule.submit = CreateReference(FindUiAction("Submit"));
                _cancelReference = CreateReference(_cancelAction);
                uiInputModule.cancel = _modalStack.Count == 0 ? _cancelReference : null;
                uiInputModule.point = CreateReference(FindUiAction("Point"));
                uiInputModule.leftClick = CreateReference(FindUiAction("Click"));
                uiInputModule.rightClick = CreateReference(FindUiAction("RightClick"));
                uiInputModule.middleClick = CreateReference(FindUiAction("MiddleClick"));
                uiInputModule.scrollWheel = CreateReference(FindUiAction("ScrollWheel"));
                uiInputModule.trackedDevicePosition = CreateReference(FindUiAction("TrackedDevicePosition"));
                uiInputModule.trackedDeviceOrientation = CreateReference(FindUiAction("TrackedDeviceOrientation"));
            }
        }

        private void ResolveEventSystem()
        {
            if (eventSystem != null && eventSystem.gameObject.activeInHierarchy) return;
            if (uiInputModule != null)
            {
                EventSystem moduleEventSystem = uiInputModule.GetComponent<EventSystem>();
                if (moduleEventSystem != null && moduleEventSystem.gameObject.activeInHierarchy)
                {
                    eventSystem = moduleEventSystem;
                    return;
                }
            }
            if (EventSystem.current != null && EventSystem.current.gameObject.activeInHierarchy)
            {
                eventSystem = EventSystem.current;
                return;
            }

            EventSystem fallback = null;
            EventSystem[] systems = FindObjectsByType<EventSystem>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (EventSystem system in systems)
            {
                if (!system.gameObject.activeInHierarchy)
                {
                    if (fallback == null) fallback = system;
                    continue;
                }
                eventSystem = system;
                return;
            }
            if (fallback != null) eventSystem = fallback;
        }

        private InputAction FindUiAction(string actionName)
        {
            return _uiMap != null ? _uiMap.FindAction(actionName, false) : null;
        }

        private InputActionReference CreateReference(InputAction action)
        {
            if (action == null) return null;
            InputActionReference reference = InputActionReference.Create(action);
            _dynamicReferences.Add(reference);
            return reference;
        }

        private void SetModuleCancelEnabled(bool enabled)
        {
            if (uiInputModule != null) uiInputModule.cancel = enabled ? _cancelReference : null;
        }

        private void RestoreModuleState()
        {
            if (_originalModuleState == null) return;
            _originalModuleState.Restore();
            _originalModuleState = null;
        }

        private void ReleaseDynamicReferences()
        {
            foreach (InputActionReference reference in _dynamicReferences)
            {
                if (reference != null) Destroy(reference);
            }
            _dynamicReferences.Clear();
            _cancelReference = null;
        }

        private void OnPausePerformed(InputAction.CallbackContext context)
        {
            _pauseRequested = true;
        }

        private void OnMapPerformed(InputAction.CallbackContext context)
        {
            _mapRequested = true;
        }

        private void OnCancelPerformed(InputAction.CallbackContext context)
        {
            _cancelRequested = true;
        }

        private void OnSecondaryActionPerformed(InputAction.CallbackContext context)
        {
            OnSecondaryAction?.Invoke();
        }

        private void OnDetailsOrFilterPerformed(InputAction.CallbackContext context)
        {
            OnDetailsOrFilter?.Invoke();
        }

        private void OnPrevTabPerformed(InputAction.CallbackContext context)
        {
            OnPrevTab?.Invoke();
        }

        private void OnNextTabPerformed(InputAction.CallbackContext context)
        {
            OnNextTab?.Invoke();
        }

        private void OnMapPanZoomPerformed(InputAction.CallbackContext context)
        {
            OnMapPanZoom?.Invoke(context.ReadValue<Vector2>());
        }

        private void OnMapPanZoomCanceled(InputAction.CallbackContext context)
        {
            OnMapPanZoom?.Invoke(Vector2.zero);
        }

        private void ProcessQueuedInput()
        {
            bool hadModals = _modalStack.Count > 0;
            bool cancel = _cancelRequested;
            bool pause = _pauseRequested;
            bool map = _mapRequested;
            _pauseRequested = false;
            _mapRequested = false;
            _cancelRequested = false;

            if (cancel && hadModals)
            {
                CloseTopModal();
                return;
            }
            if (pause) RequestPause();
            if (map) RequestMap();
        }

        private void RequestPause()
        {
            if (HasTopModal(ModalKind.Pause))
            {
                CloseTopModal();
                return;
            }

            if (OnPauseRequested == null)
            {
                PushPause();
                return;
            }
            OnPauseRequested.Invoke();
        }

        private void RequestMap()
        {
            if (HasTopModal(ModalKind.Map))
            {
                CloseTopModal();
                return;
            }

            if (OnMapRequested == null)
            {
                PushMap();
                return;
            }
            OnMapRequested.Invoke();
        }

        private bool HasTopModal(ModalKind kind)
        {
            return _modalStack.Count > 0 && _modalStack[_modalStack.Count - 1].Kind == kind;
        }

        private void BlockPlayerInput()
        {
            if (_playerInputBlocked) return;
            _playerInputBlocked = true;

            HashSet<InputActionMap> maps = new HashSet<InputActionMap>();
            if (_playerMap != null) maps.Add(_playerMap);
            _enabledActions.Clear();
            InputSystem.ListEnabledActions(_enabledActions);
            foreach (InputAction action in _enabledActions)
            {
                InputActionMap map = action.actionMap;
                if (map != null && map.name == PlayerMapName) maps.Add(map);
            }

            foreach (InputActionMap map in maps)
            {
                PlayerMapState state = new PlayerMapState(map);
                state.WasEnabled = map.enabled;
                foreach (InputAction action in map.actions) state.ActionStates[action] = action.enabled;
                _playerMapStates.Add(state);
                map.Disable();
            }
        }

        private void KeepPlayerInputDisabled()
        {
            if (!_playerInputBlocked) return;
            _enabledActions.Clear();
            InputSystem.ListEnabledActions(_enabledActions);
            foreach (InputAction action in _enabledActions)
            {
                if (action.actionMap != null && action.actionMap.name == PlayerMapName) action.Disable();
            }
        }

        private void RestorePlayerInput()
        {
            if (!_playerInputBlocked) return;

            foreach (PlayerMapState state in _playerMapStates)
            {
                if (!state.WasEnabled)
                {
                    state.Map.Disable();
                    continue;
                }

                state.Map.Enable();
                foreach (InputAction action in state.Map.actions)
                {
                    bool wasEnabled;
                    if (!state.ActionStates.TryGetValue(action, out wasEnabled) || !wasEnabled) action.Disable();
                }
            }

            _playerMapStates.Clear();
            _playerInputBlocked = false;
        }

        private void EnsureTopFocus()
        {
            if (_modalStack.Count == 0 || eventSystem == null) return;
            ModalEntry top = _modalStack[_modalStack.Count - 1];
            if (top.Root == null)
            {
                if (eventSystem.currentSelectedGameObject != null) eventSystem.SetSelectedGameObject(null);
                return;
            }

            GameObject current = eventSystem.currentSelectedGameObject;
            if (IsUsable(current) && IsDescendantOf(current, top.Root)) return;
            eventSystem.SetSelectedGameObject(ResolveInitialFocus(top.Root, top.InitialFocus));
        }

        private void RestoreFocus(GameObject previousFocus)
        {
            if (eventSystem == null) return;
            if (_modalStack.Count == 0)
            {
                eventSystem.SetSelectedGameObject(IsUsable(previousFocus) ? previousFocus : null);
                return;
            }
            if (IsUsable(previousFocus)) eventSystem.SetSelectedGameObject(previousFocus);
            else EnsureTopFocus();
        }

        private void RestoreGameplayFocus(GameObject previousFocus)
        {
            if (eventSystem != null) eventSystem.SetSelectedGameObject(IsUsable(previousFocus) ? previousFocus : null);
        }

        private static GameObject ResolveInitialFocus(GameObject root, GameObject preferredFocus)
        {
            if (IsUsable(preferredFocus)) return preferredFocus;
            if (root == null || !root.activeInHierarchy) return null;

            Selectable[] selectables = root.GetComponentsInChildren<Selectable>(true);
            foreach (Selectable selectable in selectables)
            {
                if (selectable.IsActive() && selectable.IsInteractable()) return selectable.gameObject;
            }
            return root;
        }

        private static bool IsUsable(GameObject target)
        {
            return target != null && target.activeInHierarchy;
        }

        private static bool IsDescendantOf(GameObject target, GameObject root)
        {
            return target == root || target.transform.IsChildOf(root.transform);
        }
    }
}
