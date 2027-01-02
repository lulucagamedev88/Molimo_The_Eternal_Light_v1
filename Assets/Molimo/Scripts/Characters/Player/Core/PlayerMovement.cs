using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Serialization;

namespace MolimoByLulucaGameDev
{

    public class PlayerMovement : MonoBehaviour
    {
        public enum PlayerFacingMode { Directions8, Directions6, Directions2 }

        [Header("Camera & Orientation")]
        [Tooltip("If checked, movement is relative to Camera view (Isometric). If unchecked, moves directly along World axes (Grid / World).")]
        [SerializeField] private bool useCameraRelativeMovement = true;
        [Tooltip("Camera used to orient movement (if null, automatically searches is Camera.main).")]
        [SerializeField] private Transform cameraTransform;

        [Header("Animation")]
        [SerializeField] private Animator animator;

        [Header("Parameters Names")]
        [SerializeField] private string isGroundedParameterName = "IsGrounded";
        [SerializeField] private string speedParameterName = "Speed";
        [SerializeField] private string isJumpingParameterName = "IsJumping";
        [SerializeField] private string isFallingParameterName = "IsFalling";
        [SerializeField] private string isLandingParameterName = "IsLanding";
        [SerializeField] private string isSprintingParameterName = "IsSprinting";
        [SerializeField] private string skidTriggerParameterName = "Skid";
        [SerializeField] private string isRollingParameterName = "IsRolling";
        [SerializeField] private string isExhaustedParameterName = "IsExhausted";

        [Header("Ground Check")]
        [Tooltip("layers consideradas ground. the CheckSphere uses Ground + Roof combinados.")]
        [SerializeField] private LayerMask groundLayer = ~0;

        [Tooltip("layers treated as Roof/roof. Stepping on a Roof counts as grounded.")]
        [SerializeField] private LayerMask roofLayer;

        [SerializeField] private float groundCheckSkinWidth = 0.01f;

        private int groundAndRoofMask;

        [Header("Estabilidade de Física")]
        [Tooltip("Limita a velocidade que o solver de física usa para separar colliders sobrepostos. " +
                 "Evita que o Player 'voe para cima' quando colide com inimigos ou objetos com física.")]
        [SerializeField, Min(0.1f)] private float maxDepenetrationVelocity = 2f;

        [Header("Speed Settings")]
        [SerializeField] private float walkSpeed = 3f;
        [SerializeField] private float runSpeed = 5f;
        [SerializeField] private float sprintSpeed = 8f;

        [Header("Skid (derrapagem pós-sprint)")]
        [Tooltip("Velocidade física mínima no momento em que o Sprint termina para disparar o trigger Skid.")]
        [SerializeField, Min(0f)] private float skidMinSpeed = 6f;

        [Tooltip("Desaceleração (unidades/s²) durante o Skid: a velocidade do sprint desce até 0 a esta taxa, por isso o personagem desliza em vez de parar de imediato. Maior = pára mais depressa (ex.: 20 com sprint 8 = ~0.4s e ~1.6 unidades de deslize). 0 = sem deslize (pára instantaneamente).")]
        [SerializeField, Min(0f)] private float skidDeceleration = 20f;

        [Tooltip("Intervalo mínimo entre triggers Skid (segundos). 0 = sem limite.")]
        [SerializeField, Min(0f)] private float skidCooldown = 0.5f;

        [Tooltip("Janela (s) a seguir ao fim do Sprint em que o analógico ainda pode ser largado para contar como 'largar ambos'. Largar Sprint e analógico nunca acontece no mesmo frame: sem esta janela o jogo vê primeiro o Sprint a acabar (com o analógico ainda inclinado) e descarta o Skid. Se o analógico continuar inclinado depois da janela, não há Skid (continua a correr).")]
        [SerializeField, Min(0f)] private float skidReleaseWindow = 0.15f;

        [Tooltip("Tempo (s) que o analógico tem de permanecer solto, dentro da janela, para confirmar a derrapagem. Filtra o zero momentâneo do stick. Valor recomendado: 0.05.")]
        [SerializeField, Min(0f)] private float skidReleaseConfirmDelay = 0.05f;

        [Header("Sprint VFX")]
        [Tooltip("Ghost trail gerado continuamente while the Player is in Sprint.")]
        [SerializeField] private GhostTrail ghostTrail;
        [Tooltip("speed with that the personagem rotates is the nova direction.")]
        [SerializeField] private float rotationSpeed = 15f;

        [Tooltip("modo de FACING (rotação), igual ao do Satanon: Directions6 (RETRO) nunca olha para Norte/Sul; Directions2 (SUPER RETRO) só Este/Oeste; Directions8 mantém a rotação original de 8 direções. O movimento é sempre em 8 direções — só o olhar muda.")]
        [SerializeField] private PlayerFacingMode facingMode = PlayerFacingMode.Directions6;

        [Header("Locomotion Settings")]
        [Tooltip("magnitude minimum of the analog stick is exit of Idle (0). below disto the Speed of the Animator is exactly 0.")]
        [SerializeField] private float walkThreshold = 0.1f;
        [Tooltip("magnitude of the analog stick the partir of the which the Speed of the Animator vai direct is Run (1). between walkThreshold and runThreshold the Speed remains exactly in Walk (0.5).")]
        [SerializeField] private float runThreshold = 0.6f;

        [Header("Jump Settings")]
        [SerializeField] private float jumpHeight = 4f;
        [SerializeField] private float landingDuration = 0.15f;
        [SerializeField] private float gravityScale = 2.5f;
        [SerializeField] private float fallingGravityMultiplier = 1.2f;

        [Header("Roll Settings")]
        [SerializeField] private float rollSpeed = 10f;
        [SerializeField] private float rollDuration = 0.3f;

        [Tooltip("Nome do STATE da animação de Roll no Animator. O movimento do Roll termina quando esta animação termina (ou é interrompida), em vez do timer fixo — evita o Player continuar a deslizar depois da animação de Roll acabar.")]
        [SerializeField] private string rollStateName = "Roll";

        [Tooltip("Ponto (0-1) da animação de Roll em que o movimento termina. 1 = no fim exato da animação.")]
        [SerializeField, Range(0.1f, 1f)] private float rollEndNormalizedTime = 0.95f;
        [SerializeField] private float rollCooldown = 1.5f;
        [Tooltip("window of time in seconds is registar the Roll if pressionado in the ar little before aterrar.")]
        [SerializeField] private float rollInputBufferTime = 0.25f;

        [Header("Exhausted Settings")]
        [Tooltip("Multiplicador applied to the speed physics (Walk/Run) while the Player is Exhausted.")]
        [SerializeField] private float exhaustedSpeedMultiplier = 0.5f;

        [Header("Knockback Settings")]
        [SerializeField] private float knockbackSpeed = 6f;
        [SerializeField] private float knockbackDuration = 0.18f;

        [Header("Block Recoil Settings")]
        [SerializeField] private float blockRecoilSpeed = 3.5f;
        [SerializeField] private float blockRecoilDuration = 0.12f;

