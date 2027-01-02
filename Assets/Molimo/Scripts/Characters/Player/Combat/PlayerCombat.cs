using UnityEngine;
using UnityEngine.InputSystem;

namespace MolimoByLulucaGameDev
{

    public class PlayerCombat : MonoBehaviour, IClashInterruptible
    {

        [System.Serializable]

        public struct StepForwardData
        {
            public float speed;
            public float duration;
            public float delay;
            public float Displacement => speed * duration;
        }

        private enum AttackStage
        {
            None = 0,
            Attack1 = 1,
            Attack2 = 2,
            Combo1 = 3,
            Combo2 = 4,
            Combo3 = 5,
            Combo4 = 6,
            Combo5 = 7,
            Combo6 = 8
        }

        [Header("Progressão / Combo 04")]
        [Tooltip("Fonte de verdade do XP e do desbloqueio do segundo combo (K_Combo04_1/2/3).\n" +
                 "Resolve-se automaticamente se ficar vazio.")]
        [SerializeField] private PlayerProgression progression;

        [Header("Animation")]
        [SerializeField] private Animator animator;

        [Header("Parameter Names")]
        [SerializeField] private string isAttackingParameterName = "IsAttacking";
        [SerializeField] private string attack1TriggerName = "Attack1";
        [SerializeField] private string attack2TriggerName = "Attack2";
        [SerializeField] private string comboTriggerName = "Combo";
        [Tooltip("Trigger de ENTRADA direta no Combo04 (K_Combo04_1) a partir de Idle/Move — " +
                 "usado quando há carga de barra cheia, substituindo o Combo01.")]
        [SerializeField] private string combo04TriggerName = "Combo04";
        [Tooltip("Nome of the state of locomotion (Base Layer) used when the attack is cancelado.")]
        [SerializeField] private string locomotionStateName = "Locomotion";

        [Header("Combo / Input Buffer")]
        [Tooltip("time (s) that the click done before of the window open remains guardado. " +
                 "when the window opens, the click is consumido if still is valid.")]
        [SerializeField] private float inputBufferDuration = 0.35f;

        [Tooltip("FAILSAFE: force the end of the attack stuck (evento esquecido num clip). " +
                 "never smaller that the clip more longo.")]
        [SerializeField] private float attackSafetyTimeout = 4f;

        [Header("Anti Button-Mashing")]
        [SerializeField] private bool enableAntiMash = true;

        [Tooltip("the click done less of X seconds after of the previous conta the 'fast'. " +
                 "if the your ritmo of esmagar is more lento, rises this value.")]
        [SerializeField] private float mashMaxClickInterval = 0.4f;

        [Tooltip("the click done in the primeiros X seconds of the hit (still in the start of the animation) " +
                 "also conta the 'fast'.")]
        [SerializeField] private float mashEarlyClickTime = 0.2f;

        [Tooltip("in the. of clicks 'fast' consecutive is enable the lock. " +
                 "2 = bloqueia in the 3º click (the 1º never conta).")]
        [SerializeField] private int mashStrikesToLock = 2;

        [Tooltip("writes in the Console the interval, the strikes and the state of the lock the each click. " +
                 "Desliga when is afinado.")]
        [SerializeField] private bool debugAntiMash = true;

        [Tooltip("duration (s) of the lock anti-mash after the its activation. " +
                 "clicks during the lock are ignorados and not prolongam the prazo.")]
        [SerializeField] private float mashReleaseDelay = 0.6f;

        [Tooltip("if active, the attack in curso also is cut when the mashing is detected.")]
        [SerializeField] private bool cancelCurrentAttackOnMash = false;

        public event System.Action OnMashPenalty;

        private float lastAttackClickTime = -999f;
        private int rapidClickCount = 0;
        private bool mashLockActive = false;
        private float mashLockEndTime = 0f;

        [Header("Movement Lock")]
        [Tooltip("if active, the movement remains locked during all the attack (until when the end/cancel). " +
                 "if disabled, uses the durations below.")]
        [SerializeField] private bool lockMovementForWholeAttack = true;
        [SerializeField] private float attack1MovementLockDuration = 0.3f;
        [SerializeField] private float attack2MovementLockDuration = 0.3f;
        [SerializeField] private float comboMovementLockDuration = 0.3f;

        [Header("Attack Step Forward Settings")]
        [SerializeField] private bool useAttackStepForward = true;

        [Tooltip("[0] Attack1  [1] Attack2  [2] Combo01_1  [3] Combo01_2  [4] Combo01_3  [5] Combo01_4. not reordene.")]
        [SerializeField]
        private StepForwardData[] stepForwardData = DefaultStepForward();

        [Header("Edge / Abyss Protection")]
        [SerializeField] private bool enableEdgeProtection = true;
        [SerializeField] private PlayerSurfaceProbe surfaceProbe;
        [SerializeField] private bool stopHorizontallyOnEdge = true;

        [Header("Step Forward Hardening")]
        [SerializeField] private bool hardenStepForward = true;
        [SerializeField] private bool suppressRootMotionDuringStep = true;
        [SerializeField] private float attackStartupGracePeriod = 0.2f;

        private float attackStartupGraceTimer = 0f;

