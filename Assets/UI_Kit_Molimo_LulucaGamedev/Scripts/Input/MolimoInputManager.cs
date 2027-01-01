using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;

namespace MolimoByLulucaGameDev
{
    /// <summary>
    /// Gestor centralizado híbrido (Gamepad + Keyboard + Mouse) para MOLIMO — A Luz Eterna.
    /// Inicializa Molimo_InputActions sem bloquear nenhum dispositivo suportado,
    /// alterna Action Maps consoante o estado ativo e deteta automaticamente o dispositivo em uso.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(MolimoInputStateManager))]
    [RequireComponent(typeof(MolimoGamepadHandler))]
    public class MolimoInputManager : MonoBehaviour
    {
        public static MolimoInputManager Instance { get; private set; }

        [Header("Ativos Centrais de Input (Obrigatório)")]
        [SerializeField] private InputActionAsset inputActionsAsset;
        [SerializeField] private MolimoInputSettings inputSettings;

        [Header("Submódulos Centrais")]
        [SerializeField] private MolimoInputStateManager stateManager;
        [SerializeField] private MolimoGamepadHandler gamepadHandler;
        [SerializeField] private MolimoUIInputController uiInputController;

        [Header("Sincronização Automática com Scenes")]
        [SerializeField] private bool syncStateOnSceneLoaded = true;

        private InputActionAsset _runtimeActions;
        private InputActionMap _gameplayMap;
        private InputActionMap _uiMap;
        private InputActionMap _dialogueMap;
        private InputActionMap _registrationMap;

        // Gameplay Actions
        private InputAction _gpMove;
        private InputAction _gpLook;
        private InputAction _gpPrimaryAttack;
        private InputAction _gpSecondaryAttack;
        private InputAction _gpDodge;
        private InputAction _gpSpecialAbility;
        private InputAction _gpShieldDefense;
        private InputAction _gpCompanionAction;
        private InputAction _gpAimGuardModifier;
        private InputAction _gpHeavyAttack;
        private InputAction _gpQuickNavigation;
        private InputAction _gpPause;
        private InputAction _gpOpenMap;
        private InputAction _gpOpenInventory;
        private InputAction _gpOpenEquipment;

        // UI Actions
        private InputAction _uiNavigate;
        private InputAction _uiSubmit;
        private InputAction _uiCancel;
        private InputAction _uiPause;
        private InputAction _uiPreviousTab;
        private InputAction _uiNextTab;
        private InputAction _uiScroll;
        private InputAction _uiScrollWheel;
        private InputAction _uiSecondaryAction;
        private InputAction _uiTertiaryAction;

        // Dialogue Actions
        private InputAction _dlgAdvance;
        private InputAction _dlgSkipOrBack;
        private InputAction _dlgNavigateChoices;
        private InputAction _dlgPause;

        // PlayerRegistration Actions
        private InputAction _regNavigate;
        private InputAction _regSelectKey;
        private InputAction _regBackspaceOrBack;
        private InputAction _regSpace;
        private InputAction _regClear;
        private InputAction _regConfirmRegistration;
        private InputAction _regPreviousSection;

        private bool _isInitialized;
        private bool _isSubscribed;
        private int _blockInputsUntilFrame = -1;
        // Troca de map/rebinding do módulo de UI adiada 1 frame (ver Update).
        private bool _hasPendingMapApply;
        private MolimoInputState _pendingMapState;
        private int _pendingMapRequestFrame = -1;
        private MolimoActiveInputMode _activeInputMode = MolimoActiveInputMode.Gamepad;

        public InputActionAsset SourceActionsAsset => inputActionsAsset;
        public InputActionAsset RuntimeActionsAsset => _runtimeActions;
        public MolimoInputSettings Settings => inputSettings;
        public MolimoInputStateManager StateManager => stateManager;
        public MolimoGamepadHandler GamepadHandler => gamepadHandler;
        public MolimoUIInputController UIInputController => uiInputController;
        public MolimoInputState CurrentState => stateManager != null ? stateManager.CurrentState : MolimoInputState.MainMenu;
        public MolimoActiveInputMode ActiveInputMode => _activeInputMode;