        [Header("Zakar Attack Recoil Settings")]
        [Tooltip("Velocidade do empurrão recebido quando o Zakar acerta um combo (recuo forte — reposiciona a Player para a Zona Média).")]
        [SerializeField, Min(0f)] private float zakarComboRecoilSpeed = 11f;
        [Tooltip("Duração do empurrão recebido quando o Zakar acerta um combo.")]
        [SerializeField, Min(0.01f)] private float zakarComboRecoilDuration = 0.32f;
        [Tooltip("Velocidade do empurrão recebido nos ataques NORMAIS do Zakar (Attack_01/02/03 — recuo leve: conecta visualmente sem tirar a Player da Zona Média).")]
        [SerializeField, Min(0f)] private float zakarNormalRecoilSpeed = 6f;
        [Tooltip("Duração do empurrão recebido nos ataques NORMAIS do Zakar.")]
        [SerializeField, Min(0.01f)] private float zakarNormalRecoilDuration = 0.25f;
        [Tooltip("Velocidade do empurrão recebido quando o Zakar acerta com o Kick.")]
        [SerializeField, Min(0f)] private float zakarKickRecoilSpeed = 3.5f;
        [Tooltip("Duração do empurrão recebido quando o Zakar acerta com o Kick.")]
        [SerializeField, Min(0.01f)] private float zakarKickRecoilDuration = 0.12f;

        [Header("Clash Pushback Settings")]
        [Tooltip("Empurrão leve no Player ao fazer Clash com a espada de um enemy — separa os " +
                 "dois lutadores para não ficarem colados. Reusa o estado de knockback.")]
        [SerializeField] private float clashPushbackSpeed = 5f;
        [SerializeField] private float clashPushbackDuration = 0.2f;

        [Header("Roll Collision Ignore")]
        [Tooltip("during the Roll, the Player ignores collision physics with colliders nestas layers " +
                 "(ex.: 'Enemy'). Deixa empty is disable.")]
        [FormerlySerializedAs("rollDashIgnoreLayers")]
        [SerializeField] private LayerMask rollIgnoreLayers;

        [Header("Debug")]
        [Tooltip("writes in the Console the motivo by which the Sprint not arranca (only when the motivo changes).")]
        [SerializeField] private bool debugSprint = false;

        [Tooltip("Escreve na Console cada passo do Skid (janela aberta, confirmado, cancelado, bloqueado e porquê).")]
        [SerializeField] private bool debugSkid = false;

        private string lastSprintDebugReason = null;

        private Rigidbody rb;
        private CapsuleCollider capsuleCollider;
        private PlayerBrain brain;

        private Vector2 moveInput;

        private bool isInitialized = false;
        private bool isActive = false;
        private bool isGrounded = true;

        private float currentAnimatorSpeed = 0f;
        private float currentPhysicalSpeed = 0f;

        private bool isJumping = false;
        private bool isFalling = false;
        private bool isLanding = false;
        private float landingTimer = 0f;

        private bool isMovementInputLocked = false;
        private bool isSuspended = false;
        private bool legacySuspended;
        private readonly Dictionary<EntityId, Object> suspensionOwners = new Dictionary<EntityId, Object>();

        private bool sprintInputPressed = false;
        private bool isSprinting = false;

        private bool isRolling = false;
        private float rollTimer = 0f;
        private float rollCooldownTimer = 0f;
        private float rollBufferTimer = 0f;
        private Vector3 rollDirection = Vector3.zero;

        private bool isExhausted = false;

        private bool isKnockedBack = false;
        private float knockbackTimer = 0f;
        private float currentKnockbackMaxDuration = 0.18f;
        private float currentKnockbackMaxSpeed = 6f;
        private Vector3 knockbackDirection = Vector3.zero;

        private InputSystem_Actions inputActions;

        private int speedParameterHash;
        private int isGroundedParameterHash;
        private int isJumpingParameterHash;
        private int isFallingParameterHash;
        private int isLandingParameterHash;
        private int isSprintingParameterHash;
        private int skidTriggerParameterHash;
        private bool hasSkidTriggerParameter;
        private float lastSkidTime = -Mathf.Infinity;
        private bool skidWindowOpen;
        private float skidWindowEndTime;
        private float skidStickZeroSince = -1f;
        private float lastSprintSpeed;
        private int skidAnimatorHoldFrames;
        private bool skidSlideActive;
        private float skidSlideSpeed;
        private Vector3 skidSlideDirection;
        private Vector3 lastSprintDirection;
        private int isRollingParameterHash;
        private int rollStateHash;
        private bool rollAnimationReached;
        private int isExhaustedParameterHash;

        private Collider[] playerSolidColliders;
        private LayerMask[] originalExcludeLayersCache;
        private bool rollExclusionApplied = false;

        public bool IsInitialized => isInitialized;
        public bool IsActive => isActive;
        public bool IsGrounded => isGrounded;
        public float CurrentSpeed => currentAnimatorSpeed;
        public float CurrentPhysicalSpeed => currentPhysicalSpeed;

        public bool UseCameraRelativeMovement
        {
            get => useCameraRelativeMovement;
            set => useCameraRelativeMovement = value;
        }

        public bool IsJumping => isJumping;
        public bool IsFalling => isFalling;
        public bool IsLanding => isLanding;
        public bool IsSprinting => isSprinting;
        public bool IsSkidding => skidSlideActive;

        public bool IsRolling => isRolling;
        public float RollCooldownRemaining => rollCooldownTimer;

        public bool IsExhausted => isExhausted;
        public bool IsKnockedBack => isKnockedBack;
        public bool IsSuspended => isSuspended;

        private void Awake()
        {
            InitializeAnimator();
        }

        public void Initialize(PlayerBrain brainReference, Rigidbody rigidbody)
        {
            if (rigidbody == null)
            {
                Debug.LogError("Movement cannot be initialized with the null Rigidbody.");
                return;
            }

            brain = brainReference;
            rb = rigidbody;
            rb.maxDepenetrationVelocity = maxDepenetrationVelocity;
            capsuleCollider = GetComponent<CapsuleCollider>();

            if (ghostTrail == null) ghostTrail = GetComponent<GhostTrail>();
            if (ghostTrail == null) ghostTrail = GetComponentInChildren<GhostTrail>(true);

            if (cameraTransform == null && Camera.main != null)
            {
                cameraTransform = Camera.main.transform;
            }

            groundAndRoofMask = groundLayer.value | roofLayer.value;

            if (groundAndRoofMask == 0)
            {
                Debug.LogWarning("[Movement] groundLayer and roofLayer are AMBOS vazios. " +
                                 "the Ground Check never will detect surface.");
            }

            CachePlayerCollidersForExclusion();

            InitializeInputSystem();
            InitializeAnimator();

            isInitialized = true;
            SetActive(true);

            if (debugSprint)
            {
                Debug.Log("[Movement] Bindings -> Sprint: " + inputActions.Player.Sprint.GetBindingDisplayString() +
                          " | Roll: " + inputActions.Player.Roll.GetBindingDisplayString() +
                          " | Jump: " + inputActions.Player.Jump.GetBindingDisplayString(), this);
            }
        }