        [Header("Step Forward: Contacto with enemies")]
        [Tooltip("the step stops when there is the enemy to the forward. prevents atravessar the target and deixa the knockback be visible.")]
        [SerializeField] private bool stopStepOnEnemyContact = true;
        [Tooltip("Folga (m) between the Player and the enemy where the step stops.")]
        [SerializeField] private float stepContactGap = 0.15f;
        [Tooltip("radius of the sonda. must be ligeiramente smaller that the radius of the capsule of the player.")]
        [SerializeField] private float stepProbeRadius = 0.2f;
        [SerializeField] private float stepProbeBottom = 0.2f;
        [SerializeField] private float stepProbeTop = 1.2f;

        [Header("Group Combat Settings")]
        [SerializeField] private float groupDetectionRadius = 3.5f;
        [SerializeField] private float visionConeDotThreshold = 0.2f;
        [SerializeField] private LayerMask enemyLayer;

        [Tooltip("WeaponHitBox do Player — a janela de hit é FECHADA aqui quando o ataque é " +
                 "cancelado (Clash, block, troca de arma). Sem isto, um ataque interrompido " +
                 "deixava IsHitWindowActive true e o collider da espada ligado, e o Clash " +
                 "validava golpes que já não existiam. Resolve-se automaticamente se ficar vazio.")]
        [SerializeField] private WeaponHitBox weaponHitBox;

        [Tooltip("Controlador do escudo — FONTE ÚNICA DE VERDADE do Block (isBlocking, duração, " +
                 "Collider do escudo, trigger IsBlock, facing). Resolve-se automaticamente se ficar vazio.")]
        [SerializeField] private PlayerShieldController shield;

        private PlayerBrain brain;
        private PlayerMovement movement;
        private Rigidbody rb;

        private InputSystem_Actions inputActions;
        private bool isInitialized = false;

        private bool hasWeapon = false;
        private bool hasShield = false;
        private bool combatAllowed = true;

        private bool isAttacking = false;
        private AttackStage currentStage = AttackStage.None;
        private float stageStartTime = 0f;

        private bool comboWindowOpen = false;

        private bool attackInputBuffered = false;
        private float attackInputBufferedTime = 0f;
        private bool preserveBufferedInputThroughMashLock = false;

        private float movementLockTimer = 0f;

        private bool isStepForwardActive = false;
        private float stepDelayTimer = 0f;
        private float stepDurationTimer = 0f;
        private float currentStepSpeed = 0f;
        private Vector3 stepDirection = Vector3.forward;

        // Guarda anti-gasto-duplo da carga do Combo04 dentro da mesma cadeia.
        private bool combo04ChargeSpentThisChain = false;

        // Indica que a cadeia ativa é a do Combo04 (K_Combo04_1/2/3, stages Combo4..Combo6).
        // O Combo01 (K_Combo01_1..4) NUNCA avança para o Combo04 — este substitui-o
        // apenas na entrada direta com carga de barra cheia.
        private bool inCombo04Chain = false;

        private int isAttackingParameterHash;
        private int attack1TriggerHash;
        private int attack2TriggerHash;
        private int comboTriggerHash;
        private int combo04TriggerHash;
        private int locomotionStateHash;

        private bool hasIsAttackingParameter = false;
        private bool hasAttack1TriggerParameter = false;
        private bool hasAttack2TriggerParameter = false;
        private bool hasComboTriggerParameter = false;
        private bool hasCombo04TriggerParameter = false;

        private static readonly Collider[] targetScanBuffer = new Collider[24];

        public bool IsInitialized => isInitialized;
        public bool HasWeapon => hasWeapon;
        public bool HasShield => hasShield;
        public bool IsAttacking => isAttacking;
        public int CurrentAttackStep => (int)currentStage;
        public bool IsBlocking => shield != null && shield.IsBlocking;
        public bool IsStepForwardActive => isStepForwardActive;
        public float BlockDamageReduction => shield != null ? shield.BlockDamageReduction : 0.7f;
        public bool IsMashPenaltyActive => mashLockActive;

        public Vector3 BlockFacingDirection => shield != null ? shield.BlockFacingDirection : transform.forward;

        /// <summary>Orienta o Player para uma direção horizontal específica.</summary>
        public void FaceDirection(Vector3 direction)
        {
            direction.y = 0f;
            if (direction.sqrMagnitude <= 0.001f) return;
            SetRotation(Quaternion.LookRotation(direction.normalized));
        }

        /// <summary>
        /// O primeiro impacto recebido durante um block fixa a direção da defesa.
        /// Impactos posteriores só são bloqueados dentro do arco frontal do escudo.
        /// </summary>
        public bool CanBlockAttackFrom(Transform attacker)
        {
            return shield != null && shield.CanBlockAttackFrom(attacker);
        }

        /// <summary>
        /// Gates de entrada do block, consultados pelo PlayerShieldController (dono do block).
        /// </summary>
        public bool CanStartBlock => isInitialized && combatAllowed && (brain == null || brain.IsAlive);
        public bool CombatAllowed => combatAllowed;