        public InputActionMap GameplayMap => _gameplayMap;
        public InputActionMap UIMap => _uiMap;
        public InputActionMap DialogueMap => _dialogueMap;
        public InputActionMap PlayerRegistrationMap => _registrationMap;

        public Vector2 GameplayMoveRaw => IsGameplayActive() && _gpMove != null ? _gpMove.ReadValue<Vector2>() : Vector2.zero;
        public Vector2 GameplayLookRaw => IsGameplayActive() && _gpLook != null ? _gpLook.ReadValue<Vector2>() : Vector2.zero;
        public float GameplayAimGuardValue => IsGameplayActive() && _gpAimGuardModifier != null ? _gpAimGuardModifier.ReadValue<float>() : 0f;
        public bool IsShieldDefenseHeld => IsGameplayActive() && _gpShieldDefense != null && _gpShieldDefense.IsPressed();
        public Vector2 UINavigateInput => IsUIOrModalActive() && _uiNavigate != null ? _uiNavigate.ReadValue<Vector2>() : Vector2.zero;
        public Vector2 UIScrollInput => IsUIOrModalActive() && _uiScroll != null ? _uiScroll.ReadValue<Vector2>() : Vector2.zero;
        public Vector2 UIScrollWheelInput => IsUIOrModalActive() && _uiScrollWheel != null ? _uiScrollWheel.ReadValue<Vector2>() : Vector2.zero;
        public Vector2 DialogueNavigateInput => CurrentState == MolimoInputState.Dialogue && _dlgNavigateChoices != null ? _dlgNavigateChoices.ReadValue<Vector2>() : Vector2.zero;
        public Vector2 RegistrationNavigateInput => CurrentState == MolimoInputState.PlayerRegistration && _regNavigate != null ? _regNavigate.ReadValue<Vector2>() : Vector2.zero;

        public event Action<MolimoActiveInputMode> OnActiveInputModeChanged;

        // Gameplay Events
        public event Action OnPrimaryAttackPressed;
        public event Action OnSecondaryAttackPressed;
        public event Action OnDodgePressed;
        public event Action OnSpecialAbilityPressed;
        public event Action<bool> OnShieldDefenseChanged;
        public event Action OnCompanionActionPressed;
        public event Action OnHeavyAttackPressed;
        public event Action<Vector2> OnGameplayQuickNavPressed;
        public event Action OnGameplayPausePressed;
        public event Action OnGameplayMapPressed;
        public event Action OnGameplayInventoryPressed;
        public event Action OnGameplayEquipmentPressed;

        // UI Events
        public event Action OnUISubmitPressed;
        public event Action OnUICancelPressed;
        public event Action OnUIPausePressed;
        public event Action OnUIPreviousTabPressed;
        public event Action OnUINextTabPressed;
        public event Action OnUISecondaryActionPressed;
        public event Action OnUITertiaryActionPressed;

        // Dialogue Events
        public event Action OnDialogueAdvancePressed;
        public event Action OnDialogueSkipOrBackPressed;
        public event Action OnDialoguePausePressed;

        // PlayerRegistration Events
        public event Action OnRegistrationSelectKeyPressed;
        public event Action OnRegistrationBackspaceOrBackPressed;
        public event Action OnRegistrationSpacePressed;
        public event Action OnRegistrationClearPressed;
        public event Action OnRegistrationConfirmPressed;
        public event Action OnRegistrationPreviousSectionPressed;

        public static MolimoInputManager EnsureExists()
        {
            if (Instance != null) return Instance;

            MolimoInputManager existing = FindAnyObjectByType<MolimoInputManager>();
            if (existing != null)
            {
                Instance = existing;
                return existing;
            }

            GameObject go = new GameObject("Molimo_InputManager");
            return go.AddComponent<MolimoInputManager>();
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);

            if (stateManager == null) stateManager = GetComponent<MolimoInputStateManager>();
            if (gamepadHandler == null) gamepadHandler = GetComponent<MolimoGamepadHandler>();
            if (uiInputController == null) uiInputController = GetComponent<MolimoUIInputController>();

            if (inputSettings == null)
            {
                inputSettings = ScriptableObject.CreateInstance<MolimoInputSettings>();
            }

