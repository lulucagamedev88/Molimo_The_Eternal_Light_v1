using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace MolimoByLulucaGameDev
{
    [DisallowMultipleComponent]
    public class UIKitGamepadRouter : MonoBehaviour
    {
        public static UIKitGamepadRouter Instance { get; private set; }
        public static bool IsRouting => Instance != null && Instance.isActiveAndEnabled;

        public event Action<Vector2> Navigated;
        public event Action Submitted;
        public event Action Cancelled;
        public event Action TabPrevious;
        public event Action TabNext;
        public event Action WestAction;
        public event Action NorthAction;
        public event Action QuickUseRequested;
        public event Action PauseRequested;
        public event Action<string> WindowOpened;
        public event Action<string> WindowClosed;

        [Header("Input Actions")]
        [SerializeField] private InputActionAsset actionAsset;
        [SerializeField] private InputActionReference navigateAction;
        [SerializeField] private InputActionReference submitAction;
        [SerializeField] private InputActionReference cancelAction;
        [SerializeField] private InputActionReference tabPrevAction;
        [SerializeField] private InputActionReference tabNextAction;
        [SerializeField] private InputActionReference actionWestAction;
        [SerializeField] private InputActionReference actionNorthAction;
        [SerializeField] private InputActionReference openPauseAction;
        [SerializeField] private InputActionReference openMapInventoryAction;
        [SerializeField] private InputActionReference quickUseAction;
        [SerializeField] private string uiMapName = "UI";

        [Header("HUD e Janelas")]
        [SerializeField] private GameObject hudRoot;
        [SerializeField] private RectTransform windowParent;
        [SerializeField] private GameObject pauseWindowPrefab;
        [SerializeField] private GameObject worldMapPrefab;
        [SerializeField] private GameObject inventoryPrefab;
        [SerializeField] private GameObject equipmentPrefab;
        [SerializeField] private EventSystem eventSystem;
        [SerializeField] private GameObject defaultHudFocus;

        [Header("Gameplay")]
        [SerializeField] private bool pauseTime = true;
        [SerializeField] private bool suspendGameplay = true;
        [SerializeField] private bool playSounds = true;

        private enum WindowId
        {
            None,
            Pause,
            WorldMap,
            Inventory,
            Equipment
        }

        private sealed class MovementState
        {
            public MonoBehaviour behaviour;
            public IUIKitGamepadMovement movement;
            public bool active;
        }

        private sealed class CombatState
        {
            public MonoBehaviour behaviour;
            public IUIKitGamepadCombat combat;
            public bool allowed;
        }

        private readonly Dictionary<WindowId, GameObject> _windows = new Dictionary<WindowId, GameObject>();
        private readonly Dictionary<WindowId, GameObject> _windowFocus = new Dictionary<WindowId, GameObject>();
        private readonly List<MovementState> _movementStates = new List<MovementState>();
        private readonly List<CombatState> _combatStates = new List<CombatState>();

        private WindowId _currentWindow;
        private GameObject _currentWindowObject;
        private GameObject _hudFocus;
        private InputActionMap _uiMap;
        private InputAction _navigate;
        private InputAction _submit;
        private InputAction _cancel;
        private InputAction _tabPrev;
        private InputAction _tabNext;
        private InputAction _actionWest;
        private InputAction _actionNorth;
        private InputAction _openPause;
        private InputAction _openMapInventory;
        private InputAction _quickUse;
        private Vector2 _lastNavigate;
        private float _previousTimeScale = 1f;
        private bool _timePaused;
        private bool _gameplaySuspended;
        private float _nextGameplayScan;
        private int _lastPauseFrame = -1;
        private int _lastCancelFrame = -1;
        private bool _equipmentModalOpen;
        private GameObject _focusBeforeEquipmentModal;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                enabled = false;
                return;
            }

            Instance = this;
            if (hudRoot == null) hudRoot = gameObject;
            if (windowParent == null) windowParent = GetComponent<RectTransform>();
        }

        private void OnEnable()
        {
            ResolveActions();
            Subscribe();
            if (_uiMap != null) _uiMap.Enable();
        }

        private void Start()
        {
            UIKitSession.EnsureEventSystemActions();
        }

        private void OnDisable()
        {
            Unsubscribe();
            if (_currentWindow != WindowId.None) CloseCurrentWindow(false);
            if (_uiMap != null) _uiMap.Disable();
            if (Instance == this) Instance = null;
        }

        private void Update()
        {
            if (_navigate != null && _navigate.enabled)
            {
                Vector2 value = _navigate.ReadValue<Vector2>();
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

            if (_currentWindow != WindowId.None && _gameplaySuspended && Time.unscaledTime >= _nextGameplayScan)
            {
                ScanAndSuspendGameplay();
                _nextGameplayScan = Time.unscaledTime + 0.5f;
            }
        }

        private void LateUpdate()
        {
            EnsureWindowFocus();
        }

        private void ResolveActions()
        {
            _uiMap = actionAsset != null ? actionAsset.FindActionMap(uiMapName, false) : null;
            _navigate = ResolveAction(navigateAction, "Navigate");
            _submit = ResolveAction(submitAction, "Submit");
            _cancel = ResolveAction(cancelAction, "Cancel");
            _tabPrev = ResolveAction(tabPrevAction, "TabPrev");
            _tabNext = ResolveAction(tabNextAction, "TabNext");
            _actionWest = ResolveAction(actionWestAction, "ActionWest");
            _actionNorth = ResolveAction(actionNorthAction, "ActionNorth");
            _openPause = ResolveAction(openPauseAction, "OpenPause");
            _openMapInventory = ResolveAction(openMapInventoryAction, "OpenMapInventory");
            _quickUse = ResolveAction(quickUseAction, "QuickUse");
        }

        private InputAction ResolveAction(InputActionReference reference, string actionName)
        {
            if (reference != null && reference.action != null) return reference.action;
            return actionAsset != null ? actionAsset.FindAction(uiMapName + "/" + actionName, false) : null;
        }

        private void Subscribe()
        {
            AddPerformed(_submit, HandleSubmit);
            AddPerformed(_cancel, HandleCancel);
            AddPerformed(_tabPrev, HandleTabPrev);
            AddPerformed(_tabNext, HandleTabNext);
            AddPerformed(_actionWest, HandleActionWest);
            AddPerformed(_actionNorth, HandleActionNorth);
            AddPerformed(_openPause, HandleOpenPause);
            AddPerformed(_openMapInventory, HandleOpenMapInventory);
            AddPerformed(_quickUse, HandleQuickUse);
        }

        private void Unsubscribe()
        {
            RemovePerformed(_submit, HandleSubmit);
            RemovePerformed(_cancel, HandleCancel);
            RemovePerformed(_tabPrev, HandleTabPrev);
            RemovePerformed(_tabNext, HandleTabNext);
            RemovePerformed(_actionWest, HandleActionWest);
            RemovePerformed(_actionNorth, HandleActionNorth);
            RemovePerformed(_openPause, HandleOpenPause);
            RemovePerformed(_openMapInventory, HandleOpenMapInventory);
            RemovePerformed(_quickUse, HandleQuickUse);
        }

        private static void AddPerformed(InputAction action, Action<InputAction.CallbackContext> handler)
        {
            if (action == null) return;
            action.performed -= handler;
            action.performed += handler;
        }

        private static void RemovePerformed(InputAction action, Action<InputAction.CallbackContext> handler)
        {
            if (action != null) action.performed -= handler;
        }

        private void HandleSubmit(InputAction.CallbackContext context)
        {
            Submitted?.Invoke();
        }

        private void HandleCancel(InputAction.CallbackContext context)
        {
            if (_currentWindow == WindowId.None) return;
            if (Time.frameCount == _lastPauseFrame) return;
            if (IsEquipmentModalOpen()) return;

            _lastCancelFrame = Time.frameCount;
            Cancelled?.Invoke();
            CloseCurrentWindow();
        }

        private void HandleOpenPause(InputAction.CallbackContext context)
        {
            if (Time.frameCount == _lastCancelFrame) return;
            if (IsKeyboardEscape(context) && _currentWindow != WindowId.None) return;

            _lastPauseFrame = Time.frameCount;
            PauseRequested?.Invoke();
            if (_currentWindow == WindowId.Pause) CloseCurrentWindow();
            else OpenWindow(WindowId.Pause);
        }

        private void HandleOpenMapInventory(InputAction.CallbackContext context)
        {
            if (_currentWindow != WindowId.None) CloseCurrentWindow();
            else OpenWindow(WindowId.WorldMap);
        }

        private void HandleTabPrev(InputAction.CallbackContext context)
        {
            if (!IsTabWindow(_currentWindow)) return;
            WindowId previous;
            switch (_currentWindow)
            {
                case WindowId.WorldMap: previous = WindowId.Equipment; break;
                case WindowId.Inventory: previous = WindowId.WorldMap; break;
                default: previous = WindowId.Inventory; break;
            }
            if (OpenWindow(previous, false, false))
            {
                TabPrevious?.Invoke();
                PlaySound(UIKitSoundId.TabSwitch);
            }
        }

        private void HandleTabNext(InputAction.CallbackContext context)
        {
            if (!IsTabWindow(_currentWindow)) return;
            WindowId next;
            switch (_currentWindow)
            {
                case WindowId.WorldMap: next = WindowId.Inventory; break;
                case WindowId.Inventory: next = WindowId.Equipment; break;
                default: next = WindowId.WorldMap; break;
            }
            if (OpenWindow(next, false, false))
            {
                TabNext?.Invoke();
                PlaySound(UIKitSoundId.TabSwitch);
            }
        }

        private void HandleActionWest(InputAction.CallbackContext context)
        {
            WestAction?.Invoke();
        }

        private void HandleActionNorth(InputAction.CallbackContext context)
        {
            NorthAction?.Invoke();
        }

        private void HandleQuickUse(InputAction.CallbackContext context)
        {
            if (_currentWindow == WindowId.None) QuickUseRequested?.Invoke();
        }

        private static bool IsKeyboardEscape(InputAction.CallbackContext context)
        {
            return context.control != null && context.control.path == "<Keyboard>/escape";
        }

        private static bool IsTabWindow(WindowId window)
        {
            return window == WindowId.WorldMap || window == WindowId.Inventory || window == WindowId.Equipment;
        }

        private bool OpenWindow(WindowId window, bool toggleIfOpen = true, bool playOpenSound = true)
        {
            if (window == WindowId.None) return false;
            if (_currentWindow == window && toggleIfOpen)
            {
                CloseCurrentWindow();
                return true;
            }

            GameObject next = GetOrCreateWindow(window);
            if (next == null) return false;

            if (_currentWindow == WindowId.None)
            {
                CaptureHudFocus();
                SuspendGameplay();
                if (pauseTime)
                {
                    _previousTimeScale = Time.timeScale;
                    Time.timeScale = 0f;
                    _timePaused = true;
                }
            }
            else
            {
                RememberCurrentFocus();
                if (_currentWindowObject != null) _currentWindowObject.SetActive(false);
            }

            _currentWindow = window;
            _currentWindowObject = next;
            _equipmentModalOpen = false;
            _focusBeforeEquipmentModal = null;
            next.SetActive(true);

            RectTransform rect = next.transform as RectTransform;
            if (rect != null) rect.SetAsLastSibling();

            FocusWindow(window, true);
            if (playOpenSound) PlaySound(UIKitSoundId.WindowOpen);
            WindowOpened?.Invoke(window.ToString());
            return true;
        }

        private void CloseCurrentWindow(bool playCloseSound = true)
        {
            if (_currentWindow == WindowId.None) return;

            WindowId closed = _currentWindow;
            RememberCurrentFocus();
            if (_currentWindowObject != null) _currentWindowObject.SetActive(false);
            _currentWindow = WindowId.None;
            _currentWindowObject = null;
            _equipmentModalOpen = false;
            _focusBeforeEquipmentModal = null;

            ResumeGameplay();
            if (_timePaused)
            {
                Time.timeScale = _previousTimeScale;
                _timePaused = false;
            }

            RestoreHudFocus();
            if (playCloseSound) PlaySound(UIKitSoundId.WindowClose);
            WindowClosed?.Invoke(closed.ToString());
        }

        private GameObject GetOrCreateWindow(WindowId window)
        {
            GameObject instance;
            if (_windows.TryGetValue(window, out instance) && instance != null) return instance;

            GameObject prefab = GetPrefab(window);
            if (prefab == null)
            {
                Debug.LogWarning("[UIKitGamepadRouter] Prefab em falta para " + window + ".", this);
                return null;
            }

            Transform parent = windowParent != null ? windowParent : hudRoot != null ? hudRoot.transform : transform;
            instance = Instantiate(prefab, parent, false);
            instance.name = prefab.name;
            instance.SetActive(false);
            _windows[window] = instance;
            return instance;
        }

        private GameObject GetPrefab(WindowId window)
        {
            switch (window)
            {
                case WindowId.Pause: return pauseWindowPrefab;
                case WindowId.WorldMap: return worldMapPrefab;
                case WindowId.Inventory: return inventoryPrefab;
                case WindowId.Equipment: return equipmentPrefab;
                default: return null;
            }
        }

        private void CaptureHudFocus()
        {
            _hudFocus = defaultHudFocus;
            if (_hudFocus == null && hudRoot != null) _hudFocus = FindFirstSelectable(hudRoot);

            EventSystem es = ResolveEventSystem();
            if (_hudFocus == null && es != null && es.currentSelectedGameObject != null &&
                (hudRoot == null || IsUnder(es.currentSelectedGameObject, hudRoot)))
            {
                _hudFocus = es.currentSelectedGameObject;
            }

            if (_hudFocus == null) _hudFocus = hudRoot;
        }

        private void RestoreHudFocus()
        {
            if (_hudFocus != null && _hudFocus.activeInHierarchy) SetFocus(_hudFocus);
            else if (hudRoot != null) SetFocus(hudRoot);
        }

        private void RememberCurrentFocus()
        {
            if (_currentWindow == WindowId.None || _currentWindowObject == null) return;
            EventSystem es = ResolveEventSystem();
            if (es != null && IsUnder(es.currentSelectedGameObject, _currentWindowObject))
                _windowFocus[_currentWindow] = es.currentSelectedGameObject;
        }

        private void FocusWindow(WindowId window, bool restore)
        {
            if (_currentWindowObject == null) return;

            GameObject target = null;
            if (restore) _windowFocus.TryGetValue(window, out target);
            if (!IsFocusable(target)) target = FindFirstSelectable(_currentWindowObject);
            if (target == null) target = _currentWindowObject;
            SetFocus(target);
        }

        private void EnsureWindowFocus()
        {
            if (_currentWindow == WindowId.None || _currentWindowObject == null) return;
            EventSystem es = ResolveEventSystem();
            if (es == null) return;

            if (_currentWindow == WindowId.Equipment)
            {
                UIKitEquipmentController equipment = _currentWindowObject.GetComponent<UIKitEquipmentController>();
                bool modalOpen = equipment != null && equipment.letterModal != null && equipment.letterModal.IsOpen;
                if (modalOpen)
                {
                    if (!_equipmentModalOpen)
                    {
                        _equipmentModalOpen = true;
                        _focusBeforeEquipmentModal = es.currentSelectedGameObject;
                    }

                    GameObject modalFocus = FindFirstSelectable(equipment.letterModal.gameObject);
                    if (modalFocus != null && !IsUnder(es.currentSelectedGameObject, equipment.letterModal.gameObject))
                        SetFocus(modalFocus);
                    return;
                }

                if (_equipmentModalOpen)
                {
                    _equipmentModalOpen = false;
                    GameObject restore = _focusBeforeEquipmentModal;
                    _focusBeforeEquipmentModal = null;
                    if (IsFocusable(restore))
                    {
                        SetFocus(restore);
                        return;
                    }

                    FocusWindow(_currentWindow, true);
                    return;
                }
            }

            if (es.currentSelectedGameObject == null || !es.currentSelectedGameObject.activeInHierarchy ||
                !IsFocusable(es.currentSelectedGameObject) || !IsUnder(es.currentSelectedGameObject, _currentWindowObject))
                FocusWindow(_currentWindow, true);
        }

        private bool IsEquipmentModalOpen()
        {
            if (_currentWindow != WindowId.Equipment || _currentWindowObject == null) return false;
            UIKitEquipmentController equipment = _currentWindowObject.GetComponent<UIKitEquipmentController>();
            return equipment != null && equipment.letterModal != null && equipment.letterModal.IsOpen;
        }

        private void SetFocus(GameObject target)
        {
            EventSystem es = ResolveEventSystem();
            if (es != null && target != null) es.SetSelectedGameObject(target);
        }

        private EventSystem ResolveEventSystem()
        {
            if (eventSystem != null) return eventSystem;
            eventSystem = EventSystem.current;
            if (eventSystem == null) eventSystem = FindAnyObjectByType<EventSystem>(FindObjectsInactive.Exclude);
            return eventSystem;
        }

        private static GameObject FindFirstSelectable(GameObject root)
        {
            if (root == null) return null;
            Selectable[] selectables = root.GetComponentsInChildren<Selectable>(true);
            for (int i = 0; i < selectables.Length; i++)
            {
                Selectable selectable = selectables[i];
                if (selectable != null && selectable.gameObject.activeInHierarchy &&
                    selectable.isActiveAndEnabled && selectable.IsInteractable())
                    return selectable.gameObject;
            }
            return null;
        }

        private static bool IsFocusable(GameObject target)
        {
            if (target == null || !target.activeInHierarchy) return false;
            Selectable selectable = target.GetComponent<Selectable>();
            return selectable == null || (selectable.isActiveAndEnabled && selectable.IsInteractable());
        }

        private static bool IsUnder(GameObject candidate, GameObject root)
        {
            if (candidate == null || root == null) return false;
            Transform current = candidate.transform;
            while (current != null)
            {
                if (current.gameObject == root) return true;
                current = current.parent;
            }
            return false;
        }

        private void SuspendGameplay()
        {
            if (!suspendGameplay || _gameplaySuspended) return;
            _gameplaySuspended = true;
            ScanAndSuspendGameplay();
        }

        private void ScanAndSuspendGameplay()
        {
            if (!suspendGameplay || !_gameplaySuspended) return;

            MonoBehaviour[] behaviours = FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None);
            for (int i = 0; i < behaviours.Length; i++)
            {
                MonoBehaviour behaviour = behaviours[i];
                if (behaviour == null) continue;

                IUIKitGamepadMovement movement = behaviour as IUIKitGamepadMovement;
                if (movement != null && !ContainsMovement(behaviour))
                {
                    _movementStates.Add(new MovementState
                    {
                        behaviour = behaviour,
                        movement = movement,
                        active = movement.IsActive
                    });
                    movement.SetActive(false);
                }

                IUIKitGamepadCombat combat = behaviour as IUIKitGamepadCombat;
                if (combat != null && !ContainsCombat(behaviour))
                {
                    _combatStates.Add(new CombatState
                    {
                        behaviour = behaviour,
                        combat = combat,
                        allowed = combat.CombatAllowed
                    });
                    combat.SetCombatAllowed(false);
                }
            }
        }

        private void ResumeGameplay()
        {
            if (!_gameplaySuspended) return;

            for (int i = 0; i < _movementStates.Count; i++)
            {
                MovementState state = _movementStates[i];
                if (state.behaviour != null) state.movement.SetActive(state.active);
            }

            for (int i = 0; i < _combatStates.Count; i++)
            {
                CombatState state = _combatStates[i];
                if (state.behaviour != null) state.combat.SetCombatAllowed(state.allowed);
            }

            _movementStates.Clear();
            _combatStates.Clear();
            _gameplaySuspended = false;
        }

        private bool ContainsMovement(MonoBehaviour behaviour)
        {
            for (int i = 0; i < _movementStates.Count; i++)
                if (_movementStates[i].behaviour == behaviour) return true;
            return false;
        }

        private bool ContainsCombat(MonoBehaviour behaviour)
        {
            for (int i = 0; i < _combatStates.Count; i++)
                if (_combatStates[i].behaviour == behaviour) return true;
            return false;
        }

        private void PlaySound(UIKitSoundId soundId)
        {
            if (playSounds) UIKitAudioManager.PlaySafe(soundId);
        }
    }
}