        public void Initialize(PlayerBrain brainReference, Rigidbody rigidbody)
        {
            brain = brainReference;
            rb = rigidbody;

            if (animator == null) animator = GetComponent<Animator>();
            if (animator == null) animator = GetComponentInChildren<Animator>();

            if (surfaceProbe == null) surfaceProbe = GetComponent<PlayerSurfaceProbe>();
            if (surfaceProbe == null) surfaceProbe = GetComponentInParent<PlayerSurfaceProbe>();
            if (surfaceProbe == null) surfaceProbe = GetComponentInChildren<PlayerSurfaceProbe>();

            if (movement == null) movement = GetComponent<PlayerMovement>();
            if (movement == null) movement = GetComponentInParent<PlayerMovement>();

            if (weaponHitBox == null) weaponHitBox = GetComponentInChildren<WeaponHitBox>(true);

            InitializeAnimatorParameters();
            ValidateCombatAnimatorParameters();
            InitializeInputSystem();

            if (shield == null) shield = GetComponentInChildren<PlayerShieldController>(true);

            if (progression == null) progression = GetComponentInParent<PlayerProgression>();
            if (progression == null) progression = GetComponentInChildren<PlayerProgression>();

            EnsureStepForwardArrayShape();

            isInitialized = true;

            ApplyEquipmentState();
        }

        private void InitializeAnimatorParameters()
        {
            if (animator == null) return;

            isAttackingParameterHash = Animator.StringToHash(isAttackingParameterName);
            attack1TriggerHash = Animator.StringToHash(attack1TriggerName);
            attack2TriggerHash = Animator.StringToHash(attack2TriggerName);
            comboTriggerHash = Animator.StringToHash(comboTriggerName);
            combo04TriggerHash = Animator.StringToHash(combo04TriggerName);
            locomotionStateHash = Animator.StringToHash(locomotionStateName);
        }

        private void InitializeInputSystem()
        {
            if (inputActions != null)
            {
                inputActions.Player.Attack.performed -= OnAttackPerformed;
                inputActions.Player.Block.performed -= OnBlockPerformed;
                inputActions.Dispose();
            }

            inputActions = new InputSystem_Actions();
            inputActions.Player.Attack.performed += OnAttackPerformed;
            inputActions.Player.Block.performed += OnBlockPerformed;
        }

        private bool HasAnimatorParameter(int parameterHash)
        {
            if (animator == null) return false;
            foreach (AnimatorControllerParameter parameter in animator.parameters)
                if (parameter.nameHash == parameterHash) return true;
            return false;
        }

        private void ValidateCombatAnimatorParameters()
        {
            if (animator == null) return;

            hasIsAttackingParameter = HasAnimatorParameter(isAttackingParameterHash);
            hasAttack1TriggerParameter = HasAnimatorParameter(attack1TriggerHash);
            hasAttack2TriggerParameter = HasAnimatorParameter(attack2TriggerHash);
            hasComboTriggerParameter = HasAnimatorParameter(comboTriggerHash);
            hasCombo04TriggerParameter = HasAnimatorParameter(combo04TriggerHash);

            if (!hasIsAttackingParameter) Debug.LogWarning($"[Combat] parameter '{isAttackingParameterName}' does not exist in the Animator.", this);
            if (!hasAttack1TriggerParameter) Debug.LogWarning($"[Combat] parameter '{attack1TriggerName}' does not exist in the Animator.", this);
            if (!hasAttack2TriggerParameter) Debug.LogWarning($"[Combat] parameter '{attack2TriggerName}' does not exist in the Animator.", this);
            if (!hasComboTriggerParameter) Debug.LogWarning($"[Combat] parameter '{comboTriggerName}' does not exist in the Animator.", this);
            if (!hasCombo04TriggerParameter) Debug.LogWarning($"[Combat] parameter '{combo04TriggerName}' does not exist in the Animator — Combo04 não arranca com a barra cheia.", this);
        }

        private static StepForwardData[] DefaultStepForward()
        {
            return new StepForwardData[8]
            {
                new StepForwardData { speed = 4f, duration = 0.15f, delay = 0.05f },
                new StepForwardData { speed = 5f, duration = 0.15f, delay = 0.05f },
                new StepForwardData { speed = 6f, duration = 0.18f, delay = 0.05f },
                new StepForwardData { speed = 6f, duration = 0.18f, delay = 0.05f },
                new StepForwardData { speed = 7f, duration = 0.20f, delay = 0.05f },
                new StepForwardData { speed = 7f, duration = 0.20f, delay = 0.05f },
                new StepForwardData { speed = 7f, duration = 0.20f, delay = 0.05f },
                new StepForwardData { speed = 8f, duration = 0.20f, delay = 0.05f },
            };
        }

        private void EnsureStepForwardArrayShape()
        {
            if (stepForwardData == null || stepForwardData.Length < 8)
                stepForwardData = DefaultStepForward();
        }

        private bool IsGroundAhead(Vector3 direction)
        {
            if (!enableEdgeProtection) return true;
            if (surfaceProbe == null) return true;
            if (!surfaceProbe.IsGrounded) return true;
            return surfaceProbe.HasSurfaceAhead(direction);
        }

        public void SetHasWeapon(bool equipped)
        {
            hasWeapon = equipped;
            ApplyEquipmentState();
            if (!hasWeapon) CancelAttack();
        }

        public void SetHasShield(bool equipped)
        {
            hasShield = equipped;
            ApplyEquipmentState();

            // O shield é o dono do block: sincroniza o equipamento com ele.
            if (shield != null)
                shield.SetHasShield(equipped);
        }

