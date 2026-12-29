using System;
using UnityEngine;

namespace MolimoByLulucaGameDev
{
    /// <summary>
    /// Controlador de entrada de Gameplay da Guardiã (Kim) exclusivamente por Gamepad.
    /// Processa analógico esquerdo com deadzone radial, normalização e suavização para movimento top-down,
    /// e expõe eventos limpos para combate, esquiva, defesa, companheiro e integrações pendentes.
    /// </summary>
    public class MolimoPlayerInputController : MonoBehaviour
    {
        [Header("Referências Centrais")]
        [SerializeField] private MolimoInputManager inputManager;
        [SerializeField] private MolimoInputSettings inputSettings;
        [SerializeField] private MolimoHudController hudController;

        [Header("Movimento Top-Down (Left Stick)")]
        [SerializeField] [Range(0f, 0.25f)] private float movementSmoothTime = 0.06f;
        [SerializeField] private bool normalizeDiagonalInput = true;

        private Vector2 _rawStick;
        private Vector2 _normalizedMove;
        private Vector2 _smoothedMove;
        private Vector2 _smoothVelocity;
        private Vector2 _lookDirection;
        private float _aimGuardModifier;
        private bool _isShieldHeld;
        private bool _subscribed;

        public Vector2 RawStickInput => _rawStick;
        public Vector2 NormalizedMoveInput => _normalizedMove;
        public Vector2 SmoothedMoveInput => _smoothedMove;
        public float MoveMagnitude => _normalizedMove.magnitude;
        public Vector2 LookDirection => _lookDirection;
        public float AimGuardModifier => _aimGuardModifier;
        public bool IsShieldHeld => _isShieldHeld;

        // Eventos para ligação aos sistemas de locomoção, combate e companheiro
        public event Action<Vector2> OnMoveUpdated;
        public event Action<Vector2> OnLookUpdated;
        public event Action OnPrimaryAttackInput;     // Integração pendente: Sistema de Combate (Ataque Primário - South / A)
        public event Action OnSecondaryAttackInput;   // Integração pendente: Sistema de Combate (Ataque Secundário - West / X)
        public event Action OnDodgeInput;             // Integração pendente: Sistema de Esquiva / Rolamento (East / B)
        public event Action OnSpecialAbilityInput;    // Integrado ao HUD SpecialChargeBar + evento para habilidade Luz da Guardiã (North / Y)
        public event Action<bool> OnShieldDefenseHeld; // Integração pendente: Sistema de Escudo / Defesa (LB / L1)
        public event Action OnCompanionActionInput;   // Integração pendente: Sistema de Companheiro (RB / R1)
        public event Action<float> OnAimGuardChanged; // Integração pendente: Modificador de Mira / Guarda (LT / L2)
        public event Action OnHeavyAttackInput;       // Integração pendente: Ataque Pesado (RT / R2)
        public event Action<Vector2> OnQuickSlotDPad; // Integração pendente: Seleção Rápida D-Pad

        private void Awake()
        {
            ResolveDependencies();
        }

        private void OnEnable()
        {
            ResolveDependencies();
            Subscribe();
        }

        private void OnDisable()
        {
            Unsubscribe();
            ResetMovementVectors();
        }

        private void Update()
        {
            if (inputManager == null || !inputManager.IsGameplayActive())
            {
                if (_smoothedMove != Vector2.zero || _normalizedMove != Vector2.zero)
                {
                    ResetMovementVectors();
                }
                return;
            }

            ProcessMovementStick();
            ProcessLookAndTriggers();
        }

        private void ResolveDependencies()
        {
            if (inputManager == null) inputManager = MolimoInputManager.Instance;
            if (inputSettings == null && inputManager != null) inputSettings = inputManager.Settings;
            if (hudController == null) hudController = FindFirstObjectByType<MolimoHudController>();
        }

        private void Subscribe()
        {
            if (_subscribed || inputManager == null) return;

            inputManager.OnPrimaryAttackPressed += HandlePrimaryAttack;
            inputManager.OnSecondaryAttackPressed += HandleSecondaryAttack;
            inputManager.OnDodgePressed += HandleDodge;
            inputManager.OnSpecialAbilityPressed += HandleSpecialAbility;
            inputManager.OnShieldDefenseChanged += HandleShieldDefense;
            inputManager.OnCompanionActionPressed += HandleCompanionAction;
            inputManager.OnHeavyAttackPressed += HandleHeavyAttack;
            inputManager.OnGameplayQuickNavPressed += HandleQuickNavigation;

            _subscribed = true;
        }

