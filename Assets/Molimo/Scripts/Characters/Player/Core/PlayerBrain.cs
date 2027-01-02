using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace MolimoByLulucaGameDev
{

    public class PlayerBrain : MonoBehaviour
    {

        [Header("Player Systems")]
        [SerializeField] private PlayerMovement movementState;
        [SerializeField] private PlayerCombat combatState;
        [SerializeField] private PlayerHealth healthState;
        [SerializeField] private Animator animator;
        [SerializeField] private PlayerWeaponEquipment weaponEquip;

        [Tooltip("service central of detection of surface (ground/roof).")]
        [SerializeField] private PlayerSurfaceProbe surfaceProbe;

        [Header("Combat State")]
        [SerializeField] private bool isInCombat = false;

        [Header("Brain Status")]
        [SerializeField] private bool isAlive = true;
        [SerializeField] private bool isKnockedDown = false;

        [Header("Knockdown Safety")]
        [Tooltip("time limit of safety is force the recovery of the Knockdown caso the animation stalls.")]
        [SerializeField] private float knockdownSafetyDuration = 4f;
        private float knockdownSafetyTimer = 0f;

        [Header("Knockdown Animation")]
        [Tooltip("amount of animations of Knockdown in the Animator Controller.")]
        [SerializeField] private int knockdownVariantCount = 2;
        private int lastKnockdownVariant = 0;
        // Número acumulado de knockdowns: 1.º larga a espada; 2.º larga o escudo.
        private int knockdownCount = 0;

        [Header("Wake Up (Prologue)")]
        [Tooltip("duration of the sequence of wake (seconds). " +
                 "during this time the MovementState remains totalmente inativo.")]
        [SerializeField] private float wakeUpDuration = 1f;

        [Tooltip("when the wake, the Player remains with movement liberado. " +
                 "if false, continues locked until other call.")]
        [SerializeField] private bool unlockMovementAfterWake = true;

        [Tooltip("Nome of the state Idle in the Animator Controller (layer 0). " +
                 "the Player only is desbloqueado when the Animator enter neste state after the Wake.")]
        [SerializeField] private string wakeIdleStateName = "Idle";

        [Tooltip("time maximum (seconds) to the wait of the transition is Idle after the Wake. " +
                 "Fallback of safety caso the Animator not chegue there.")]
        [SerializeField] private float wakeIdleMaxWait = 3f;

        [Tooltip("if true, the Brain starts 'adormecido' and the MovementState " +
                 "not funciona until BeginWakeUpSequence() end. " +
                 "Deixa disabled in the fluxo normal of jogo.")]
        [SerializeField] private bool startAsleep = false;

        private int sleepParameterHash;
        private int wakeParameterHash;
        private bool hasSleepParameter = false;
        private bool hasWakeParameter = false;

        private bool _isAwakened = true;

        private bool isWakingUp = false;

        [Header("Movement Lock")]
        [SerializeField] private float reviveLockDuration = 1f;

        private bool isMovementLocked = false;
        private float movementLockTimer = 0f;

        // Freeze total (movimento + animação), reservado para sequências que o exigem.
        private bool isFrozen = false;

        // Freeze apenas horizontal: mantém o Player no lugar, mas permite animações de combate/escudo.
        private bool isMovementFrozen = false;
        private bool legacyMovementFrozen;
        private readonly Dictionary<EntityId, Object> movementFreezeOwners = new Dictionary<EntityId, Object>();
        private RigidbodyConstraints movementFreezeOriginalConstraints;
        private bool legacyMovementInputLocked;
        private bool wakeUpHoldLock;
        private readonly Dictionary<EntityId, Object> movementLockOwners = new Dictionary<EntityId, Object>();

        private Rigidbody playerRigidbody;

        private int deathTriggerHash;
        private int respawnTriggerHash;
        private int knockdownParameterHash;

        private bool hasKnockdownParameter = false;

        public bool IsAlive => isAlive;
        public bool IsInCombat => isInCombat;
        public bool IsKnockedDown => isKnockedDown;
        public bool IsMovementLocked => isMovementLocked;
        /// <summary>Estado de movimento do Player (usado para o recuo de block, knockdown, etc.).</summary>
        public PlayerMovement MovementState => movementState;

        public bool IsExhausted => (movementState != null && movementState.IsExhausted);
        public bool IsSprinting => (movementState != null && movementState.IsSprinting);
        public bool IsGrounded => (movementState != null && movementState.IsGrounded);
        public Rigidbody PlayerRigidbody => playerRigidbody;

        public bool IsWakingUp => isWakingUp;
        public bool IsAwakened => _isAwakened;

        public PlayerSurfaceProbe PlayerSurfaceProbe => surfaceProbe;
        public bool IsOnRoof => surfaceProbe != null && surfaceProbe.IsOnRoof;
        public bool IsOnGround => surfaceProbe != null && surfaceProbe.IsOnGround;
        public float AltitudeToGround => surfaceProbe != null ? surfaceProbe.AltitudeToGround : Mathf.Infinity;

        public float currentHealth => (healthState != null ? healthState.CurrentHealth : 0f);
        public float maxHealth => (healthState != null ? healthState.MaxHealth : 100f);
        public float stamina => (healthState != null ? healthState.CurrentStamina : 0f);
        public float maxStamina => (healthState != null ? healthState.MaxStamina : 100f);
        public float currentRage => (healthState != null ? healthState.CurrentRage : 0f);
        public float maxRage => (healthState != null ? healthState.MaxRage : 100f);

        private void Awake()
        {
            playerRigidbody = GetComponent<Rigidbody>();

            if (movementState == null) movementState = GetComponent<PlayerMovement>();
            if (combatState == null) combatState = GetComponent<PlayerCombat>();
            if (healthState == null) healthState = GetComponent<PlayerHealth>();
            if (animator == null) animator = GetComponent<Animator>();

            if (weaponEquip == null) weaponEquip = GetComponent<PlayerWeaponEquipment>();
            if (weaponEquip == null) weaponEquip = GetComponentInChildren<PlayerWeaponEquipment>();

            if (surfaceProbe == null) surfaceProbe = GetComponent<PlayerSurfaceProbe>();
            if (surfaceProbe == null) surfaceProbe = GetComponentInChildren<PlayerSurfaceProbe>();

            deathTriggerHash = Animator.StringToHash("Death");
            respawnTriggerHash = Animator.StringToHash("Respawn");
            knockdownParameterHash = Animator.StringToHash("Knockdown");
            sleepParameterHash = Animator.StringToHash("Sleep");
            wakeParameterHash = Animator.StringToHash("Wake");

            _isAwakened = !startAsleep;

            ValidateKnockdownParameter();
            ValidateSleepWakeParameters();
        }

        private void ValidateKnockdownParameter()
        {
            hasKnockdownParameter = false;

            if (animator == null) return;

            foreach (AnimatorControllerParameter parameter in animator.parameters)
            {
                if (parameter.nameHash == knockdownParameterHash)
                {
                    if (parameter.type == AnimatorControllerParameterType.Int)
                        hasKnockdownParameter = true;
                    return;
                }
            }
        }

        private void ValidateSleepWakeParameters()
        {
            hasSleepParameter = false;
            hasWakeParameter = false;

            if (animator == null) return;

            foreach (AnimatorControllerParameter parameter in animator.parameters)
            {
                if (parameter.nameHash == sleepParameterHash)
                {
                    if (parameter.type == AnimatorControllerParameterType.Bool)
                        hasSleepParameter = true;
                }
                else if (parameter.nameHash == wakeParameterHash)
                {
                    if (parameter.type == AnimatorControllerParameterType.Bool)
                        hasWakeParameter = true;
                }
            }
        }

        private void Start()
        {
            InitializePlayerSystems();

            if (isAlive && _isAwakened) ActivateAllSystems();
        }

        // Registo estático: referência global ao Player, fiável entre cenas
        // (o Player vive na Core e os inimigos nas Level_xx) — resolve o problema
        // de FindAnyObjectByType/FindWithTag falharem através do limite de cena.
        public static PlayerBrain Instance { get; private set; }

        private void OnEnable()
        {
            Instance = this;
            if (isAlive && _isAwakened) ActivateAllSystems();
        }

        private void OnDisable()
        {
            if (Instance == this) Instance = null;
            movementLockOwners.Clear();
            movementFreezeOwners.Clear();
            legacyMovementInputLocked = false;
            legacyMovementFrozen = false;
            if (isMovementFrozen) RefreshMovementFreezeState();
            RefreshMovementInputLock();
            DeactivateAllSystems();
        }

        private void Update()
        {
            bool freezeOwnersChanged = PruneInactiveMovementOwners(movementFreezeOwners, "freeze");
            bool lockOwnersChanged = PruneInactiveMovementOwners(movementLockOwners, "input lock");
            if (freezeOwnersChanged) RefreshMovementFreezeState();
            else if (lockOwnersChanged) RefreshMovementInputLock();

            if (healthState != null) healthState.TickHealth();

            if (isKnockedDown)
            {
                knockdownSafetyTimer -= Time.deltaTime;
                if (knockdownSafetyTimer <= 0f)
                {
                    EndKnockdown();
                }
            }

            if (isMovementLocked)
            {
                movementLockTimer -= Time.deltaTime;
                if (movementLockTimer <= 0f) EndMovementLock();
            }

            if (!isAlive) return;

            if (_isAwakened && movementState != null && movementState.IsActive)
                movementState.TickMovement();

            if (combatState != null) combatState.TickCombat();
        }

        private void FixedUpdate()
        {
            if (!isAlive) return;

            if (isWakingUp && playerRigidbody != null && !playerRigidbody.isKinematic)
            {
                Vector3 v = playerRigidbody.linearVelocity;
                v.x = 0f;
                v.z = 0f;
                playerRigidbody.linearVelocity = v;
            }

            if (_isAwakened && movementState != null && movementState.IsActive)
                movementState.TickPhysics();

            if (combatState != null) combatState.TickCombatPhysics();
            if (combatState != null) combatState.TickCombatLatePhysics();
        }

        private void InitializePlayerSystems()
        {
            if (playerRigidbody != null)
            {
                if (movementState != null) movementState.Initialize(this, playerRigidbody);
                if (combatState != null) combatState.Initialize(this, playerRigidbody);
                if (healthState != null) healthState.Initialize(this);
            }
        }

        public void ActivateAllSystems()
        {

            if (!_isAwakened) return;

            if (movementState != null && movementState.IsInitialized)
                movementState.SetActive(true);
        }

        public void DeactivateAllSystems()
        {
            if (movementState != null) movementState.SetActive(false);

            if (playerRigidbody != null && !playerRigidbody.isKinematic)
            {
                playerRigidbody.linearVelocity = Vector3.zero;
                playerRigidbody.angularVelocity = Vector3.zero;
            }
        }

        private void StartMovementLock(float duration)
        {
            isMovementLocked = true;
            movementLockTimer = Mathf.Max(0f, duration);
            RefreshMovementInputLock();
        }

        private void EndMovementLock()
        {
            isMovementLocked = false;
            movementLockTimer = 0f;
            RefreshMovementInputLock();
        }

        public void SetFrozen(bool frozen)
        {
            if (isFrozen == frozen) return;
            isFrozen = frozen;
            if (frozen)
            {
                RefreshMovementInputLock();
                if (playerRigidbody != null && !playerRigidbody.isKinematic)
                {
                    playerRigidbody.linearVelocity = Vector3.zero;
                    playerRigidbody.angularVelocity = Vector3.zero;
                }
                if (animator != null) animator.speed = 0f;
            }
            else
            {
                if (animator != null) animator.speed = 1f;
                RefreshMovementInputLock();
            }
        }

        public void SetMovementFrozen(bool frozen)
        {
            legacyMovementFrozen = frozen;
            RefreshMovementFreezeState();
        }

        public void SetMovementFrozen(bool frozen, Object owner)
        {
            if (owner == null) return;
            EntityId ownerId = owner.GetEntityId();
            if (frozen) movementFreezeOwners[ownerId] = owner;
            else movementFreezeOwners.Remove(ownerId);
            RefreshMovementFreezeState();
        }

        private void RefreshMovementFreezeState()
        {
            bool shouldFreeze = legacyMovementFrozen || movementFreezeOwners.Count > 0;
            if (isMovementFrozen == shouldFreeze)
            {
                RefreshMovementInputLock();
                return;
            }

            isMovementFrozen = shouldFreeze;
            if (playerRigidbody != null)
            {
                if (shouldFreeze)
                {
                    movementFreezeOriginalConstraints = playerRigidbody.constraints;
                    playerRigidbody.constraints = movementFreezeOriginalConstraints |
                        RigidbodyConstraints.FreezePositionX | RigidbodyConstraints.FreezePositionZ;
                    if (!playerRigidbody.isKinematic)
                    {
                        Vector3 velocity = playerRigidbody.linearVelocity;
                        velocity.x = 0f;
                        velocity.z = 0f;
                        playerRigidbody.linearVelocity = velocity;
                        playerRigidbody.angularVelocity = Vector3.zero;
                    }
                }
                else
                {
                    playerRigidbody.constraints = movementFreezeOriginalConstraints;
                    if (!playerRigidbody.isKinematic)
                    {
                        Vector3 velocity = playerRigidbody.linearVelocity;
                        velocity.x = 0f;
                        velocity.z = 0f;
                        playerRigidbody.linearVelocity = velocity;
                        playerRigidbody.angularVelocity = Vector3.zero;
                    }
                }
            }
            RefreshMovementInputLock();
        }

        public void AcquireMovementInputLock(Object owner)
        {
            if (owner == null) return;
            movementLockOwners[owner.GetEntityId()] = owner;
            RefreshMovementInputLock();
        }

        public void ReleaseMovementInputLock(Object owner)
        {
            if (owner == null) return;
            movementLockOwners.Remove(owner.GetEntityId());
            RefreshMovementInputLock();
        }

        private bool PruneInactiveMovementOwners(Dictionary<EntityId, Object> owners, string lockType)
        {
            List<EntityId> staleOwners = null;
            foreach (KeyValuePair<EntityId, Object> pair in owners)
            {
                Object owner = pair.Value;
                bool inactive = owner == null || (owner is Behaviour behaviour && !behaviour.isActiveAndEnabled);
                if (!inactive) continue;
                if (staleOwners == null) staleOwners = new List<EntityId>();
                staleOwners.Add(pair.Key);
                string ownerDescription = owner != null ? owner.GetType().Name + " (" + owner.name + ")" : "destroyed owner";
                Debug.LogWarning("[PlayerBrain] Stale movement " + lockType + " released automatically: " + ownerDescription + ".", this);
            }

            if (staleOwners == null) return false;
            for (int i = 0; i < staleOwners.Count; i++) owners.Remove(staleOwners[i]);
            return staleOwners.Count > 0;
        }

        private void RefreshMovementInputLock()
        {
            bool shouldLock = !isAlive || isKnockedDown || isMovementLocked ||
                             isMovementFrozen || isFrozen || isWakingUp || !_isAwakened ||
                             wakeUpHoldLock || legacyMovementInputLocked || movementLockOwners.Count > 0;
            if (movementState != null)
                movementState.SetMovementInputLocked(shouldLock);
        }

        public void PrepareWakeUpHandoff()
        {
            _isAwakened = false;
            RefreshMovementInputLock();

            if (movementState != null)
                movementState.SetActive(false);

            if (playerRigidbody != null && !playerRigidbody.isKinematic)
            {
                playerRigidbody.linearVelocity = Vector3.zero;
                playerRigidbody.angularVelocity = Vector3.zero;
            }
        }

        public void BeginWakeUpSequence()
        {
            if (isWakingUp) return;
            if (!isAlive) return;

            isWakingUp = true;
            wakeUpHoldLock = true;

            _isAwakened = false;
            if (movementState != null) movementState.SetActive(false);

            RefreshMovementInputLock();

            if (animator != null)
            {
                if (hasSleepParameter) animator.SetBool(sleepParameterHash, true);
                if (hasWakeParameter) animator.SetBool(wakeParameterHash, false);
            }

            StartCoroutine(WakeUpRoutine());
        }

        private IEnumerator WakeUpRoutine()
        {

            yield return new WaitForSeconds(wakeUpDuration);

            if (animator != null)
            {
                if (hasSleepParameter) animator.SetBool(sleepParameterHash, false);
                if (hasWakeParameter) animator.SetBool(wakeParameterHash, true);
            }

            yield return WaitForIdleState();

            isWakingUp = false;

            _isAwakened = true;

            if (movementState != null && movementState.IsInitialized)
                movementState.SetActive(true);

            wakeUpHoldLock = !unlockMovementAfterWake;
            RefreshMovementInputLock();
        }

        private IEnumerator WaitForIdleState()
        {
            if (animator == null) yield break;

            yield return null;

            int idleHash = Animator.StringToHash(wakeIdleStateName);
            float timer = 0f;

            while (timer < wakeIdleMaxWait)
            {
                AnimatorStateInfo state = animator.GetCurrentAnimatorStateInfo(0);

                if (state.shortNameHash == idleHash || state.fullPathHash == idleHash)
                    yield break;

                timer += Time.deltaTime;
                yield return null;
            }
        }

        private int RollKnockdownVariant()
        {
            if (knockdownVariantCount <= 1)
            {
                lastKnockdownVariant = 1;
                return 1;
            }

            int variant;
            do
            {
                variant = Random.Range(1, knockdownVariantCount + 1);
            }
            while (variant == lastKnockdownVariant);

            lastKnockdownVariant = variant;
            return variant;
        }

        public void TriggerKnockdown()
        {
            if (!isAlive || isKnockedDown) return;

            isKnockedDown = true;
            knockdownSafetyTimer = knockdownSafetyDuration;

            if (movementState != null) movementState.ApplyKnockback();
            RefreshMovementInputLock();

            // Penalização progressiva: o primeiro KD larga só a espada;
            // o segundo larga o escudo. Knockdowns seguintes não largam mais equipamento.
            knockdownCount++;
            if (weaponEquip != null)
            {
                if (knockdownCount == 1)
                    weaponEquip.DropSwordOnly();
                else if (knockdownCount == 2)
                    weaponEquip.DropShield();
            }

            if (animator != null && hasKnockdownParameter)
            {
                int variant = RollKnockdownVariant();
                animator.SetInteger(knockdownParameterHash, variant);
            }
        }

        public void EndKnockdown()
        {
            if (!isKnockedDown) return;

            isKnockedDown = false;
            knockdownSafetyTimer = 0f;

            if (animator != null && hasKnockdownParameter)
                animator.SetInteger(knockdownParameterHash, 0);

            if (movementState != null)
            {
                if (!movementState.IsActive && _isAwakened) movementState.SetActive(true);
                if (movementState.IsSuspended) movementState.SetSuspended(false);
            }

            RefreshMovementInputLock();
        }

        public void Die(bool dropWeapon = false)
        {
            if (!isAlive) return;

            if (isKnockedDown) EndKnockdown();

            if (isMovementLocked)
            {
                isMovementLocked = false;
                movementLockTimer = 0f;
            }

            isAlive = false;

            if (playerRigidbody != null)
            {
                if (!playerRigidbody.isKinematic)
                {
                    playerRigidbody.linearVelocity = Vector3.zero;
                    playerRigidbody.angularVelocity = Vector3.zero;
                }
                playerRigidbody.isKinematic = true;
            }

            DeactivateAllSystems();

            if (dropWeapon && weaponEquip != null) weaponEquip.DropWeapon();

            RefreshMovementInputLock();
            if (animator != null) animator.SetTrigger(deathTriggerHash);
        }

        public void Revive()
        {
            if (isAlive) return;

            isAlive = true;

            if (healthState != null) healthState.ResetToFull();

            if (playerRigidbody != null)
            {
                playerRigidbody.isKinematic = false;
                playerRigidbody.linearVelocity = Vector3.zero;
                playerRigidbody.angularVelocity = Vector3.zero;
            }

            StartMovementLock(reviveLockDuration);

            if (animator != null)
            {
                animator.ResetTrigger(respawnTriggerHash);
                animator.SetTrigger(respawnTriggerHash);
            }

            if (_isAwakened) ActivateAllSystems();
        }

        public void ReviveAt(Vector3 position, Quaternion rotation)
        {
            if (isAlive) return;

            isAlive = true;

            if (healthState != null) healthState.ResetToFull();

            if (playerRigidbody != null)
            {
                playerRigidbody.isKinematic = false;
                playerRigidbody.linearVelocity = Vector3.zero;
                playerRigidbody.angularVelocity = Vector3.zero;
            }

            ApplyPhysicsSafeTeleport(position, rotation);

            StartMovementLock(reviveLockDuration);

            if (animator != null)
            {
                animator.ResetTrigger(respawnTriggerHash);
                animator.SetTrigger(respawnTriggerHash);
            }

            if (_isAwakened) ActivateAllSystems();
        }

        public void OnWeaponEquipped()
        {
            isInCombat = true;
            if (combatState != null) combatState.SetHasWeapon(true);
        }

        public void OnWeaponUnequipped()
        {
            isInCombat = false;
            if (combatState != null) combatState.SetHasWeapon(false);
        }

        public void OnShieldEquipped()
        {
            if (combatState != null) combatState.SetHasShield(true);
        }

        public void OnShieldUnequipped()
        {
            if (combatState != null) combatState.SetHasShield(false);
        }

        public void SetExhausted(bool exhausted)
        {
            if (movementState != null) movementState.SetExhausted(exhausted);
        }

        /// <summary>Compatibilidade com sistemas antigos; novos sistemas devem usar Acquire/Release.</summary>
        public void SetMovementInputLocked(bool locked)
        {
            legacyMovementInputLocked = locked;
            if (!locked) wakeUpHoldLock = false;
            RefreshMovementInputLock();
        }

        public void ConsumeJumpStamina()
        {
            if (healthState != null) healthState.ConsumeStamina(healthState.JumpStaminaCost);
        }

        public void ConsumeRollStamina()
        {
            if (healthState != null) healthState.ConsumeStamina(healthState.RollStaminaCost);
        }

        public void ConsumeSprintStamina(float deltaTime)
        {
            if (healthState != null)
                healthState.ConsumeStamina(healthState.SprintStaminaCostPerSecond * deltaTime);
        }

        public void ConsumeBlockStamina()
        {
            if (healthState != null) healthState.ConsumeStamina(healthState.BlockStaminaCost);
        }

        public PlayerMovement GetMovementState() => movementState;

        public PlayerCombat GetCombatState() => combatState;

        public PlayerHealth GetHealthState() => healthState;

        public void RespawnFromAbyss(Vector3 position, Quaternion rotation)
        {
            if (!isAlive) return;

            ApplyPhysicsSafeTeleport(position, rotation);
        }

        private void ApplyPhysicsSafeTeleport(Vector3 position, Quaternion rotation)
        {
            if (movementState != null) movementState.ResetMotionStateForTeleport();

            if (isKnockedDown) EndKnockdown();

            if (playerRigidbody != null)
            {
                bool wasKinematic = playerRigidbody.isKinematic;
                RigidbodyInterpolation originalInterpolation = playerRigidbody.interpolation;

                playerRigidbody.interpolation = RigidbodyInterpolation.None;
                playerRigidbody.isKinematic = true;

                playerRigidbody.position = position;
                playerRigidbody.rotation = rotation;

                playerRigidbody.linearVelocity = Vector3.zero;
                playerRigidbody.angularVelocity = Vector3.zero;

                Physics.SyncTransforms();

                StartCoroutine(RestorePhysicsAfterTeleport(wasKinematic, originalInterpolation));
            }
            else
            {
                transform.SetPositionAndRotation(position, rotation);
                Physics.SyncTransforms();
            }
        }

        private IEnumerator RestorePhysicsAfterTeleport(bool wasKinematic, RigidbodyInterpolation interpolation)
        {
            yield return new WaitForFixedUpdate();

            if (playerRigidbody != null)
            {
                playerRigidbody.isKinematic = wasKinematic;
                playerRigidbody.interpolation = interpolation;
            }
        }
    }
}