        public void SetCombatAllowed(bool allowed)
        {
            combatAllowed = allowed;
            if (!allowed)
            {
                CancelAttack();
                if (shield != null) shield.CancelBlock();
                rapidClickCount = 0;
            }
        }

        /// <summary>
        /// Interrupção via Clash (IClashInterruptible): liberta os locks de movimento e o
        /// estado de ataque em código, mas NÃO força CrossFade para locomotion — é o Trigger
        /// "Clash" disparado pelo WeaponHitBox (na espada) que decide a próxima animação
        /// (estado de Clash recuo → Exit Time → Idle/Move).
        /// </summary>
        public void InterruptAttack() => CancelAttack(forceReturnToLocomotion: false);

        private void ApplyEquipmentState()
        {
            if (inputActions == null) return;

            if (hasWeapon) inputActions.Player.Attack.Enable();
            else inputActions.Player.Attack.Disable();

            if (hasShield) inputActions.Player.Block.Enable();
            else inputActions.Player.Block.Disable();
        }

        private void OnEnable()
        {
            if (isInitialized) ApplyEquipmentState();
        }

        private void OnDisable()
        {
            StopStepForward();
            isAttacking = false;
            currentStage = AttackStage.None;
            movementLockTimer = 0f;
            brain?.ReleaseMovementInputLock(this);
            if (inputActions == null) return;
            inputActions.Player.Attack.Disable();
            inputActions.Player.Block.Disable();
        }

        public void TickCombat()
        {
            if (Time.timeScale <= 0f) return;
            if (!isInitialized) return;

            // Knockdown interrompe o ataque em curso: o clip de ataque e cortado pelo
            // Knockdown, o Animation Event AE_EndAttack nunca dispara e o ResetAttackState()
            // (unica libertacao do lock sem timer) nunca corre — o Player ficava imovel
            // no Idle apos o KipUp. Pior: no 1.o knockdown o DropSwordOnly() poe
            // hasWeapon=false, o early-return abaixo matava o UpdateAttackSafetyTimeout()
            // e o lock ficava preso para sempre. Por isso este check vive ANTES desse
            // early-return, ao lado do check de morte.
            if (brain != null && brain.IsKnockedDown && isAttacking)
            {
                // forceReturnToLocomotion=false: nao fazer CrossFade para o Locomotion —
                // durante o knockdown isso cortaria a animacao a meio. A propria FSM
                // (Knockdown -> KipUp -> Idle) trata da volta visual ao estado normal;
                // aqui basta libertar o lock, fechar a hitbox e resetar o estado.
                CancelAttack(false);
            }

            if (!hasWeapon && !hasShield) return;

            if (shield == null) shield = GetComponentInChildren<PlayerShieldController>(true);
            if (shield != null && shield.HasShield != hasShield)
                shield.SetHasShield(hasShield);

            if (brain != null && !brain.IsAlive)
            {
                CancelAttack();
                if (shield != null) shield.CancelBlock();
                return;
            }

            // Defesa extra: se o ataque foi cancelado acima no knockdown, garantir que a
            // janela de hit nao sobrevive ate ao fim do knockdown (CancelAttack ja fecha,
            // isto cobre reentradas raras em que isAttacking foi limpo por outro caminho).
            if (brain != null && brain.IsKnockedDown && weaponHitBox != null && weaponHitBox.IsHitWindowActive)
            {
                weaponHitBox.DisableHit();
            }

            if (attackStartupGraceTimer > 0f)
                attackStartupGraceTimer -= Time.deltaTime;

            UpdateMashLock();
            UpdateBufferedAttackInput();
            UpdateAttackSafetyTimeout();
            UpdateMovementLockTimer();
        }

        public void TickCombatPhysics()
        {
            if (!isInitialized || !hasWeapon || Time.timeScale <= 0f) return;

            UpdateStepForwardTimers(Time.fixedDeltaTime);
            ApplyStepForwardPhysics();
        }

        public void TickCombatLatePhysics()
        {
            if (!isInitialized || !hasWeapon || Time.timeScale <= 0f) return;

            if (!hardenStepForward) return;
            if (!isStepForwardActive) return;
            if (stepDelayTimer > 0f) return;
            if (stepDurationTimer <= 0f) return;
            if (rb == null) return;

            if (!IsGroundAhead(stepDirection) || IsEnemyAheadOfStep())
            {
                AbortStepForwardAtEdge();
                return;
            }

            float y = rb.linearVelocity.y;
            rb.linearVelocity = new Vector3(
                stepDirection.x * currentStepSpeed,
                y,
                stepDirection.z * currentStepSpeed);
        }

        private void OnAnimatorMove()
        {
            if (animator == null) return;
            if (!animator.applyRootMotion) return;

            if (suppressRootMotionDuringStep
                && (isStepForwardActive && stepDelayTimer <= 0f && stepDurationTimer > 0f))
            {
                return;
            }

            animator.ApplyBuiltinRootMotion();
        }