        private void InitializeInputSystem()
        {
            inputActions = new InputSystem_Actions();

            inputActions.Player.Move.performed += OnMovePerformed;
            inputActions.Player.Move.canceled += OnMoveCanceled;

            inputActions.Player.Jump.performed += OnJumpPerformed;
            inputActions.Player.Jump.canceled += OnJumpCanceled;

            inputActions.Player.Sprint.performed += OnSprintPerformed;
            inputActions.Player.Sprint.canceled += OnSprintCanceled;

            inputActions.Player.Roll.performed += OnRollPerformed;
            inputActions.Player.Roll.canceled += OnRollCanceled;
        }

        private void InitializeAnimator()
        {
            if (animator == null) animator = GetComponent<Animator>();
            if (animator == null) animator = GetComponentInChildren<Animator>();

            if (animator != null)
            {
                speedParameterHash = Animator.StringToHash(speedParameterName);
                isGroundedParameterHash = Animator.StringToHash(isGroundedParameterName);
                isJumpingParameterHash = Animator.StringToHash(isJumpingParameterName);
                isFallingParameterHash = Animator.StringToHash(isFallingParameterName);
                isLandingParameterHash = Animator.StringToHash(isLandingParameterName);
                isSprintingParameterHash = Animator.StringToHash(isSprintingParameterName);
                skidTriggerParameterHash = Animator.StringToHash(skidTriggerParameterName);
                hasSkidTriggerParameter = HasAnimatorTriggerParameter(skidTriggerParameterHash);
                isRollingParameterHash = Animator.StringToHash(isRollingParameterName);
                isExhaustedParameterHash = Animator.StringToHash(isExhaustedParameterName);
                rollStateHash = Animator.StringToHash(rollStateName);
            }
        }

        private void CachePlayerCollidersForExclusion()
        {
            Collider[] all = GetComponentsInChildren<Collider>(true);
            List<Collider> solid = new List<Collider>(all.Length);

            for (int i = 0; i < all.Length; i++)
            {
                Collider c = all[i];
                if (c == null) continue;
                if (c.isTrigger) continue;
                solid.Add(c);
            }

            playerSolidColliders = solid.ToArray();
            originalExcludeLayersCache = new LayerMask[playerSolidColliders.Length];

            if (playerSolidColliders.Length == 0)
            {
                Debug.LogWarning("[Movement] none collider solid found in the Player is the " +
                                 "Roll Collision Ignore.");
            }
        }

        private void SyncRollCollisionExclusion()
        {
            // A exclusão é mantida ENQUANTO houver sobreposição com as layers ignoradas:
            // se o Roll acaba em cima de um inimigo/obstáculo (Roll repentino para escapar
            // de um ataque), restaurar excludeLayers nesse instante fazia o solver de física
            // separar os colliders bruscamente — o Player era EMPURRADO e deslizava.
            bool shouldExclude = rollIgnoreLayers.value != 0 &&
                                 (isRolling || (rollExclusionApplied && IsStillOverlappingIgnoredLayers()));

            if (shouldExclude == rollExclusionApplied) return;

            if (playerSolidColliders == null || playerSolidColliders.Length == 0)
            {
                rollExclusionApplied = false;
                return;
            }

            if (shouldExclude)
            {
                for (int i = 0; i < playerSolidColliders.Length; i++)
                {
                    Collider c = playerSolidColliders[i];
                    if (c == null) continue;

                    originalExcludeLayersCache[i] = c.excludeLayers;
                    c.excludeLayers = originalExcludeLayersCache[i] | rollIgnoreLayers;
                }
            }
            else
            {
                for (int i = 0; i < playerSolidColliders.Length; i++)
                {
                    Collider c = playerSolidColliders[i];
                    if (c == null) continue;

                    c.excludeLayers = originalExcludeLayersCache[i];
                }
            }

            rollExclusionApplied = shouldExclude;
        }

        private static readonly Collider[] s_overlapBuffer = new Collider[16];

        // True se algum collider sólido do Player ainda estiver a tocar um collider das
        // layers ignoradas pelo Roll. Usado para adiar a restauração do excludeLayers.
        private bool IsStillOverlappingIgnoredLayers()
        {
            if (playerSolidColliders == null) return false;

            for (int i = 0; i < playerSolidColliders.Length; i++)
            {
                Collider c = playerSolidColliders[i];
                if (c == null || !c.enabled) continue;

                Bounds b = c.bounds;
                int count = Physics.OverlapBoxNonAlloc(
                    b.center, b.extents * 0.9f, s_overlapBuffer,
                    c.transform.rotation, rollIgnoreLayers, QueryTriggerInteraction.Ignore);

                for (int j = 0; j < count; j++)
                {
                    Collider other = s_overlapBuffer[j];
                    if (other == null) continue;
                    if (other.attachedRigidbody == rb) continue;
                    return true;
                }
            }

            return false;
        }

        private void ForceRemoveRollCollisionExclusion()
        {
            if (!rollExclusionApplied) return;

            if (playerSolidColliders != null)
            {
                for (int i = 0; i < playerSolidColliders.Length; i++)
                {
                    Collider c = playerSolidColliders[i];
                    if (c == null) continue;

                    c.excludeLayers = originalExcludeLayersCache[i];
                }
            }

            rollExclusionApplied = false;
        }

        public void SetActive(bool active)
        {
            isActive = active;

            if (isActive)
            {
                if (inputActions != null)
                {

                    inputActions.Player.Sprint.Enable();

                    if (!isMovementInputLocked)
                    {
                        inputActions.Player.Move.Enable();
                        inputActions.Player.Jump.Enable();
                        inputActions.Player.Roll.Enable();
                    }
                }
            }
            else
            {
                if (inputActions != null)
                {
                    inputActions.Player.Move.Disable();
                    inputActions.Player.Jump.Disable();
                    inputActions.Player.Sprint.Disable();
                    inputActions.Player.Roll.Disable();
                }

                moveInput = Vector2.zero;
                isMovementInputLocked = false;
                currentAnimatorSpeed = 0f;
                currentPhysicalSpeed = 0f;

                isJumping = false;
                isFalling = false;
                isLanding = false;
                landingTimer = 0f;

                sprintInputPressed = false;
                SetSprintingState(false);
                CancelSkidWindow();

                isRolling = false;
                rollTimer = 0f;
                rollBufferTimer = 0f;
                rollDirection = Vector3.zero;

                isExhausted = false;

                isKnockedBack = false;
                knockbackTimer = 0f;
                knockbackDirection = Vector3.zero;

                if (rb != null && !rb.isKinematic)
                {
                    rb.linearVelocity = Vector3.zero;
                    rb.angularVelocity = Vector3.zero;
                }

                UpdateAnimator();
                ForceRemoveRollCollisionExclusion();
            }
        }