        private void Unsubscribe()
        {
            if (!_subscribed || inputManager == null) return;

            inputManager.OnPrimaryAttackPressed -= HandlePrimaryAttack;
            inputManager.OnSecondaryAttackPressed -= HandleSecondaryAttack;
            inputManager.OnDodgePressed -= HandleDodge;
            inputManager.OnSpecialAbilityPressed -= HandleSpecialAbility;
            inputManager.OnShieldDefenseChanged -= HandleShieldDefense;
            inputManager.OnCompanionActionPressed -= HandleCompanionAction;
            inputManager.OnHeavyAttackPressed -= HandleHeavyAttack;
            inputManager.OnGameplayQuickNavPressed -= HandleQuickNavigation;

            _subscribed = false;
        }

        private void ProcessMovementStick()
        {
            _rawStick = inputManager.GameplayMoveRaw;

            Vector2 deadzoned = inputSettings != null
                ? inputSettings.ApplyStickDeadzone(_rawStick, isLeftStick: true)
                : ApplyFallbackDeadzone(_rawStick, 0.18f);

            float sensitivity = inputSettings != null ? inputSettings.MovementSensitivity : 1f;
            Vector2 scaled = deadzoned * sensitivity;
            if (normalizeDiagonalInput && scaled.sqrMagnitude > 1f)
            {
                scaled = scaled.normalized;
            }

            _normalizedMove = scaled;
            if (movementSmoothTime > 0.001f)
            {
                _smoothedMove = Vector2.SmoothDamp(_smoothedMove, _normalizedMove, ref _smoothVelocity, movementSmoothTime, Mathf.Infinity, Time.deltaTime);
                if (_normalizedMove == Vector2.zero && _smoothedMove.sqrMagnitude < 0.0004f)
                {
                    _smoothedMove = Vector2.zero;
                    _smoothVelocity = Vector2.zero;
                }
            }
            else
            {
                _smoothedMove = _normalizedMove;
            }

            OnMoveUpdated?.Invoke(_smoothedMove);
        }

        private void ProcessLookAndTriggers()
        {
            Vector2 rawLook = inputManager.GameplayLookRaw;
            _lookDirection = inputSettings != null
                ? inputSettings.ApplyStickDeadzone(rawLook, isLeftStick: false)
                : ApplyFallbackDeadzone(rawLook, 0.18f);
            OnLookUpdated?.Invoke(_lookDirection);

            float nextAimGuard = inputManager.GameplayAimGuardValue;
            if (!Mathf.Approximately(nextAimGuard, _aimGuardModifier))
            {
                _aimGuardModifier = nextAimGuard;
                OnAimGuardChanged?.Invoke(_aimGuardModifier);
            }
        }

        private void ResetMovementVectors()
        {
            _rawStick = Vector2.zero;
            _normalizedMove = Vector2.zero;
            _smoothedMove = Vector2.zero;
            _smoothVelocity = Vector2.zero;
            _lookDirection = Vector2.zero;
            _aimGuardModifier = 0f;
            if (_isShieldHeld)
            {
                _isShieldHeld = false;
                OnShieldDefenseHeld?.Invoke(false);
            }
            OnMoveUpdated?.Invoke(Vector2.zero);
        }

        private void HandlePrimaryAttack() => OnPrimaryAttackInput?.Invoke();
        private void HandleSecondaryAttack() => OnSecondaryAttackInput?.Invoke();
        private void HandleDodge() => OnDodgeInput?.Invoke();

        private void HandleSpecialAbility()
        {
            if (hudController != null && false /* Especial removido do HUD compacto v2 */)
            {
                inputManager?.TriggerRumble(0.45f, 0.70f, 0.22f);
            }
            OnSpecialAbilityInput?.Invoke();
        }

        private void HandleShieldDefense(bool held)
        {
            _isShieldHeld = held;
            OnShieldDefenseHeld?.Invoke(held);
        }

        private void HandleCompanionAction() => OnCompanionActionInput?.Invoke();
        private void HandleHeavyAttack() => OnHeavyAttackInput?.Invoke();
        private void HandleQuickNavigation(Vector2 dpad) => OnQuickSlotDPad?.Invoke(dpad);

        private static Vector2 ApplyFallbackDeadzone(Vector2 raw, float deadzone)
        {
            float mag = raw.magnitude;
            if (mag <= deadzone) return Vector2.zero;
            float rescaled = Mathf.Clamp01((mag - deadzone) / (1f - deadzone));
            return (raw / mag) * rescaled;
        }
    }
}