        private bool IsMashingBlocked()
        {
            if (!enableAntiMash) return false;

            float now = Time.time;

            if (mashLockActive)
            {
                if (debugAntiMash)
                    Debug.Log("[Combat/AntiMash] clique ignored (lock ativo)", this);
                return true;
            }

            float interval = now - lastAttackClickTime;
            lastAttackClickTime = now;

            bool tooFastSinceLastClick = interval < mashMaxClickInterval;
            bool tooEarlyInStage = isAttacking && (now - stageStartTime) < mashEarlyClickTime;
            bool rapid = tooFastSinceLastClick || tooEarlyInStage;

            if (rapid) rapidClickCount++;
            else rapidClickCount = 0;

            if (debugAntiMash)
                Debug.Log($"[Combat/AntiMash] intervalo={interval:F2}s precoce={tooEarlyInStage} " +
                          $"strikes={rapidClickCount}/{mashStrikesToLock} estágio={currentStage}", this);

            if (rapidClickCount >= mashStrikesToLock)
            {
                bool bufferedInputWasValid = IsBufferValid;
                rapidClickCount = 0;
                mashLockActive = true;
                mashLockEndTime = now + mashReleaseDelay;
                preserveBufferedInputThroughMashLock = bufferedInputWasValid;

                if (debugAntiMash) Debug.Log("[Combat/AntiMash] >>> lock ATIVADO", this);

                if (cancelCurrentAttackOnMash && isAttacking) CancelAttack();

                OnMashPenalty?.Invoke();
                return true;
            }

            return false;
        }

        private void UpdateMashLock()
        {
            if (!mashLockActive) return;
            if (Time.time < mashLockEndTime) return;

            mashLockActive = false;
            rapidClickCount = 0;
        }

        private bool IsBufferValid => attackInputBuffered
                                      && (preserveBufferedInputThroughMashLock
                                          ? Time.time <= mashLockEndTime
                                          : Time.time - attackInputBufferedTime <= inputBufferDuration);

        private void UpdateBufferedAttackInput()
        {
            if (!attackInputBuffered) return;

            if (enableAntiMash && mashLockActive) return;

            if (!IsBufferValid)
            {
                attackInputBuffered = false;
                preserveBufferedInputThroughMashLock = false;
                return;
            }

            if (comboWindowOpen && CanAdvanceFrom(currentStage))
            {
                attackInputBuffered = false;
                preserveBufferedInputThroughMashLock = false;
                AdvanceCombo();
            }
        }

        /// <summary>
        /// Gate de avanço da cadeia. Combo01 (e os estágios de entrada) é sempre livre;
        /// a partir do Combo4 o avanço exige carga de barra cheia (combo consumível).
        /// </summary>
        private bool CanAdvanceFrom(AttackStage stage)
        {
            if (stage >= AttackStage.Attack1 && stage <= AttackStage.Combo3)
                return true;

            // Combo04 (K_Combo04_1/2/3) — só avança DENTRO da cadeia do Combo04 com carga.
            // A partir do K_Combo01_4 (fora da cadeia) o Combo01 termina: o Combo04
            // substitui-o apenas na entrada direta com a barra cheia.
            if (stage >= AttackStage.Combo4 && stage <= AttackStage.Combo5)
                return inCombo04Chain && progression != null && progression.HasCombo04Charge;

            return false;
        }

        private static bool IsTargetAlive(Collider col)
        {

            IDamageable damageable = col.GetComponentInParent<IDamageable>();
            return damageable == null || damageable.CurrentHealth > 0f;
        }

        private Transform GetBestTarget()
        {
            int count = Physics.OverlapSphereNonAlloc(transform.position, groupDetectionRadius, targetScanBuffer, enemyLayer);
            if (count == 0) return null;

            Transform closestInFront = null;
            float minDistanceInFront = float.MaxValue;
            Transform absoluteClosest = null;
            float minDistanceAbsolute = float.MaxValue;

            for (int i = 0; i < count; i++)
            {
                Collider col = targetScanBuffer[i];
                if (col == null || !IsTargetAlive(col)) continue;

                Vector3 dirToEnemy = col.transform.position - transform.position;
                dirToEnemy.y = 0f;
                float distance = dirToEnemy.magnitude;

                if (distance < minDistanceAbsolute)
                {
                    minDistanceAbsolute = distance;
                    absoluteClosest = col.transform;
                }

                if (distance > 0.001f)
                {
                    float dot = Vector3.Dot(transform.forward, dirToEnemy.normalized);
                    if (dot >= visionConeDotThreshold && distance < minDistanceInFront)
                    {
                        minDistanceInFront = distance;
                        closestInFront = col.transform;
                    }
                }
            }

            return closestInFront != null ? closestInFront : absoluteClosest;
        }

        private Transform GetClosestEnemy()
        {
            int count = Physics.OverlapSphereNonAlloc(transform.position, groupDetectionRadius, targetScanBuffer, enemyLayer);
            if (count == 0) return null;

            Transform closest = null;
            float minDistance = float.MaxValue;

            for (int i = 0; i < count; i++)
            {
                Collider col = targetScanBuffer[i];
                if (col == null || !IsTargetAlive(col)) continue;

                Vector3 dirToEnemy = col.transform.position - transform.position;
                dirToEnemy.y = 0f;
                float distance = dirToEnemy.magnitude;

                if (distance < minDistance)
                {
                    minDistance = distance;
                    closest = col.transform;
                }
            }

            return closest;
        }

        private void SetRotation(Quaternion rotation)
        {
            transform.rotation = rotation;
            if (rb != null) rb.rotation = rotation;
        }