        public void SetMovementInputLocked(bool locked)
        {
            isMovementInputLocked = locked;

            if (inputActions == null) return;

            if (locked)
            {
                inputActions.Player.Move.Disable();
                inputActions.Player.Jump.Disable();
                inputActions.Player.Roll.Disable();
                moveInput = Vector2.zero;
            }
            else if (isActive)
            {
                inputActions.Player.Move.Enable();
                inputActions.Player.Jump.Enable();
                inputActions.Player.Roll.Enable();
                inputActions.Player.Sprint.Enable();
            }
        }

        public void SetSuspended(bool suspended)
        {
            legacySuspended = suspended;
            RefreshSuspendedState();
        }

        public void SetSuspended(bool suspended, Object owner)
        {
            if (owner == null) return;
            EntityId ownerId = owner.GetEntityId();
            if (suspended) suspensionOwners[ownerId] = owner;
            else suspensionOwners.Remove(ownerId);
            RefreshSuspendedState();
        }

        private bool PruneInactiveSuspensionOwners()
        {
            List<EntityId> staleOwners = null;
            foreach (KeyValuePair<EntityId, Object> pair in suspensionOwners)
            {
                Object owner = pair.Value;
                bool inactive = owner == null || (owner is Behaviour behaviour && !behaviour.isActiveAndEnabled);
                if (!inactive) continue;
                if (staleOwners == null) staleOwners = new List<EntityId>();
                staleOwners.Add(pair.Key);
                string ownerDescription = owner != null ? owner.GetType().Name + " (" + owner.name + ")" : "destroyed owner";
                Debug.LogWarning("[PlayerMovement] Stale suspension released automatically: " + ownerDescription + ".", this);
            }

            if (staleOwners == null) return false;
            for (int i = 0; i < staleOwners.Count; i++) suspensionOwners.Remove(staleOwners[i]);
            return staleOwners.Count > 0;
        }

        private void RefreshSuspendedState()
        {
            bool shouldSuspend = legacySuspended || suspensionOwners.Count > 0;
            if (isSuspended == shouldSuspend) return;
            isSuspended = shouldSuspend;

            if (isSuspended)
            {
                isJumping = false;
                isFalling = false;
                isLanding = false;
                landingTimer = 0f;
                SetSprintingState(false);
                CancelSkidWindow();
                currentAnimatorSpeed = 0f;
                currentPhysicalSpeed = 0f;

                if (animator != null)
                {
                    if (speedParameterHash != 0) animator.SetFloat(speedParameterHash, 0f);
                    if (isJumpingParameterHash != 0) animator.SetBool(isJumpingParameterHash, false);
                    if (isFallingParameterHash != 0) animator.SetBool(isFallingParameterHash, false);
                    if (isLandingParameterHash != 0) animator.SetBool(isLandingParameterHash, false);
                    if (isSprintingParameterHash != 0) animator.SetBool(isSprintingParameterHash, false);
                }
                ForceRemoveRollCollisionExclusion();
                return;
            }

            isJumping = false;
            isFalling = false;
            isLanding = false;
            landingTimer = 0f;
            CheckGrounded();
            UpdateAnimator();
        }

        public void ResetMotionStateForTeleport()
        {
            moveInput = Vector2.zero;
            sprintInputPressed = false;
            CancelSkidWindow();

            isJumping = false;
            isFalling = false;
            isLanding = false;
            landingTimer = 0f;

            SetSprintingState(false);

            isRolling = false;
            rollTimer = 0f;
            rollBufferTimer = 0f;
            rollDirection = Vector3.zero;

            isKnockedBack = false;
            knockbackTimer = 0f;
            knockbackDirection = Vector3.zero;

            currentAnimatorSpeed = 0f;
            currentPhysicalSpeed = 0f;

            UpdateAnimator();
            ForceRemoveRollCollisionExclusion();
        }

        public void TickMovement()
        {
            if (Time.timeScale <= 0f) return;
            if (PruneInactiveSuspensionOwners()) RefreshSuspendedState();
            if (!isInitialized || !isActive || isSuspended) return;
            if (brain == null || !brain.IsAlive) return;

            CheckGrounded();
            UpdateJumpState();
            UpdateLandingState();
            UpdateSprintState();
            UpdateSkidWindow();

            UpdateRollCooldown();
            UpdateRollTimer();
            UpdateRollBuffer();
            UpdateKnockbackTimer();
            UpdateAnimator();

            SyncRollCollisionExclusion();
        }

        public void TickPhysics()
        {
            if (Time.timeScale <= 0f) return;
            if (!isInitialized || !isActive || isSuspended) return;
            if (brain == null || !brain.IsAlive) return;

            if (skidSlideActive && ShouldAbortSkidSlide()) EndSkidSlide();

            if (rb != null && !rb.isKinematic && !isJumping && rb.linearVelocity.y > 0f)
                rb.linearVelocity = new Vector3(rb.linearVelocity.x, 0f, rb.linearVelocity.z);

            ApplyJumpPhysics();

            if (isKnockedBack)
            {
                ApplyKnockbackMovement();
            }
            else if (isRolling)
            {
                ApplyRollMovement();
            }
            else
            {
                currentAnimatorSpeed = CalculateDiscreteSpeed();
                currentPhysicalSpeed = CalculatePhysicalSpeed();

                if (skidSlideActive)
                {
                    ApplySkidSlide();
                }
                else
                {
                    ApplyMovement();
                    ApplyRotation();
                }
            }
        }

        private bool IsSprintHeld()
        {
            if (sprintInputPressed) return true;
            if (inputActions == null) return false;

            InputAction sprint = inputActions.Player.Sprint;
            return sprint.enabled && sprint.IsPressed();
        }

        private string GetSprintBlockReason()
        {
            if (!IsSprintHeld())
            {
                bool actionEnabled = inputActions != null && inputActions.Player.Sprint.enabled;
                return "tecla of Sprint not detetada (Sprint.enabled = " + actionEnabled + ")";
            }
            if (isMovementInputLocked) return "movement locked (isMovementInputLocked)";
            if (moveInput.sqrMagnitude <= 0.01f) return "without input of movement (moveInput = 0)";
            if (!isGrounded) return "isGrounded = false";
            if (isExhausted) return "isExhausted = true";
            if (isRolling) return "isRolling = true";
            if (isJumping) return "isJumping = true";
            if (isKnockedBack) return "isKnockedBack = true";
            if (brain == null) return "brain = null";
            if (brain.stamina <= 0f) return "brain.stamina = " + brain.stamina;
            return null;
        }

        private void SetSprintingState(bool sprinting)
        {
            if (isSprinting == sprinting) return;

            isSprinting = sprinting;

            if (ghostTrail == null) return;

            if (isSprinting)
                ghostTrail.StartGhostTrail();
            else
                ghostTrail.StopGhostTrail();
        }

        // O Animator recebe IsSprinting=true enquanto a janela do Skid está aberta (e 2 frames
        // depois do disparo) para a transição Sprint -> Skid ter tempo de consumir o trigger
        // antes de Sprint -> Locomotion sair do estado. O gameplay continua a usar isSprinting.
        private bool AnimatorSprintFlag => isSprinting || skidWindowOpen || skidAnimatorHoldFrames > 0;