            if (gamepadHandler != null)
            {
                gamepadHandler.SetSettings(inputSettings);
                _activeInputMode = gamepadHandler.HasConnectedGamepad
                    ? MolimoActiveInputMode.Gamepad
                    : MolimoActiveInputMode.Keyboard;
            }

            InitializeInputActions();
        }

        private void OnEnable()
        {
            if (stateManager != null)
            {
                stateManager.OnInputStateChanged -= HandleStateChanged;
                stateManager.OnInputStateChanged += HandleStateChanged;
            }

            if (syncStateOnSceneLoaded)
            {
                SceneManager.sceneLoaded -= HandleSceneLoaded;
                SceneManager.sceneLoaded += HandleSceneLoaded;
            }

            InputSystem.onEvent += HandleInputSystemEvent;

            SubscribeActionCallbacks();
            ApplyActiveActionMap(CurrentState);
        }

        private void OnDisable()
        {
            InputSystem.onEvent -= HandleInputSystemEvent;
            UnsubscribeActionCallbacks();

            if (stateManager != null)
            {
                stateManager.OnInputStateChanged -= HandleStateChanged;
            }

            SceneManager.sceneLoaded -= HandleSceneLoaded;
            _hasPendingMapApply = false;
            DisableAllActionMaps();
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }

            if (_runtimeActions != null)
            {
                Destroy(_runtimeActions);
                _runtimeActions = null;
            }
        }

        public void SetState(MolimoInputState nextState)
        {
            if (stateManager == null) return;
            _blockInputsUntilFrame = Time.frameCount;
            stateManager.SetState(nextState, guardThisFrame: true);
        }

        public void ConsumeInputsForCurrentFrame()
        {
            _blockInputsUntilFrame = Time.frameCount;
        }

        public void TriggerRumble(float lowFrequency, float highFrequency, float durationSeconds)
        {
            if (_activeInputMode != MolimoActiveInputMode.Gamepad) return;
            gamepadHandler?.TriggerVibration(lowFrequency, highFrequency, durationSeconds);
        }

        public void StopRumble()
        {
            gamepadHandler?.StopVibration();
        }

        public bool IsGameplayActive()
        {
            return CurrentState == MolimoInputState.Gameplay && !IsInputBlocked();
        }

        public bool IsUIOrModalActive()
        {
            return MolimoInputStateManager.IsUIState(CurrentState);
        }

        public void InitializeInputActions()
        {
            if (_isInitialized) return;

            if (inputActionsAsset == null)
            {
                Debug.LogError("[Molimo Input] Molimo_InputActions.inputactions não atribuído em MolimoInputManager.");
                return;
            }

            _runtimeActions = Instantiate(inputActionsAsset);
            _runtimeActions.name = $"{inputActionsAsset.name}_Runtime";
            // Permite Gamepad, Teclado e Rato simultaneamente sem bloqueios
            _runtimeActions.bindingMask = null;

            _gameplayMap = _runtimeActions.FindActionMap(MolimoInputStateManager.MapGameplay, throwIfNotFound: false);
            _uiMap = _runtimeActions.FindActionMap(MolimoInputStateManager.MapUI, throwIfNotFound: false);
            _dialogueMap = _runtimeActions.FindActionMap(MolimoInputStateManager.MapDialogue, throwIfNotFound: false);
            _registrationMap = _runtimeActions.FindActionMap(MolimoInputStateManager.MapPlayerRegistration, throwIfNotFound: false);

            CacheTypedActions();
            _isInitialized = true;
        }

        private void HandleInputSystemEvent(InputEventPtr eventPtr, InputDevice device)
        {
            if (device == null) return;
            if (!eventPtr.IsA<StateEvent>() && !eventPtr.IsA<DeltaStateEvent>()) return;

            if (device is Gamepad pad)
            {
                if (!HasMeaningfulGamepadActivity(pad)) return;
                SetActiveInputMode(MolimoActiveInputMode.Gamepad);
            }
            else if (device is Keyboard kb)
            {
                if (!kb.anyKey.isPressed && !kb.anyKey.wasPressedThisFrame) return;
                SetActiveInputMode(MolimoActiveInputMode.Keyboard);
            }
            else if (device is Mouse mouse)
            {
                bool hasButton = mouse.leftButton.isPressed || mouse.rightButton.isPressed || mouse.middleButton.isPressed;
                bool hasScroll = mouse.scroll.ReadValue().sqrMagnitude > 0.01f;
                bool hasPointerMove = mouse.delta.ReadValue().sqrMagnitude >= 4f;
                if (!hasButton && !hasScroll && !hasPointerMove) return;
                SetActiveInputMode(MolimoActiveInputMode.Mouse);
            }
        }

        private void SetActiveInputMode(MolimoActiveInputMode nextMode)
        {
            if (_activeInputMode == nextMode) return;
            _activeInputMode = nextMode;
            OnActiveInputModeChanged?.Invoke(_activeInputMode);
        }

        private static bool HasMeaningfulGamepadActivity(Gamepad pad)
        {
            if (pad == null) return false;
            if (pad.leftStick.ReadValue().sqrMagnitude > 0.06f || pad.rightStick.ReadValue().sqrMagnitude > 0.06f)
                return true;
            if (pad.dpad.ReadValue().sqrMagnitude > 0.1f)
                return true;

            return pad.buttonSouth.isPressed || pad.buttonEast.isPressed ||
                   pad.buttonWest.isPressed || pad.buttonNorth.isPressed ||
                   pad.leftShoulder.isPressed || pad.rightShoulder.isPressed ||
                   pad.leftTrigger.ReadValue() > 0.15f || pad.rightTrigger.ReadValue() > 0.15f ||
                   pad.startButton.isPressed || pad.selectButton.isPressed;
        }

        private void CacheTypedActions()
        {
            if (_gameplayMap != null)
            {
                _gpMove = _gameplayMap.FindAction("Move", false);
                _gpLook = _gameplayMap.FindAction("Look", false);
                _gpPrimaryAttack = _gameplayMap.FindAction("PrimaryAttack", false);
                _gpSecondaryAttack = _gameplayMap.FindAction("SecondaryAttack", false);
                _gpDodge = _gameplayMap.FindAction("Dodge", false);
                _gpSpecialAbility = _gameplayMap.FindAction("SpecialAbility", false);
                _gpShieldDefense = _gameplayMap.FindAction("ShieldDefense", false);
                _gpCompanionAction = _gameplayMap.FindAction("CompanionAction", false);
                _gpAimGuardModifier = _gameplayMap.FindAction("AimGuardModifier", false);
                _gpHeavyAttack = _gameplayMap.FindAction("HeavyAttack", false);
                _gpQuickNavigation = _gameplayMap.FindAction("QuickNavigation", false);
                _gpPause = _gameplayMap.FindAction("Pause", false);
                _gpOpenMap = _gameplayMap.FindAction("OpenMap", false);
                _gpOpenInventory = _gameplayMap.FindAction("OpenInventory", false);
                _gpOpenEquipment = _gameplayMap.FindAction("OpenEquipment", false);
            }

            if (_uiMap != null)
            {
                _uiNavigate = _uiMap.FindAction("Navigate", false);
                _uiSubmit = _uiMap.FindAction("Submit", false);
                _uiCancel = _uiMap.FindAction("Cancel", false);
                _uiPause = _uiMap.FindAction("Pause", false);
                _uiPreviousTab = _uiMap.FindAction("PreviousTab", false);
                _uiNextTab = _uiMap.FindAction("NextTab", false);
                _uiScroll = _uiMap.FindAction("Scroll", false);
                _uiScrollWheel = _uiMap.FindAction("ScrollWheel", false);
                _uiSecondaryAction = _uiMap.FindAction("SecondaryAction", false);
                _uiTertiaryAction = _uiMap.FindAction("TertiaryAction", false);
            }

            if (_dialogueMap != null)
            {
                _dlgAdvance = _dialogueMap.FindAction("Advance", false);
                _dlgSkipOrBack = _dialogueMap.FindAction("SkipOrBack", false);
                _dlgNavigateChoices = _dialogueMap.FindAction("NavigateChoices", false);
                _dlgPause = _dialogueMap.FindAction("Pause", false);
            }

            if (_registrationMap != null)
            {
                _regNavigate = _registrationMap.FindAction("Navigate", false);
                _regSelectKey = _registrationMap.FindAction("SelectKey", false);
                _regBackspaceOrBack = _registrationMap.FindAction("BackspaceOrBack", false);
                _regSpace = _registrationMap.FindAction("Space", false);
                _regClear = _registrationMap.FindAction("Clear", false);
                _regConfirmRegistration = _registrationMap.FindAction("ConfirmRegistration", false);
                _regPreviousSection = _registrationMap.FindAction("PreviousSection", false);
            }
        }

        private void SubscribeActionCallbacks()
        {
            if (!_isInitialized || _isSubscribed) return;

            if (_gpPrimaryAttack != null) _gpPrimaryAttack.performed += HandlePrimaryAttack;
            if (_gpSecondaryAttack != null) _gpSecondaryAttack.performed += HandleSecondaryAttack;
            if (_gpDodge != null) _gpDodge.performed += HandleDodge;
            if (_gpSpecialAbility != null) _gpSpecialAbility.performed += HandleSpecialAbility;
            if (_gpShieldDefense != null)
            {
                _gpShieldDefense.started += HandleShieldStarted;
                _gpShieldDefense.canceled += HandleShieldCanceled;
            }
            if (_gpCompanionAction != null) _gpCompanionAction.performed += HandleCompanionAction;
            if (_gpHeavyAttack != null) _gpHeavyAttack.performed += HandleHeavyAttack;
            if (_gpQuickNavigation != null) _gpQuickNavigation.performed += HandleQuickNav;
            if (_gpPause != null) _gpPause.performed += HandleGameplayPause;
            if (_gpOpenMap != null) _gpOpenMap.performed += HandleGameplayMap;
            if (_gpOpenInventory != null) _gpOpenInventory.performed += HandleGameplayInventory;
            if (_gpOpenEquipment != null) _gpOpenEquipment.performed += HandleGameplayEquipment;

            if (_uiSubmit != null) _uiSubmit.performed += HandleUISubmit;
            if (_uiCancel != null) _uiCancel.performed += HandleUICancel;
            if (_uiPause != null) _uiPause.performed += HandleUIPause;
            if (_uiPreviousTab != null) _uiPreviousTab.performed += HandleUIPreviousTab;
            if (_uiNextTab != null) _uiNextTab.performed += HandleUINextTab;
            if (_uiSecondaryAction != null) _uiSecondaryAction.performed += HandleUISecondaryAction;
            if (_uiTertiaryAction != null) _uiTertiaryAction.performed += HandleUITertiaryAction;

            if (_dlgAdvance != null) _dlgAdvance.performed += HandleDialogueAdvance;
            if (_dlgSkipOrBack != null) _dlgSkipOrBack.performed += HandleDialogueSkipOrBack;
            if (_dlgPause != null) _dlgPause.performed += HandleDialoguePause;

            if (_regSelectKey != null) _regSelectKey.performed += HandleRegSelectKey;
            if (_regBackspaceOrBack != null) _regBackspaceOrBack.performed += HandleRegBackspaceOrBack;
            if (_regSpace != null) _regSpace.performed += HandleRegSpace;
            if (_regClear != null) _regClear.performed += HandleRegClear;
            if (_regConfirmRegistration != null) _regConfirmRegistration.performed += HandleRegConfirm;
            if (_regPreviousSection != null) _regPreviousSection.performed += HandleRegPrevSection;

            _isSubscribed = true;
        }

        private void UnsubscribeActionCallbacks()
        {
            if (!_isSubscribed) return;

            if (_gpPrimaryAttack != null) _gpPrimaryAttack.performed -= HandlePrimaryAttack;
            if (_gpSecondaryAttack != null) _gpSecondaryAttack.performed -= HandleSecondaryAttack;
            if (_gpDodge != null) _gpDodge.performed -= HandleDodge;
            if (_gpSpecialAbility != null) _gpSpecialAbility.performed -= HandleSpecialAbility;
            if (_gpShieldDefense != null)
            {
                _gpShieldDefense.started -= HandleShieldStarted;
                _gpShieldDefense.canceled -= HandleShieldCanceled;
            }
            if (_gpCompanionAction != null) _gpCompanionAction.performed -= HandleCompanionAction;
            if (_gpHeavyAttack != null) _gpHeavyAttack.performed -= HandleHeavyAttack;
            if (_gpQuickNavigation != null) _gpQuickNavigation.performed -= HandleQuickNav;
            if (_gpPause != null) _gpPause.performed -= HandleGameplayPause;
            if (_gpOpenMap != null) _gpOpenMap.performed -= HandleGameplayMap;
            if (_gpOpenInventory != null) _gpOpenInventory.performed -= HandleGameplayInventory;
            if (_gpOpenEquipment != null) _gpOpenEquipment.performed -= HandleGameplayEquipment;

            if (_uiSubmit != null) _uiSubmit.performed -= HandleUISubmit;
            if (_uiCancel != null) _uiCancel.performed -= HandleUICancel;
            if (_uiPause != null) _uiPause.performed -= HandleUIPause;
            if (_uiPreviousTab != null) _uiPreviousTab.performed -= HandleUIPreviousTab;
            if (_uiNextTab != null) _uiNextTab.performed -= HandleUINextTab;
            if (_uiSecondaryAction != null) _uiSecondaryAction.performed -= HandleUISecondaryAction;
            if (_uiTertiaryAction != null) _uiTertiaryAction.performed -= HandleUITertiaryAction;

            if (_dlgAdvance != null) _dlgAdvance.performed -= HandleDialogueAdvance;
            if (_dlgSkipOrBack != null) _dlgSkipOrBack.performed -= HandleDialogueSkipOrBack;
            if (_dlgPause != null) _dlgPause.performed -= HandleDialoguePause;

            if (_regSelectKey != null) _regSelectKey.performed -= HandleRegSelectKey;
            if (_regBackspaceOrBack != null) _regBackspaceOrBack.performed -= HandleRegBackspaceOrBack;
            if (_regSpace != null) _regSpace.performed -= HandleRegSpace;
            if (_regClear != null) _regClear.performed -= HandleRegClear;
            if (_regConfirmRegistration != null) _regConfirmRegistration.performed -= HandleRegConfirm;
            if (_regPreviousSection != null) _regPreviousSection.performed -= HandleRegPrevSection;

            _isSubscribed = false;
        }

        private void HandleStateChanged(MolimoInputState previous, MolimoInputState current)
        {
            _blockInputsUntilFrame = Time.frameCount;
            if (previous == MolimoInputState.Gameplay && current != MolimoInputState.Gameplay)
            {
                OnShieldDefenseChanged?.Invoke(false);
                StopRumble();
            }

            // A troca de maps é adiada para o frame seguinte: SetState pode correr
            // DENTRO do callback de uma action (ex.: Cancel/B), e desativar a action
            // a meio do processamento do InputSystemUIInputModule provoca
            // IndexOutOfRangeException em CallbackContext.get_control().
            _pendingMapState = current;
            _pendingMapRequestFrame = Time.frameCount;
            _hasPendingMapApply = true;
        }

        private void Update()
        {
            if (!_hasPendingMapApply) return;
            if (Time.frameCount <= _pendingMapRequestFrame) return;

            _hasPendingMapApply = false;
            ApplyActiveActionMap(_pendingMapState);
            uiInputController?.BindModuleForState(_pendingMapState);
        }

        private void ApplyActiveActionMap(MolimoInputState state)
        {
            DisableAllActionMaps();

            string targetMap = MolimoInputStateManager.ResolveActionMapForState(state);
            if (string.IsNullOrEmpty(targetMap)) return;

            switch (targetMap)
            {
                case MolimoInputStateManager.MapGameplay:
                    _gameplayMap?.Enable();
                    break;
                case MolimoInputStateManager.MapUI:
                    _uiMap?.Enable();
                    break;
                case MolimoInputStateManager.MapDialogue:
                    _dialogueMap?.Enable();
                    break;
                case MolimoInputStateManager.MapPlayerRegistration:
                    _registrationMap?.Enable();
                    break;
            }
        }

        private void DisableAllActionMaps()
        {
            _gameplayMap?.Disable();
            _uiMap?.Disable();
            _dialogueMap?.Disable();
            _registrationMap?.Disable();
        }

        private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            string sName = scene.name;
            if (string.Equals(sName, "MainMenu", StringComparison.OrdinalIgnoreCase))
            {
                SetState(MolimoInputState.MainMenu);
            }
            else if (string.Equals(sName, "PlayerRegistration", StringComparison.OrdinalIgnoreCase))
            {
                SetState(MolimoInputState.PlayerRegistration);
            }
            else if (string.Equals(sName, "Cutscene", StringComparison.OrdinalIgnoreCase))
            {
                SetState(MolimoInputState.Cutscene);
            }
            else if (string.Equals(sName, "Loading", StringComparison.OrdinalIgnoreCase))
            {
                SetState(MolimoInputState.Loading);
            }
            else if (string.Equals(sName, "GameplayHUD", StringComparison.OrdinalIgnoreCase) || string.Equals(sName, "GameplayUI", StringComparison.OrdinalIgnoreCase))
            {
                SetState(MolimoInputState.Gameplay);
            }
            else if (string.Equals(sName, "UITest", StringComparison.OrdinalIgnoreCase))
            {
                SetState(MolimoInputState.MainMenu);
            }
            else
            {
                // Fallback: qualquer outro nível (Level_01, Core, etc.) é gameplay.
                // Sem isto, o estado ficava preso (ex.: Loading) com todos os action maps desativados.
                SetState(MolimoInputState.Gameplay);
            }

            uiInputController?.ConfigureActiveSceneEventSystem();
        }

        private bool IsInputBlocked()
        {
            return Time.frameCount <= _blockInputsUntilFrame || (stateManager != null && stateManager.IsTransitionGuarded);
        }

        private void HandlePrimaryAttack(InputAction.CallbackContext ctx) { if (!IsInputBlocked() && CurrentState == MolimoInputState.Gameplay) OnPrimaryAttackPressed?.Invoke(); }
        private void HandleSecondaryAttack(InputAction.CallbackContext ctx) { if (!IsInputBlocked() && CurrentState == MolimoInputState.Gameplay) OnSecondaryAttackPressed?.Invoke(); }
        private void HandleDodge(InputAction.CallbackContext ctx) { if (!IsInputBlocked() && CurrentState == MolimoInputState.Gameplay) OnDodgePressed?.Invoke(); }
        private void HandleSpecialAbility(InputAction.CallbackContext ctx) { if (!IsInputBlocked() && CurrentState == MolimoInputState.Gameplay) OnSpecialAbilityPressed?.Invoke(); }
        private void HandleShieldStarted(InputAction.CallbackContext ctx) { if (!IsInputBlocked() && CurrentState == MolimoInputState.Gameplay) OnShieldDefenseChanged?.Invoke(true); }
        private void HandleShieldCanceled(InputAction.CallbackContext ctx) { if (CurrentState == MolimoInputState.Gameplay) OnShieldDefenseChanged?.Invoke(false); }
        private void HandleCompanionAction(InputAction.CallbackContext ctx) { if (!IsInputBlocked() && CurrentState == MolimoInputState.Gameplay) OnCompanionActionPressed?.Invoke(); }
        private void HandleHeavyAttack(InputAction.CallbackContext ctx) { if (!IsInputBlocked() && CurrentState == MolimoInputState.Gameplay) OnHeavyAttackPressed?.Invoke(); }
        private void HandleQuickNav(InputAction.CallbackContext ctx)
        {
            if (IsInputBlocked() || CurrentState != MolimoInputState.Gameplay) return;
            Vector2 val = ctx.ReadValue<Vector2>();
            if (val.sqrMagnitude > 0.25f) OnGameplayQuickNavPressed?.Invoke(val);
        }
        private void HandleGameplayPause(InputAction.CallbackContext ctx)
        {
            if (!IsInputBlocked() && CurrentState == MolimoInputState.Gameplay)
            {
                ConsumeInputsForCurrentFrame();
                OnGameplayPausePressed?.Invoke();
            }
        }
        private void HandleGameplayMap(InputAction.CallbackContext ctx)
        {
            if (!IsInputBlocked() && CurrentState == MolimoInputState.Gameplay)
            {
                ConsumeInputsForCurrentFrame();
                OnGameplayMapPressed?.Invoke();
            }
        }
        private void HandleGameplayInventory(InputAction.CallbackContext ctx)
        {
            if (!IsInputBlocked() && CurrentState == MolimoInputState.Gameplay)
            {
                ConsumeInputsForCurrentFrame();
                OnGameplayInventoryPressed?.Invoke();
            }
        }
        private void HandleGameplayEquipment(InputAction.CallbackContext ctx)
        {
            if (!IsInputBlocked() && CurrentState == MolimoInputState.Gameplay)
            {
                ConsumeInputsForCurrentFrame();
                OnGameplayEquipmentPressed?.Invoke();
            }
        }

        private void HandleUISubmit(InputAction.CallbackContext ctx) { if (!IsInputBlocked() && IsUIOrModalActive()) OnUISubmitPressed?.Invoke(); }
        private void HandleUICancel(InputAction.CallbackContext ctx)
        {
            if (!IsInputBlocked() && IsUIOrModalActive())
            {
                ConsumeInputsForCurrentFrame();
                OnUICancelPressed?.Invoke();
            }
        }
        private void HandleUIPause(InputAction.CallbackContext ctx)
        {
            if (!IsInputBlocked() && IsUIOrModalActive())
            {
                ConsumeInputsForCurrentFrame();
                OnUIPausePressed?.Invoke();
            }
        }
        private void HandleUIPreviousTab(InputAction.CallbackContext ctx) { if (!IsInputBlocked() && IsUIOrModalActive()) OnUIPreviousTabPressed?.Invoke(); }
        private void HandleUINextTab(InputAction.CallbackContext ctx) { if (!IsInputBlocked() && IsUIOrModalActive()) OnUINextTabPressed?.Invoke(); }
        private void HandleUISecondaryAction(InputAction.CallbackContext ctx) { if (!IsInputBlocked() && IsUIOrModalActive()) OnUISecondaryActionPressed?.Invoke(); }
        private void HandleUITertiaryAction(InputAction.CallbackContext ctx) { if (!IsInputBlocked() && IsUIOrModalActive()) OnUITertiaryActionPressed?.Invoke(); }

        private void HandleDialogueAdvance(InputAction.CallbackContext ctx) { if (!IsInputBlocked() && CurrentState == MolimoInputState.Dialogue) OnDialogueAdvancePressed?.Invoke(); }
        private void HandleDialogueSkipOrBack(InputAction.CallbackContext ctx) { if (!IsInputBlocked() && CurrentState == MolimoInputState.Dialogue) OnDialogueSkipOrBackPressed?.Invoke(); }
        private void HandleDialoguePause(InputAction.CallbackContext ctx) { if (!IsInputBlocked() && CurrentState == MolimoInputState.Dialogue) OnDialoguePausePressed?.Invoke(); }

        private void HandleRegSelectKey(InputAction.CallbackContext ctx) { if (!IsInputBlocked() && CurrentState == MolimoInputState.PlayerRegistration) OnRegistrationSelectKeyPressed?.Invoke(); }
        private void HandleRegBackspaceOrBack(InputAction.CallbackContext ctx) { if (!IsInputBlocked() && CurrentState == MolimoInputState.PlayerRegistration) OnRegistrationBackspaceOrBackPressed?.Invoke(); }
        private void HandleRegSpace(InputAction.CallbackContext ctx) { if (!IsInputBlocked() && CurrentState == MolimoInputState.PlayerRegistration) OnRegistrationSpacePressed?.Invoke(); }
        private void HandleRegClear(InputAction.CallbackContext ctx) { if (!IsInputBlocked() && CurrentState == MolimoInputState.PlayerRegistration) OnRegistrationClearPressed?.Invoke(); }
        private void HandleRegConfirm(InputAction.CallbackContext ctx) { if (!IsInputBlocked() && CurrentState == MolimoInputState.PlayerRegistration) OnRegistrationConfirmPressed?.Invoke(); }
        private void HandleRegPrevSection(InputAction.CallbackContext ctx) { if (!IsInputBlocked() && CurrentState == MolimoInputState.PlayerRegistration) OnRegistrationPreviousSectionPressed?.Invoke(); }
    }
}