        /// <summary>Primitiva de rotação para o melhor alvo (ataque e block — o PlayerShieldController também a usa).</summary>
        public void FaceTarget()
        {
            Transform target = GetBestTarget();
            if (target == null) return;

            Vector3 direction = target.position - transform.position;
            direction.y = 0f;
            if (direction.sqrMagnitude > 0.001f)
                SetRotation(Quaternion.LookRotation(direction));
        }

        /// <summary>
        /// Primitiva de rotação partilhada (ataque e block). A DECISÃO de virar vive nos
        /// chamadores (PlayerCombat para ataque, PlayerShieldController para block).
        /// </summary>
        public void FaceClosestEnemy(bool smooth, float slerpSpeed = 20f)
        {
            Transform target = GetClosestEnemy();
            if (target == null) return;

            Vector3 direction = target.position - transform.position;
            direction.y = 0f;
            if (direction.sqrMagnitude <= 0.001f) return;

            Quaternion targetRotation = Quaternion.LookRotation(direction);

            if (smooth && slerpSpeed > 0f)
                SetRotation(Quaternion.Slerp(transform.rotation, targetRotation, slerpSpeed * Time.deltaTime));
            else
                SetRotation(targetRotation);
        }

        private int GetNearbyAliveEnemiesCount(GameObject ignoreEnemy = null)
        {
            int count = Physics.OverlapSphereNonAlloc(transform.position, groupDetectionRadius, targetScanBuffer, enemyLayer);
            int aliveCount = 0;

            for (int i = 0; i < count; i++)
            {
                Collider col = targetScanBuffer[i];
                if (col == null) continue;

                if (ignoreEnemy != null && (col.gameObject == ignoreEnemy || col.transform.IsChildOf(ignoreEnemy.transform)))
                    continue;

                if (!IsTargetAlive(col)) continue;
                aliveCount++;
            }

            return aliveCount;
        }

        public void OnTargetKilled(GameObject killedEnemy = null, bool stopCurrentAnimationImmediately = false)
        {
            int remainingEnemies = GetNearbyAliveEnemiesCount(killedEnemy);
            if (remainingEnemies > 0) return;

            if (stopCurrentAnimationImmediately && isAttacking)
                CancelAttack();
        }

        public void AE_CheckCombatEnd()
        {
            if (attackStartupGraceTimer > 0f) return;
            if (GetNearbyAliveEnemiesCount() == 0)
                CancelAttack();
        }

        public void AE_OpenComboWindow(int stage)
        {
            if (!isAttacking || (int)currentStage != stage) return;
            if (!CanAdvanceFrom(currentStage)) return;

            comboWindowOpen = true;

            if (IsBufferValid && !(enableAntiMash && mashLockActive))
            {
                attackInputBuffered = false;
                preserveBufferedInputThroughMashLock = false;
                AdvanceCombo();
            }
        }

        public void AE_CloseComboWindow(int stage)
        {
            if ((int)currentStage != stage) return;
            comboWindowOpen = false;
        }

        public void AE_EndAttack(int stage)
        {
            if (!isAttacking || (int)currentStage != stage) return;
            FinishAttack();
        }

        private void TriggerStepForward(int stepIndex)
        {
            if (!useAttackStepForward) return;
            if (stepForwardData == null || stepIndex < 0 || stepIndex >= stepForwardData.Length) return;

            StepForwardData d = stepForwardData[stepIndex];
            if (d.speed <= 0f || d.duration <= 0f) return;

            Vector3 dir = transform.forward;
            dir.y = 0f;

            currentStepSpeed = d.speed;
            stepDurationTimer = d.duration;
            stepDelayTimer = d.delay;
            stepDirection = dir.sqrMagnitude > 0.0001f ? dir.normalized : Vector3.forward;
            isStepForwardActive = true;
        }

        private void StopStepForward()
        {
            isStepForwardActive = false;
            stepDelayTimer = 0f;
            stepDurationTimer = 0f;
            currentStepSpeed = 0f;
        }

        private bool IsEnemyAheadOfStep()
        {
            if (!stopStepOnEnemyContact) return false;

            Vector3 p1 = transform.position + Vector3.up * stepProbeBottom;
            Vector3 p2 = transform.position + Vector3.up * stepProbeTop;
            float reach = currentStepSpeed * Time.fixedDeltaTime + stepContactGap;

            return Physics.CapsuleCast(p1, p2, stepProbeRadius, stepDirection, out _,
                                       reach, enemyLayer, QueryTriggerInteraction.Ignore);
        }

        private void AbortStepForwardAtEdge()
        {
            if (stopHorizontallyOnEdge && rb != null)
            {
                float y = rb.linearVelocity.y;
                rb.linearVelocity = new Vector3(0f, y, 0f);
            }

            StopStepForward();
        }

        private void UpdateStepForwardTimers(float dt)
        {
            if (!isStepForwardActive) return;

            if (stepDelayTimer > 0f)
            {
                stepDelayTimer -= dt;
                return;
            }

            if (stepDurationTimer > 0f)
            {
                stepDurationTimer -= dt;
                if (stepDurationTimer <= 0f) StopStepForward();
            }
        }