        private void UpdateSprintState()
        {
            string blockReason = GetSprintBlockReason();

            if (debugSprint && blockReason != lastSprintDebugReason)
            {
                lastSprintDebugReason = blockReason;
                Debug.Log("[Movement] Sprint: " + (blockReason ?? "OK, a correr em sprint"), this);
            }

            if (blockReason == null)
            {
                CancelSkidWindow();

                // Consome um trigger Skid preso no Animator (latched de um ciclo
                // anterior que não foi consumido pela transição) para que não
                // dispare a derrapagem no momento em que o Sprint arranca.
                if (hasSkidTriggerParameter && animator != null)
                    animator.ResetTrigger(skidTriggerParameterHash);

                SetSprintingState(true);

                // Velocidade do sprint guardada enquanto ainda é fiável. Quando o Sprint
                // acaba, currentPhysicalSpeed já pode ter sido zerada pelo TickPhysics.
                lastSprintSpeed = sprintSpeed;

                Vector3 sprintDir = GetEightDirection(GetInputDirection());
                if (sprintDir != Vector3.zero) lastSprintDirection = sprintDir;

                brain.ConsumeSprintStamina(Time.deltaTime);
                return;
            }

            bool wasSprinting = isSprinting;
            SetSprintingState(false);

            // O Sprint acabou porque o jogador largou algo (botão e/ou analógico).
            // Não se decide já: abre-se uma janela para ver se o analógico também é largado.
            if (wasSprinting && SprintEndedByInputRelease())
                OpenSkidWindow();
        }

        private bool SprintEndedByInputRelease()
        {
            if (isMovementInputLocked || isExhausted || isRolling || isJumping ||
                isKnockedBack || !isGrounded) return false;

            return !IsSprintHeld() || moveInput.sqrMagnitude <= 0.01f;
        }

        private void OpenSkidWindow()
        {
            skidWindowOpen = true;
            skidWindowEndTime = Time.time + skidReleaseWindow;
            skidStickZeroSince = moveInput.sqrMagnitude <= 0.01f ? Time.time : -1f;

            // O deslize começa já, sem esperar pela confirmação, para não haver um
            // "travão seco" de alguns frames antes da derrapagem.
            if (skidStickZeroSince >= 0f) BeginSkidSlide();

            if (debugSkid)
                Debug.Log("[Skid] Janela aberta (" + skidReleaseWindow.ToString("0.00") + "s). Analógico solto: " +
                          (skidStickZeroSince >= 0f), this);
        }

        private void CancelSkidWindow(string reason = null)
        {
            if (skidWindowOpen && debugSkid && reason != null)
                Debug.Log("[Skid] Janela cancelada: " + reason, this);

            skidWindowOpen = false;
            skidStickZeroSince = -1f;
            skidAnimatorHoldFrames = 0;
            EndSkidSlide();
        }

        private void UpdateSkidWindow()
        {
            if (skidAnimatorHoldFrames > 0) skidAnimatorHoldFrames--;

            if (!skidWindowOpen) return;

            if (isRolling || isJumping || isKnockedBack ||
                isMovementInputLocked || !isGrounded)
            {
                CancelSkidWindow("estado bloqueante (roll/jump/knockback/locked/no ar)");
                return;
            }

            if (moveInput.sqrMagnitude <= 0.01f)
            {
                if (skidStickZeroSince < 0f)
                {
                    skidStickZeroSince = Time.time;
                    BeginSkidSlide();
                }

                // Analógico solto de forma estável -> confirma. Pode terminar depois do fim
                // da janela se o stick já estava a voltar ao centro.
                if (Time.time - skidStickZeroSince >= skidReleaseConfirmDelay)
                {
                    skidWindowOpen = false;
                    skidStickZeroSince = -1f;
                    TryTriggerSkid(lastSprintSpeed);
                }
                return;
            }

            // Analógico voltou a inclinar antes de confirmar: era só um zero momentâneo.
            skidStickZeroSince = -1f;
            EndSkidSlide();

            if (Time.time >= skidWindowEndTime)
                CancelSkidWindow("analógico continuou inclinado depois da janela (segue para Locomotion)");
        }

        private void TryTriggerSkid(float speedAtSprintEnd)
        {
            if (skidTriggerParameterHash == 0)
                skidTriggerParameterHash = Animator.StringToHash(skidTriggerParameterName);

            if (!hasSkidTriggerParameter)
                hasSkidTriggerParameter = HasAnimatorTriggerParameter(skidTriggerParameterHash);

            string blockedBy = null;

            if (!hasSkidTriggerParameter)
                blockedBy = "o Animator não tem um parâmetro do tipo TRIGGER chamado '" + skidTriggerParameterName + "'";
            else if (skidCooldown > 0f && Time.time - lastSkidTime < skidCooldown)
                blockedBy = "cooldown";
            else if (!isGrounded)
                blockedBy = "isGrounded = false";
            else if (isRolling || isJumping || isKnockedBack)
                blockedBy = "isRolling/isJumping/isKnockedBack";
            else if (isMovementInputLocked)
                blockedBy = "isMovementInputLocked";
            else if (speedAtSprintEnd < skidMinSpeed)
                blockedBy = "velocidade " + speedAtSprintEnd.ToString("0.0") + " < skidMinSpeed " + skidMinSpeed.ToString("0.0");

            if (blockedBy != null)
            {
                if (debugSkid) Debug.Log("[Skid] Bloqueado: " + blockedBy, this);
                EndSkidSlide();
                return;
            }

            lastSkidTime = Time.time;
            animator.SetTrigger(skidTriggerParameterHash);

            // Mantém IsSprinting=true no Animator mais 2 frames: o Animator avalia o trigger
            // enquanto ainda está no Sprint, e Sprint -> Locomotion não compete com Sprint -> Skid.
            skidAnimatorHoldFrames = 2;

            BeginSkidSlide();

            if (debugSkid) Debug.Log("[Skid] Trigger '" + skidTriggerParameterName + "' disparado.", this);
        }

        // ---- Deslize do Skid (desaceleração) ----

        private void BeginSkidSlide()
        {
            if (skidSlideActive || skidDeceleration <= 0f) return;

            skidSlideSpeed = lastSprintSpeed;
            skidSlideDirection = lastSprintDirection.sqrMagnitude > 0.01f
                ? lastSprintDirection
                : GetEightDirection(transform.forward);

            skidSlideActive = skidSlideSpeed > 0f && skidSlideDirection != Vector3.zero;

            if (skidSlideActive && debugSkid)
                Debug.Log("[Skid] Deslize iniciado: " + skidSlideSpeed.ToString("0.0") + " u/s, desaceleração " +
                          skidDeceleration.ToString("0.0") + " u/s²", this);
        }

        private void EndSkidSlide()
        {
            skidSlideActive = false;
            skidSlideSpeed = 0f;
            skidSlideDirection = Vector3.zero;
        }

        private bool ShouldAbortSkidSlide()
        {
            return isRolling || isKnockedBack || isJumping || isFalling ||
                   !isGrounded || isMovementInputLocked || moveInput.sqrMagnitude > 0.01f;
        }