        private void ApplyStepForwardPhysics()
        {
            if (!isStepForwardActive || stepDelayTimer > 0f || rb == null) return;

            if (!IsGroundAhead(stepDirection) || IsEnemyAheadOfStep())
            {
                AbortStepForwardAtEdge();
                return;
            }

            float verticalVelocity = rb.linearVelocity.y;
            rb.linearVelocity = new Vector3(
                stepDirection.x * currentStepSpeed,
                verticalVelocity,
                stepDirection.z * currentStepSpeed);
        }

        private void HandleAttackInput()
        {
            if (currentStage == AttackStage.None)
            {
                // Barra cheia (carga do Combo04 disponível): o Combo04 SUBSTITUI o Combo01 —
                // entra diretamente em K_Combo04_1 (stage Combo4) via trigger 'Combo04'.
                if (progression != null && progression.HasCombo04Charge)
                    EnterStage(AttackStage.Combo4, faceTarget: true, enterCombo04: true);
                else
                    EnterStage(AttackStage.Attack1, faceTarget: true);
                return;
            }

            if (!CanAdvanceFrom(currentStage)) return;

            if (comboWindowOpen)
            {
                AdvanceCombo();
            }
            else
            {
                attackInputBuffered = true;
                attackInputBufferedTime = Time.time;
            }
        }

        private void AdvanceCombo()
        {
            if (!CanAdvanceFrom(currentStage)) return;

            if (enableAntiMash && mashLockActive)
                return;

            AttackStage nextStage = currentStage + 1;

            EnterStage(nextStage, faceTarget: nextStage == AttackStage.Combo1);
        }

        private void EnterStage(AttackStage stage, bool faceTarget, bool enterCombo04 = false)
        {
            if (animator == null) return;

            currentStage = stage;
            isAttacking = true;
            stageStartTime = Time.time;

            // Marca a cadeia ativa: o Combo04 (K_Combo04_1/2/3) só é alcançável pela
            // entrada direta com carga (enterCombo04) ou continuando a própria cadeia.
            if (stage >= AttackStage.Combo4 && stage <= AttackStage.Combo6)
                inCombo04Chain = enterCombo04 || inCombo04Chain;
            else
                inCombo04Chain = false;

            // Nova cadeia do Combo04: rearma a guarda de consumo da carga.
            if (stage == AttackStage.Combo4)
                combo04ChargeSpentThisChain = false;

            comboWindowOpen = false;
            attackInputBuffered = false;
            preserveBufferedInputThroughMashLock = false;

            if (faceTarget) FaceTarget();

            GetStageSettings(stage, out float lockDuration, out int triggerHash, out bool hasTrigger);

            attackStartupGraceTimer = attackStartupGracePeriod;

            if (lockMovementForWholeAttack)
            {
                movementLockTimer = 0f;
                brain?.AcquireMovementInputLock(this);
            }
            else
            {
                LockMovement(lockDuration);
            }

            TriggerStepForward((int)stage - 1);

            if (hasIsAttackingParameter) animator.SetBool(isAttackingParameterHash, true);
            ResetAttackTriggers();
            // Entrada direta no Combo04 usa o trigger dedicado 'Combo04' (AnyState →
            // K_Combo04_1); os avanços internos da cadeia continuam a usar 'Combo'.
            if (enterCombo04 && hasCombo04TriggerParameter)
                animator.SetTrigger(combo04TriggerHash);
            else if (hasTrigger)
                animator.SetTrigger(triggerHash);
        }

        private void GetStageSettings(AttackStage stage, out float lockDuration, out int triggerHash, out bool hasTrigger)
        {
            switch (stage)
            {
                case AttackStage.Attack1:
                    lockDuration = attack1MovementLockDuration;
                    triggerHash = attack1TriggerHash;
                    hasTrigger = hasAttack1TriggerParameter;
                    break;
                case AttackStage.Attack2:
                    lockDuration = attack2MovementLockDuration;
                    triggerHash = attack2TriggerHash;
                    hasTrigger = hasAttack2TriggerParameter;
                    break;
                case AttackStage.Combo1:
                case AttackStage.Combo2:
                case AttackStage.Combo3:
                case AttackStage.Combo4:
                case AttackStage.Combo5:
                case AttackStage.Combo6:
                    lockDuration = comboMovementLockDuration;
                    triggerHash = comboTriggerHash;
                    hasTrigger = hasComboTriggerParameter;
                    break;
                default:
                    lockDuration = 0f;
                    triggerHash = 0;
                    hasTrigger = false;
                    break;
            }
        }

        private void ResetAttackTriggers()
        {
            if (animator == null) return;

            if (hasAttack1TriggerParameter) animator.ResetTrigger(attack1TriggerHash);
            if (hasAttack2TriggerParameter) animator.ResetTrigger(attack2TriggerHash);
            if (hasComboTriggerParameter) animator.ResetTrigger(comboTriggerHash);
            if (hasCombo04TriggerParameter) animator.ResetTrigger(combo04TriggerHash);
        }

        private void UpdateAttackSafetyTimeout()
        {
            if (!isAttacking) return;
            if (Time.time - stageStartTime <= attackSafetyTimeout) return;

            Debug.LogWarning("[Combat] attack terminado by safety timeout. " +
                             "checks whether the AE_EndAttack(n) is colocado in all the clips.", this);
            FinishAttack();
        }

        private void LockMovement(float duration)
        {
            brain?.AcquireMovementInputLock(this);
            movementLockTimer = duration;
        }