        private void ApplySkidSlide()
        {
            if (rb == null || rb.isKinematic) return;

            skidSlideSpeed = Mathf.MoveTowards(skidSlideSpeed, 0f, skidDeceleration * Time.fixedDeltaTime);

            float currentY = rb.linearVelocity.y;
            if (!isJumping && currentY > 0f) currentY = 0f;

            rb.linearVelocity = new Vector3(
                skidSlideDirection.x * skidSlideSpeed,
                currentY,
                skidSlideDirection.z * skidSlideSpeed);

            if (skidSlideSpeed <= 0f) EndSkidSlide();
        }

        private bool HasAnimatorTriggerParameter(int parameterHash)
        {
            if (animator == null || animator.runtimeAnimatorController == null) return false;

            foreach (AnimatorControllerParameter parameter in animator.parameters)
                if (parameter.nameHash == parameterHash &&
                    parameter.type == AnimatorControllerParameterType.Trigger) return true;

            return false;
        }

        private Vector3 GetInputDirection()
        {
            if (moveInput.sqrMagnitude <= 0.01f) return Vector3.zero;

            if (!useCameraRelativeMovement)
                return new Vector3(moveInput.x, 0f, moveInput.y);

            if (cameraTransform == null && Camera.main != null)
                cameraTransform = Camera.main.transform;

            if (cameraTransform == null)
                return new Vector3(moveInput.x, 0f, moveInput.y);

            Vector3 camForward = cameraTransform.forward;
            Vector3 camRight = cameraTransform.right;

            camForward.y = 0f;
            camRight.y = 0f;

            camForward.Normalize();
            camRight.Normalize();

            return (camForward * moveInput.y + camRight * moveInput.x);
        }

        private void CheckGrounded()
        {
            if (capsuleCollider == null || rb == null)
            {
                isGrounded = rb != null && Mathf.Abs(rb.linearVelocity.y) < 0.01f;
                return;
            }

            Vector3 capsuleBottom = new Vector3(
                capsuleCollider.bounds.center.x,
                capsuleCollider.bounds.min.y + groundCheckSkinWidth,
                capsuleCollider.bounds.center.z
            );

            float checkRadius = capsuleCollider.radius * 0.9f;

            isGrounded = Physics.CheckSphere(capsuleBottom, checkRadius, groundAndRoofMask);

            if (isLanding && !isRolling) isGrounded = true;
        }

        private float CalculateDiscreteSpeed()
        {
            if (isMovementInputLocked) return 0f;
            if (isExhausted) return 0.5f;

            float inputMagnitude = moveInput.magnitude;

            if (inputMagnitude < walkThreshold) return 0f;
            if (inputMagnitude < runThreshold) return 0.5f;

            return 1f;
        }

        private float CalculatePhysicalSpeed()
        {
            if (isMovementInputLocked) return 0f;
            if (isExhausted) return walkSpeed * exhaustedSpeedMultiplier;

            if (currentAnimatorSpeed <= 0f) return 0f;

            if (isSprinting) return sprintSpeed;

            return currentAnimatorSpeed >= 1f ? runSpeed : walkSpeed;
        }

        private void UpdateAnimator()
        {
            if (animator == null) return;

            if (speedParameterHash == 0)
            {
                InitializeAnimator();
                if (speedParameterHash == 0) return;
            }

            currentAnimatorSpeed = CalculateDiscreteSpeed();
            currentPhysicalSpeed = CalculatePhysicalSpeed();

            animator.SetFloat(speedParameterHash, currentAnimatorSpeed);
            animator.SetBool(isGroundedParameterHash, isGrounded);
            animator.SetBool(isJumpingParameterHash, isJumping);
            animator.SetBool(isFallingParameterHash, isFalling);
            animator.SetBool(isLandingParameterHash, isLanding);
            animator.SetBool(isSprintingParameterHash, AnimatorSprintFlag);
            animator.SetBool(isExhaustedParameterHash, isExhausted);
        }

        private void ApplyMovement()
        {
            if (rb == null || rb.isKinematic) return;

            if (isMovementInputLocked)
            {
                rb.linearVelocity = new Vector3(0f, rb.linearVelocity.y, 0f);
                return;
            }

            float currentY = rb.linearVelocity.y;
            if (!isJumping && currentY > 0f) currentY = 0f;

            if (isExhausted)
            {
                Vector3 forwardMovement = transform.forward * currentPhysicalSpeed;
                rb.linearVelocity = new Vector3(forwardMovement.x, currentY, forwardMovement.z);
                return;
            }

            if (moveInput.sqrMagnitude <= 0.01f)
            {
                rb.linearVelocity = new Vector3(0f, currentY, 0f);
                return;
            }

            Vector3 inputDir = GetInputDirection();
            Vector3 eightDirection = GetEightDirection(inputDir);

            Vector3 movement = eightDirection * currentPhysicalSpeed;

            rb.linearVelocity = new Vector3(movement.x, currentY, movement.z);
        }

        private void ApplyRotation()
        {
            if (rb == null || rb.isKinematic || isMovementInputLocked || moveInput.sqrMagnitude <= 0.01f) return;

            Vector3 inputDir = GetInputDirection();
            Vector3 facingDirection = GetFacingDirection(inputDir);

            Quaternion targetRotation = Quaternion.LookRotation(facingDirection, Vector3.up);

            Quaternion newRotation = Quaternion.Slerp(rb.rotation, targetRotation, rotationSpeed * Time.fixedDeltaTime);
            rb.MoveRotation(newRotation);
        }

        // FACING retro (igual ao do Satanon): o movimento é sempre em 8 direções;
        // só a direção do olhar é filtrada pelo modo escolhido.
        private Vector3 GetFacingDirection(Vector3 inputDir)
        {
            Vector3 flat = inputDir;
            flat.y = 0f;
            if (flat.sqrMagnitude < 0.0001f) return transform.forward;
            flat.Normalize();

            switch (facingMode)
            {
                case PlayerFacingMode.Directions2:
                    // SUPER RETRO: só Este/Oeste. Movimento puramente vertical mantém o último facing.
                    if (Mathf.Abs(flat.x) < 0.01f) return transform.forward;
                    return flat.x > 0f ? Vector3.right : Vector3.left;

                case PlayerFacingMode.Directions6:
                    // RETRO: 6 direções — o Player NUNCA olha para Norte ou Sul.
                    // Cone vertical (±45° em torno de N/S) mantém o último facing.
                    float angle = Mathf.Atan2(flat.x, flat.z) * Mathf.Rad2Deg;
                    angle = (angle + 360f) % 360f;
                    if (angle <= 45f || angle >= 315f) return transform.forward;   // cone Norte
                    if (angle > 135f && angle < 225f) return transform.forward;    // cone Sul
                    return SnapToNearestFacing(flat, FacingDirections6);

                default:
                    // COMPLETO: 8 direções (rotação original).
                    return GetEightDirection(inputDir);
            }
        }