        private void UpdateMovementLockTimer()
        {
            if (movementLockTimer <= 0f) return;
            movementLockTimer -= Time.deltaTime;
            if (movementLockTimer <= 0f)
            {
                movementLockTimer = 0f;
                brain?.ReleaseMovementInputLock(this);
            }
        }

        /// <summary>Disparado quando uma CADEIA DE COMBOS conclui (terminou em Combo2 ou
        /// superior). Usado pelo Zakar: combo completa do Player conta para o Enrage dele.</summary>
        public event System.Action ComboChainFinished;

        private void ResetAttackState()
        {
            bool finishedChain = currentStage >= AttackStage.Combo2;

            isAttacking = false;
            currentStage = AttackStage.None;
            stageStartTime = 0f;
            inCombo04Chain = false;

            comboWindowOpen = false;
            attackInputBuffered = false;
            preserveBufferedInputThroughMashLock = false;

            StopStepForward();

            movementLockTimer = 0f;
            brain?.ReleaseMovementInputLock(this);

            if (finishedChain) ComboChainFinished?.Invoke();
        }

        private void FinishAttack()
        {
            // Consumo da carga do Combo04: só quando a cadeia termina NORMALMENTE
            // (AE_EndAttack do K_Combo04_3 — stage 8). Cancelar a meio NÃO gasta a carga.
            // A guarda combo04ChargeSpentThisChain impede gasto duplo (ex.: safety timeout
            // a correr depois do evento).
            if (currentStage == AttackStage.Combo6 && !combo04ChargeSpentThisChain
                && progression != null && progression.TryConsumeCombo04Charge())
            {
                combo04ChargeSpentThisChain = true;
            }

            ResetAttackState();

            if (animator != null)
            {
                if (hasIsAttackingParameter) animator.SetBool(isAttackingParameterHash, false);
                ResetAttackTriggers();
            }
        }

        /// <summary>Cancela o ataque em curso. Público: o PlayerShieldController (dono do block) também o usa.</summary>
        public void CancelAttack(bool forceReturnToLocomotion = true)
        {
            bool wasAttacking = isAttacking;

            ResetAttackState();

            // Fecha a janela de hit no cancelamento: um ataque interrompido (Clash, block,
            // troca de arma) nunca recebe o AE_EndAttack da animação, e a janela ficava
            // PRESA ABERTA — IsHitWindowActive mentia, o collider da espada ficava ligado
            // e o Clash (dos dois lados) validava golpes que já não existiam.
            if (weaponHitBox != null && weaponHitBox.IsHitWindowActive)
                weaponHitBox.DisableHit();

            if (animator == null) return;

            if (hasIsAttackingParameter) animator.SetBool(isAttackingParameterHash, false);
            ResetAttackTriggers();

            if (forceReturnToLocomotion && combatAllowed
                && wasAttacking && animator.HasState(0, locomotionStateHash))
            {
                animator.CrossFadeInFixedTime(locomotionStateHash, 0.1f);
            }
        }

        /// <summary>Quebra a guarda (knockdown): solta o block mesmo que a input de Block
        /// esteja desativada — durante o knockdown o evento de "soltar o botão" nunca
        /// chegava e o escudo ficava PRESO, tornando a Player invulnerável a todos os
        /// golpes (tudo era bloqueado).</summary>
        public void ForceReleaseBlock()
        {
            if (shield == null) shield = GetComponentInChildren<PlayerShieldController>(true);
            if (shield != null) shield.CancelBlock();
        }

        private void OnAttackPerformed(InputAction.CallbackContext context)
        {
            if (!isInitialized || !hasWeapon || !combatAllowed || Time.timeScale <= 0f) return;
            if (brain != null && !brain.IsAlive) return;
            if (IsBlocking) return;

            // Clique de chain legitimo (janela de combo aberta e o stage pode avancar): nunca
            // conta para o anti-mash. Com mashStrikesToLock/mashEarlyClickTime agressivos, o clique
            // final do combo era descartado (e cancelCurrentAttackOnMash abortava o ataque no meio),
            // o que fazia o ultimo combo falhar sistematicamente.
            bool comboChainClick = isAttacking && comboWindowOpen && CanAdvanceFrom(currentStage);

            if (!comboChainClick && IsMashingBlocked()) return;

            if (isAttacking && CanAdvanceFrom(currentStage) && attackInputBuffered)
                return;

            if (isAttacking && CanAdvanceFrom(currentStage))
            {
                attackInputBuffered = true;
                attackInputBufferedTime = Time.time;
                return;
            }

            HandleAttackInput();
        }

        private void OnBlockPerformed(InputAction.CallbackContext context)
        {
            if (Time.timeScale <= 0f) return;
            // O PlayerShieldController é a FONTE ÚNICA DE VERDADE do block:
            // todos os gates (hasShield, CanStartBlock, cancelar ataque/dash) vivem lá.
            if (shield == null) return;
            shield.HandleBlockInput();
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(transform.position, groupDetectionRadius);

        }

        private void OnDestroy()
        {
            if (inputActions == null) return;

            inputActions.Player.Attack.performed -= OnAttackPerformed;
            inputActions.Player.Block.performed -= OnBlockPerformed;

            inputActions.Disable();
            inputActions.Dispose();
        }
    }
}