        // FACING: conjuntos de direções de olhar por modo (iguais aos do Satanon).
        private static readonly Vector3[] FacingDirections6 =
        {
            new Vector3(1f, 0f, 1f).normalized,
            new Vector3(1f, 0f, 0f),
            new Vector3(1f, 0f, -1f).normalized,
            new Vector3(-1f, 0f, -1f).normalized,
            new Vector3(-1f, 0f, 0f),
            new Vector3(-1f, 0f, 1f).normalized
        };

        private static Vector3 SnapToNearestFacing(Vector3 flatDirection, Vector3[] directions)
        {
            Vector3 best = directions[0];
            float bestDot = -2f;

            for (int i = 0; i < directions.Length; i++)
            {
                float dot = Vector3.Dot(flatDirection, directions[i]);
                if (dot > bestDot)
                {
                    bestDot = dot;
                    best = directions[i];
                }
            }

            return best;
        }

        private Vector3 GetEightDirection(Vector3 direction)
        {
            if (direction.sqrMagnitude <= 0.0001f) return Vector3.zero;

            float angle = Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg;
            angle = Mathf.Round(angle / 45f) * 45f;

            float radians = angle * Mathf.Deg2Rad;

            return new Vector3(Mathf.Sin(radians), 0f, Mathf.Cos(radians)).normalized;
        }

        public void TryStartJump()
        {
            if (isMovementInputLocked || !isGrounded || isJumping || isFalling || isRolling || isKnockedBack) return;

            if (isLanding)
            {
                isLanding = false;
                landingTimer = 0f;
            }

            StartJump();
        }

        private void StartJump()
        {
            if (rb == null || rb.isKinematic) return;

            float gravity = Mathf.Abs(Physics.gravity.y) * gravityScale;
            float jumpVelocity = Mathf.Sqrt(2f * gravity * jumpHeight);

            Vector3 velocity = rb.linearVelocity;
            velocity.y = jumpVelocity;
            rb.linearVelocity = velocity;

            isJumping = true;
            isFalling = false;
            isLanding = false;

            brain?.ConsumeJumpStamina();
        }

        private void UpdateJumpState()
        {
            if (rb == null || isLanding || isRolling) return;

            float verticalVelocity = rb.linearVelocity.y;

            if (isJumping && verticalVelocity < -0.01f)
            {
                isJumping = false;
                isFalling = true;
            }
            else if (!isJumping && !isFalling && !isGrounded && !isRolling && verticalVelocity < -0.1f)
            {
                isFalling = true;
            }
            else if (isFalling && isGrounded)
            {
                isFalling = false;
                isLanding = true;
                landingTimer = landingDuration;
            }
        }

        private void UpdateLandingState()
        {
            if (!isLanding) return;

            if (isRolling)
            {
                isLanding = false;
                landingTimer = 0f;
                return;
            }

            landingTimer -= Time.deltaTime;
            if (landingTimer <= 0f)
            {
                isLanding = false;
                landingTimer = 0f;
            }
        }

        private void ApplyJumpPhysics()
        {
            if (rb == null || rb.isKinematic || (!isJumping && !isFalling && !isLanding)) return;

            float gravity = Physics.gravity.y * gravityScale;

            if (isFalling && rb.linearVelocity.y < 0f)
                gravity *= fallingGravityMultiplier;

            Vector3 velocity = rb.linearVelocity;
            velocity.y += gravity * Time.fixedDeltaTime;

            if (velocity.y < -30f) velocity.y = -30f;

            rb.linearVelocity = velocity;
        }

        public void TryStartRoll()
        {
            if (isMovementInputLocked || isRolling || isKnockedBack || rollCooldownTimer > 0f || !isGrounded) return;

            rollBufferTimer = 0f;

            if (moveInput.sqrMagnitude < 0.01f)
            {
                Vector3 forwardDirection = transform.forward;
                rollDirection = GetEightDirection(forwardDirection);
            }
            else
            {
                Vector3 inputDir = GetInputDirection();
                rollDirection = GetEightDirection(inputDir);
            }

            StartRoll();
        }

        private void StartRoll()
        {
            isRolling = true;
            rollTimer = rollDuration;
            rollCooldownTimer = rollCooldown;
            rollAnimationReached = false;

            isJumping = false;
            isFalling = false;
            isLanding = false;
            landingTimer = 0f;

            brain?.ConsumeRollStamina();

            if (animator != null)
            {
                if (isJumpingParameterHash != 0) animator.SetBool(isJumpingParameterHash, false);
                if (isFallingParameterHash != 0) animator.SetBool(isFallingParameterHash, false);
                if (isLandingParameterHash != 0) animator.SetBool(isLandingParameterHash, false);

                if (isRollingParameterHash != 0) animator.SetTrigger(isRollingParameterHash);
            }
        }

        private void EndRoll()
        {
            isRolling = false;
            rollDirection = Vector3.zero;
        }

        private void UpdateRollCooldown()
        {
            if (rollCooldownTimer > 0f)
            {
                rollCooldownTimer -= Time.deltaTime;
                if (rollCooldownTimer <= 0f) rollCooldownTimer = 0f;
            }
        }

        private void UpdateRollBuffer()
        {
            if (rollBufferTimer > 0f)
            {
                rollBufferTimer -= Time.deltaTime;
                if (rollBufferTimer <= 0f) rollBufferTimer = 0f;

                if (isGrounded && rollBufferTimer > 0f)
                    TryStartRoll();
            }
        }

        private void UpdateRollTimer()
        {
            if (!isRolling) return;

            // O movimento do Roll termina com a ANIMAÇÃO de Roll (e não só no timer fixo):
            // se rollDuration era maior que o clip, o Player continuava a deslizar
            // depois de a animação já ter terminado.
            if (rollStateHash != 0 && animator != null && animator.runtimeAnimatorController != null)
            {
                AnimatorStateInfo rollInfo = animator.GetCurrentAnimatorStateInfo(0);
                bool inRollState = rollInfo.shortNameHash == rollStateHash;

                if (!rollAnimationReached)
                {
                    if (inRollState) rollAnimationReached = true;
                }
                else if (!inRollState)
                {
                    // A animação de Roll foi interrompida — o movimento também para.
                    EndRoll();
                    return;
                }
                else if (rollInfo.normalizedTime >= rollEndNormalizedTime)
                {
                    // A animação de Roll terminou — o movimento também para.
                    EndRoll();
                    return;
                }
            }

            rollTimer -= Time.deltaTime;
            if (rollTimer <= 0f) EndRoll();
        }

        private void ApplyRollMovement()
        {
            if (rb == null || rb.isKinematic) return;

            float verticalVelocity = rb.linearVelocity.y;
            rb.linearVelocity = new Vector3(rollDirection.x * rollSpeed, verticalVelocity, rollDirection.z * rollSpeed);
        }

        public void SetExhausted(bool exhausted)
        {
            isExhausted = exhausted;

            if (animator != null && isExhaustedParameterHash != 0)
                animator.SetBool(isExhaustedParameterHash, isExhausted);
        }

        public void ApplyKnockback()
        {
            if (rb == null) return;

            knockbackDirection = GetEightDirection(-transform.forward);
            if (knockbackDirection == Vector3.zero) knockbackDirection = -transform.forward;

            currentKnockbackMaxSpeed = knockbackSpeed;
            currentKnockbackMaxDuration = knockbackDuration;

            isKnockedBack = true;
            knockbackTimer = knockbackDuration;

            isRolling = false;
            isJumping = false;
            isFalling = false;
            isLanding = false;
            landingTimer = 0f;
        }

        /// <summary>
        /// Empurra o Player para longe do Zakar. Combos usam um perfil forte;
        /// Kick usa um perfil ligeiro. Ataques simples não chamam este método.
        /// </summary>
        /// <summary>Força do recuo causado por um golpe do Zakar: Normal (Attack_01/02/03,
        /// leve), Combo (forte — reposiciona para a Zona Média) ou Kick (knockdown).
        /// </summary>
        public enum ZakarRecoilStrength { Normal, Combo, Kick }

        public void ApplyZakarAttackRecoil(Vector3 attackerPosition, ZakarRecoilStrength strength)
        {
            if (rb == null || rb.isKinematic) return;

            Vector3 dir = transform.position - attackerPosition;
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.001f) dir = -transform.forward;
            else dir.Normalize();

            knockbackDirection = GetEightDirection(dir);
            if (knockbackDirection == Vector3.zero) knockbackDirection = dir;

            switch (strength)
            {
                case ZakarRecoilStrength.Combo:
                    currentKnockbackMaxSpeed = zakarComboRecoilSpeed;
                    currentKnockbackMaxDuration = zakarComboRecoilDuration;
                    break;
                case ZakarRecoilStrength.Kick:
                    currentKnockbackMaxSpeed = zakarKickRecoilSpeed;
                    currentKnockbackMaxDuration = zakarKickRecoilDuration;
                    break;
                default: // Normal
                    currentKnockbackMaxSpeed = zakarNormalRecoilSpeed;
                    currentKnockbackMaxDuration = zakarNormalRecoilDuration;
                    break;
            }
            knockbackTimer = currentKnockbackMaxDuration;
            isKnockedBack = true;

            isRolling = false;
            isJumping = false;
            isFalling = false;
            isLanding = false;
            landingTimer = 0f;
        }

        public void ApplyBlockRecoil(Vector3 attackerPosition)
        {
            if (rb == null) return;

            Vector3 dir = transform.position - attackerPosition;
            dir.y = 0f;

            if (dir.sqrMagnitude < 0.001f) dir = -transform.forward;
            else dir.Normalize();

            knockbackDirection = GetEightDirection(dir);
            if (knockbackDirection == Vector3.zero) knockbackDirection = dir;

            currentKnockbackMaxSpeed = blockRecoilSpeed;
            currentKnockbackMaxDuration = blockRecoilDuration;

            isKnockedBack = true;
            knockbackTimer = blockRecoilDuration;

            isRolling = false;
            isJumping = false;
            isFalling = false;
            isLanding = false;
            landingTimer = 0f;
        }

        /// <summary>
        /// Empurrão leve do Clash: empurra o Player para longe do enemy com quem fez Clash,
        /// separando os dois lutadores (evita ficarem colados). Reusa o estado de knockback
        /// com a velocidade/duração próprias do Clash (Clash Pushback Settings).
        /// </summary>
        public void ApplyClashPushback(Vector3 opponentPosition)
        {
            if (rb == null) return;

            Vector3 dir = transform.position - opponentPosition;
            dir.y = 0f;

            if (dir.sqrMagnitude < 0.001f) dir = -transform.forward;
            else dir.Normalize();

            knockbackDirection = GetEightDirection(dir);
            if (knockbackDirection == Vector3.zero) knockbackDirection = dir;

            currentKnockbackMaxSpeed = clashPushbackSpeed;
            currentKnockbackMaxDuration = clashPushbackDuration;

            isKnockedBack = true;
            knockbackTimer = clashPushbackDuration;

            isRolling = false;
            isJumping = false;
            isFalling = false;
            isLanding = false;
            landingTimer = 0f;
        }

        private void UpdateKnockbackTimer()
        {
            if (!isKnockedBack) return;

            knockbackTimer -= Time.deltaTime;
            if (knockbackTimer <= 0f) EndKnockback();
        }

        private void EndKnockback()
        {
            isKnockedBack = false;
            knockbackDirection = Vector3.zero;
        }

        private void ApplyKnockbackMovement()
        {
            if (rb == null || rb.isKinematic) return;

            float remainingRatio = Mathf.Clamp01(knockbackTimer / currentKnockbackMaxDuration);
            float currentSpeed = currentKnockbackMaxSpeed * remainingRatio;

            float verticalVelocity = rb.linearVelocity.y;
            rb.linearVelocity = new Vector3(knockbackDirection.x * currentSpeed, verticalVelocity, knockbackDirection.z * currentSpeed);
        }

        private void OnMovePerformed(InputAction.CallbackContext context)
        {
            if (!isActive || Time.timeScale <= 0f) return;
            moveInput = context.ReadValue<Vector2>();
        }

        private void OnMoveCanceled(InputAction.CallbackContext context)
        {
            if (!isActive) return;
            moveInput = Vector2.zero;
        }

        private void OnJumpPerformed(InputAction.CallbackContext context)
        {
            if (!isActive || !isInitialized || Time.timeScale <= 0f) return;
            TryStartJump();
        }

        private void OnJumpCanceled(InputAction.CallbackContext context) { }

        private void OnSprintPerformed(InputAction.CallbackContext context)
        {
            if (debugSprint) Debug.Log("[Movement] Input Sprint: performed", this);

            if (!isActive || !isInitialized || Time.timeScale <= 0f) return;
            sprintInputPressed = true;
        }

        private void OnSprintCanceled(InputAction.CallbackContext context)
        {
            if (debugSprint) Debug.Log("[Movement] Input Sprint: canceled", this);

            sprintInputPressed = false;
        }

        private void OnRollPerformed(InputAction.CallbackContext context)
        {
            if (!isActive || !isInitialized || Time.timeScale <= 0f) return;
            rollBufferTimer = rollInputBufferTime;
            TryStartRoll();
        }

        private void OnRollCanceled(InputAction.CallbackContext context) { }

        private void OnDestroy()
        {
            if (ghostTrail != null) ghostTrail.StopGhostTrail();
            if (inputActions == null) return;

            inputActions.Player.Move.performed -= OnMovePerformed;
            inputActions.Player.Move.canceled -= OnMoveCanceled;

            inputActions.Player.Jump.performed -= OnJumpPerformed;
            inputActions.Player.Jump.canceled -= OnJumpCanceled;

            inputActions.Player.Sprint.performed -= OnSprintPerformed;
            inputActions.Player.Sprint.canceled -= OnSprintCanceled;

            inputActions.Player.Roll.performed -= OnRollPerformed;
            inputActions.Player.Roll.canceled -= OnRollCanceled;

            ForceRemoveRollCollisionExclusion();

            inputActions.Disable();
            inputActions.Dispose();
        }
    }
}