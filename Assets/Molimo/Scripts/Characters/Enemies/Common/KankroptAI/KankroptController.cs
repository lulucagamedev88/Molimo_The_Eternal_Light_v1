using UnityEngine;
using UnityEngine.Serialization;
using Unity.Cinemachine;

namespace MolimoByLulucaGameDev
{
    /// <summary>
    /// IA do Kankropt (réplica do SatanoController) — Idle, Walk (patrulha), Chase (Run) e Attack.
    /// Movimento retrô em 8 direções no plano XZ via Rigidbody, facing em 8 direções (snap de 45 graus).
    ///
    /// Três raios (plano XZ):
    ///   1) detectionRadius  → Player dentro: persegue (Run), SEM atacar. Fora: Idle1 e patrulha.
    ///   2) attackRadius     → Player dentro: pode ser atacado. Fora (ou escapou): volta a perseguir (Run).
    ///   3) distanceToPlayer → distância a que o Kankropt pára (Idle2) durante o Chase. Deve ser <= attackRadius.
    ///
    /// REGRA RÍGIDA: durante o Attack a física fica CONGELADA (Freeze Position X/Z) e o Kankropt não vira.
    /// O TIMING usa a duração real dos clips (clip.length / motionSpeed); a janela de dano da espada
    /// abre/fecha via Animation Events nos clips de ataque (WeaponHitboxEnable / WeaponHitboxDisable,
    /// definidos aqui, no mesmo GameObject do Animator).
    /// ADAPTAÇÃO AO CONTROLLER DO KANKROPT: os states Kan_Atack1/Kan_Atack2/Kan_Combo_All são lançados
    /// diretamente via Animator.Play (não dependem de Triggers Attack1/Attack2/Combo1/Combo2) e, como
    /// o controller não tem transições de saída desses states, o controller força o regresso ao
    /// Kan_Idle quando o golpe termina (attackSafetyMargin).
    ///
    /// Hurt (Trigger): enquanto o state de Hurt estiver a tocar, o Kankropt fica parado (stagger).
    /// Death (Trigger): a IA desliga no início do state; quando a animação de Death termina, o corpo
    /// assenta — Colliders ficam em Trigger e o Rigidbody passa a Kinematic.
    ///
    /// Implementa IDamageable: leva dano do Player (WeaponHitBox/DashAttack via interface).
    /// Dano com vida restante → TriggerHurt (stagger). Vida a zero → Die() (Trigger Death).
    /// </summary>
    [DisallowMultipleComponent]
    public class KankroptController : MonoBehaviour, IDamageable, IClashInterruptible, IEnemyHealthUI
    {
        public enum KankroptState { Idle, Walk, Chase, Attack }

        [Header("References")]
        [Tooltip("Rigidbody do Kankropt (auto-resolvido se vazio). Movimento é feito por aqui.")]
        [SerializeField] private Rigidbody body;
        [Tooltip("Animator do Kankropt (auto-resolvido em children se vazio).")]
        [SerializeField] private Animator animator;

        [Header("Patrol Settings")]
        [Tooltip("Waypoints percorridos em ordem, em loop contínuo. Vazio = Kankropt permanece em Idle.")]
        [SerializeField] private Transform[] patrolPoints;
        [Tooltip("Distância plana (XZ) ao waypoint considerada 'chegou'.")]
        [SerializeField, Min(0.05f)] private float waypointStopDistance = 0.35f;
        [Tooltip("Duração da pausa em Idle1 depois de alcançar cada waypoint (s).")]
        [SerializeField, Min(0f)] private float idleDuration = 1.5f;

        [Header("Movement Settings")]
        [Tooltip("Velocidade de patrulha (unidades por segundo).")]
        [SerializeField, Min(0.1f)] private float walkSpeed = 2.5f;
        [Tooltip("Limita a velocidade que o solver de física usa para separar colliders sobrepostos.")]
        [SerializeField, Min(0.1f)] private float maxDepenetrationVelocity = 2f;

        [Header("Ground Safety (Abismo)")]
        [Tooltip("Camadas que contam como chão nas sondas de ground. Deve incluir o chão da arena.")]
        [SerializeField] private LayerMask groundMask = ~0;
        [Tooltip("Altura (acima dos pés) onde as sondas de chão começam.")]
        [SerializeField, Min(0.2f)] private float groundProbeOriginHeight = 1f;
        [Tooltip("Profundidade da sonda abaixo dos pés: sem chão nesta distância, o ponto é abismo.")]
        [SerializeField, Min(0.2f)] private float groundProbeDepth = 0.75f;
        [Tooltip("Distância à frente do movimento sondada antes de andar (impede sair da plataforma).")]
        [SerializeField, Min(0.05f)] private float groundProbeAhead = 0.7f;
        [Tooltip("Se o Kankropt cair abaixo desta altura Y (abismo), é recolocado na última posição com chão.")]
        [SerializeField] private float voidFallLimitY = -8f;

        [Header("Chase Settings")]
        [Tooltip("Transform do Player. Se vazio, é resolvido automaticamente pela tag abaixo.")]
        [SerializeField] private Transform playerTarget;
        [Tooltip("Tag usada para resolver o Player automaticamente quando o campo acima está vazio.")]
        [SerializeField] private string playerTag = "Player";
        [Tooltip("Velocidade durante a perseguição (animação Run).")]
        [SerializeField, Min(0.1f)] private float chaseSpeed = 5f;
        [Tooltip("Só é usado se o Animator NÃO tiver o parâmetro Run: acelera a animação Walk durante o Chase.")]
        [SerializeField, Min(1f)] private float chaseAnimationSpeedFallback = 1.5f;

        [Header("Rays")]
        [Tooltip("1 - Raio de Detecção: Player dentro = persegue (Run). Player fora = patrulha (Idle1 + Walk).")]
        [FormerlySerializedAs("detectionPlayer")]
        [SerializeField, Min(0.5f)] private float detectionRadius = 12f;
        [Tooltip("2 - Raio de Ataque: Player dentro = pode ser atacado. Fora = Kankropt persegue (Run). " +
                 "Deve ser menor que o Raio de Detecção.")]
        [FormerlySerializedAs("attackInitiationRange")]
        [SerializeField, Min(0.1f)] private float attackRadius = 2f;
        [Tooltip("3 - Distance to Player: distância a que o Kankropt pára (Idle2) durante a perseguição. " +
                 "Deve ser <= Raio de Ataque.")]
        [FormerlySerializedAs("stopRadius")]
        [SerializeField, Min(0.1f)] private float distanceToPlayer = 1.5f;
        [Tooltip("4 - Precisão de Ataque: margem extra além do Raio de Ataque em que o facing passa a seguir " +
                 "o PLAYER (e não a direção de movimento) durante a perseguição — o Kankropt chega ao golpe " +
                 "já alinhado com o alvo.")]
        [SerializeField, Min(0f)] private float attackPrecisionRadius = 1.5f;

        [Header("Attack Timing (sem AnimationEvents)")]
        [Tooltip("Tempo de espera entre o fim de um ataque e o início do seguinte (s).")]
        [SerializeField, Min(0f)] private float attackCooldown = 0.8f;
        [Tooltip("Número de frames dos clips de ataque (Attack1 e Attack2).")]
        [SerializeField, Min(1)] private int attackFrames = 24;
        [Tooltip("Frame rate de fallback, usado só se o clip não for encontrado no Animator.")]
        [SerializeField, Min(1f)] private float fallbackFrameRate = 24f;
        [Tooltip("Motion Speed (Speed do state) de Kan_Atack1 no Animator. Tem de coincidir com o state.")]
        [SerializeField, Min(0.1f)] private float attack1MotionSpeed = 1f;
        [Tooltip("Motion Speed (Speed do state) de Kan_Atack2 no Animator. Tem de coincidir com o state.")]
        [SerializeField, Min(0.1f)] private float attack2MotionSpeed = 1f;
        [Tooltip("Nome (total ou parcial) do CLIP do ataque 1, usado para ler o frame rate.")]
        [SerializeField] private string attack1ClipName = "Atack1";
        [Tooltip("Nome (total ou parcial) do CLIP do ataque 2, usado para ler o frame rate.")]
        [SerializeField] private string attack2ClipName = "Atack2";
        [Tooltip("Motion Speed (Speed do state) de Kan_Combo_All no Animator. Tem de coincidir com o state.")]
        [SerializeField, Min(0.1f)] private float combo1MotionSpeed = 1f;
        [Tooltip("Motion Speed (Speed do state) de Kan_Combo2 no Animator. Tem de coincidir com o state.")]
        [SerializeField, Min(0.1f)] private float combo2MotionSpeed = 1f;
        [Tooltip("Nome (total ou parcial) do CLIP do combo 1, usado para ler o frame rate.")]
        [SerializeField] private string combo1ClipName = "Combo_All";
        [Tooltip("Nome (total ou parcial) do CLIP do combo 2, usado para ler o frame rate.")]
        [SerializeField] private string combo2ClipName = "Combo2";
        [Tooltip("Probabilidade (0-1) de o Combo1 encadear para o Combo2 (sequência de combos). " +
                 "0 = nunca encadeia (só 1 combo), 1 = sempre a sequência completa.")]
        [SerializeField, Range(0f, 1f)] private float comboChainChance = 0.5f;

        [Header("Attack Animator Sync")]
        [Tooltip("Nome EXATO do STATE de Idle no Animator. Usado para forçar a saída dos states de ataque " +
                 "quando o golpe termina (o controller do Kankropt não tem transições de saída deles).")]
        [SerializeField] private string idleStateName = "Kan_Idle";
        [Tooltip("Nome EXATO do STATE do ataque 1 no Animator. O Kankropt só se move depois de o Animator sair deste state.")]
        [SerializeField] private string attack1StateName = "Kan_Atack1";
        [Tooltip("Nome EXATO do STATE do ataque 2 no Animator.")]
        [SerializeField] private string attack2StateName = "Kan_Atack2";
        [Tooltip("Nome EXATO do STATE do combo 1 no Animator (usado no sync e no matching do EnemyHeavyAttack).")]
        [SerializeField] private string combo1StateName = "Kan_Combo_All";
        [Tooltip("Nome EXATO do STATE do combo 2 no Animator.")]
        [SerializeField] private string combo2StateName = "Kan_Combo2";
        [Tooltip("Layer do Animator onde estão os states de ataque.")]
        [SerializeField, Min(0)] private int animatorLayer = 0;
        [Tooltip("Tempo máximo extra (s) a esperar que o Animator saia do state de ataque, depois da duração do golpe. " +
                 "Depois deste limite, força o regresso ao Kan_Idle.")]
        [SerializeField, Min(0f)] private float attackSafetyMargin = 0.5f;

        [Header("Weapon Hitbox")]
        [Tooltip("Hitbox da espada. A janela de dano abre/fecha via Animation Events nos clips de ataque " +
                 "(funções WeaponHitboxEnable / WeaponHitboxDisable deste componente). " +
                 "Auto-resolvida em children se vazio. O DANO é configurado diretamente na EnemyWeaponHitbox " +
                 "(campo Damage no Inspector dela) — quem causa dano ao Player é a hitbox, não este controller.")]
        [SerializeField] private EnemyWeaponHitbox weaponHitbox;

        [Header("Sword VFX (Animation Events)")]
        [Tooltip("ParticleSystem do efeito da espada (na lâmina). PlaySwordVFX / StopSwordVFX via " +
                 "Animation Events nos clips de ataque — Play na frame do golpe, Stop no fim, sem loop. " +
                 "Se vazio, auto-resolvido em children.")]
        [SerializeField] private ParticleSystem swordVFX;

        [Header("Hurt & Death (Animator)")]
        [Tooltip("Nome EXATO do STATE de Hurt no Animator. Enquanto estiver a tocar, o Kankropt fica parado (stagger).")]
        [SerializeField] private string hurtStateName = "Kan_Hurt";
        [Tooltip("Nome EXATO do STATE de Death no Animator. No fim da animação o corpo assenta: " +
                 "Colliders em Trigger + Rigidbody Kinematic.")]
        [SerializeField] private string deathStateName = "Kan_Death";
        [Tooltip("Parâmetro Trigger do Hurt (usado por TriggerHurt()).")]
        [SerializeField] private string hurtParameterName = "Hurt";
        [Tooltip("Parâmetro Trigger da Death (usado por Die()).")]
        [SerializeField] private string deathParameterName = "Death";
        [Tooltip("Se um hit cancela o ataque em curso (recomendado): solta a trava física e retoma a IA " +
                 "logo que a animação de Hurt acabe, em vez de ficar parado até ao fim do golpe cancelado " +
                 "(que podia ser 2s num combo ou 3.7s na sequência Combo1+Combo2).")]
        [SerializeField] private bool cancelAttackOnHurt = true;

        [Header("Health Settings")]
        [Tooltip("Vida máxima do Kankropt. A arma do Player causa dano via IDamageable.")]
        [SerializeField, Min(1f)] private float maxHealth = 250f;

        // NOTA: o dano que o Kankropt INFLIGE no Player vive exclusivamente na EnemyWeaponHitbox
        // (campo Damage no Inspector da hitbox). Este controller apenas abre/fecha a janela de
        // dano via Animation Events — não aplica dano a ninguém.

        [Header("Camera Shake (Cinemachine Impulse)")]
        [Tooltip("Componente CinemachineImpulseSource anexado ao Kankropt. Gera impulso quando o Kankropt " +
                 "leva dano e no impacto do corpo ao chão na morte (via Animation Event GenerateDeathImpact). " +
                 "Se vazio, auto-resolvido no próprio GameObject.")]
        [SerializeField] private CinemachineImpulseSource impulseSource;

        [Header("Audio Settings (SoundData — Element + para variar)")]
        [Tooltip("AudioSource do Kankropt. Se vazio, é adicionado automaticamente (3D, playOnAwake off).")]
        [SerializeField] private AudioSource audioSource;
        [Tooltip("Sons de passos (Element +): tocados pelos Animation Events FootR / FootL nos clips.")]
        [SerializeField] private SoundData[] footstepSounds;
        [Tooltip("Sons de raiva (Element +): tocados quando o Kankropt entra em Chase (deteção do Player).")]
        [SerializeField] private SoundData[] angerSounds;
        [Tooltip("Sons de impacto (Element +): tocados sempre que a espada do Player atinge o Kankropt " +
                 "(TakeDamage), no impacto do corpo ao chão na morte (Animation Event GenerateDeathImpact) " +
                 "e via Animation Event PlaySound 'Impact'.")]
        [SerializeField] private SoundData[] impactSounds;
        [Tooltip("Sons de dor (Element +): tocados quando o Kankropt leva dano e sobrevive (Hurt).")]
        [SerializeField] private SoundData[] hurtSounds;
        [Tooltip("Sons de morte (Element +): tocados no momento da morte (Trigger Death).")]
        [SerializeField] private SoundData[] deathSounds;
        [Tooltip("Sons da espada (Element +): tocados no início do ataque (swing).")]
        [SerializeField] private SoundData[] swordSounds;

        [Header("Facing (8 Direções)")]
        [Tooltip("Direção inicial: ativo = Este (direita), inativo = Oeste (esquerda). O facing segue " +
                 "8 direções (snap de 45°) em movimento, patrulha e perseguição.")]
        [SerializeField] private bool initialFacingEast = true;

        [Header("Animator Settings")]
        [SerializeField] private string movingParameterName = "Walk";
        [SerializeField] private string runParameterName = "Run";
        [SerializeField] private string velocityParameterName = "Velocity";
        [SerializeField] private string attack1ParameterName = "Attack1";
        [SerializeField] private string attack2ParameterName = "Attack2";
        [Tooltip("Parâmetros Trigger dos combos (adicionar Combo1/Combo2 ao Animator como Trigger).")]
        [SerializeField] private string combo1ParameterName = "Combo1";
        [SerializeField] private string combo2ParameterName = "Combo2";
        [Tooltip("Parâmetro Bool: true enquanto o Kankropt está parado junto do Player (Idle2). " +
                 "Em false volta ao Idle1.")]
        [SerializeField] private string idle2ParameterName = "Idle2";
        [Tooltip("Variação mínima de Velocity para reescrever o parâmetro.")]
        [SerializeField, Min(0f)] private float velocityWriteEpsilon = 0.01f;

        [Header("Debug Settings")]
        [SerializeField] private bool enableDebugLogs = false;
        [Tooltip("Desenha waypoints, ligações da patrulha e os raios na Scene view.")]
        [SerializeField] private bool drawGizmos = true;

        private const float PlayerLookupInterval = 0.5f;

        private const RigidbodyConstraints FreeConstraints = RigidbodyConstraints.FreezeRotation;
        private const RigidbodyConstraints LockedConstraints =
            RigidbodyConstraints.FreezeRotation |
            RigidbodyConstraints.FreezePositionX |
            RigidbodyConstraints.FreezePositionZ;

        private static readonly Vector3[] EightDirections =
        {
            new Vector3(0f, 0f, 1f),
            new Vector3(1f, 0f, 1f).normalized,
            new Vector3(1f, 0f, 0f),
            new Vector3(1f, 0f, -1f).normalized,
            new Vector3(0f, 0f, -1f),
            new Vector3(-1f, 0f, -1f).normalized,
            new Vector3(-1f, 0f, 0f),
            new Vector3(-1f, 0f, 1f).normalized
        };

        private KankroptState state = KankroptState.Idle;
        private int patrolIndex = -1;
        private float idleTimer;
        private Vector3 moveDirection;
        private Vector3 facingDirection = Vector3.right;
        private Transform player;
        private PlayerBrain playerBrain;
        private float nextPlayerLookupTime;
        private float attackCooldownTimer;
        private float attack1Duration;
        private float attack2Duration;
        private float combo1Duration;
        private float combo2Duration;

        // Controlo do ataque em curso.
        private float attackElapsed;
        private float attackMinDuration;
        private int currentAttackStateHash;
        private int attack1StateHash;
        private int attack2StateHash;
        private int combo1StateHash;
        private int combo2StateHash;
        private int hurtStateHash;
        private int deathStateHash;
        private int idleStateHash;

        // Morte: isDead desliga a IA no início do state de Death; corpseSettled converte o corpo
        // (Colliders → Trigger, Rigidbody → Kinematic) no fim da animação.
        private bool isDead;
        private bool corpseSettled;
        private float currentHealth;

        // Recuo: componente KnockbackReceiver (na raiz) controla a velocidade enquanto IsStunned.
        // Durante esse intervalo o controller NÃO escreve velocidade — senão cancelava o recuo.
        private KnockbackReceiver knockback;
        private bool IsKnockedBack => knockback != null && knockback.IsStunned;

        // Ataque pesado (opcional): se existir um EnemyHeavyAttack na raiz, informa o nome
        // do golpe escolhido em EnterAttack. O PlayerHealth usa isso para knockdown + dano
        // mesmo com block. Qualquer enemy humanoid pode usar o mesmo padrão.
        private EnemyHeavyAttack heavyAttack;

        // true = Idle parado junto do Player (Idle2), à espera do cooldown para atacar.
        private bool chaseHoldActive;

        // true = depois do Idle1 retoma o waypoint atual (em vez de avançar para o seguinte).
        private bool resumeCurrentWaypoint;

        // Trava lógica: enquanto true, não há movimento nem rotação (ataque em curso).
        private bool movementLocked;

        // Segurança de chão: última posição válida com chão por baixo (usada pela rede do abismo).
        private Vector3 lastGroundedPosition;
        private bool hasLastGroundedPosition = false;

        // Trava física: Rigidbody com Freeze Position X/Z durante o ataque.
        private bool physicsLocked;

        private int attack1Hash;
        private int attack2Hash;
        private bool hasAttack1;
        private bool hasAttack2;
        private int combo1Hash;
        private int combo2Hash;
        private bool hasCombo1;
        private bool hasCombo2;
        private int hurtHash;
        private int deathHash;
        private bool hasHurt;
        private bool hasDeath;
        private int idle2Hash;
        private bool hasIdle2;
        private bool lastSentIdle2;

        private int movingHash;
        private int runHash;
        private int velocityHash;
        private bool hasMoving;
        private bool hasRun;
        private bool hasVelocity;
        private bool lastSentMoving;
        private bool lastSentRun;
        private float lastSentVelocity = -1f;

        public KankroptState CurrentState => state;
        public bool IsWalking => state == KankroptState.Walk;
        public bool IsChasing => state == KankroptState.Chase;
        public bool IsAttacking => state == KankroptState.Attack;
        public bool IsHoldingAtPlayer => chaseHoldActive;

        public float DetectionRadius => detectionRadius;
        public float AttackRadius => attackRadius;
        public float DistanceToPlayerRange => distanceToPlayer;

        public float CurrentHealth => currentHealth;
        public float MaxHealth => maxHealth;
        public bool IsAlive => !isDead && currentHealth > 0f;

        // Eventos para UI/sistemas externos (mesma assinatura da EnemySpiderAI).
        public event System.Action<float, float> OnHealthChanged;
        public event System.Action OnDeath;

        // ---------------------------------------------------------------
        // DANO (IDamageable — usado pela arma do Player)
        // ---------------------------------------------------------------

        /// <summary>Recebe dano do Player. Com vida restante faz stagger (Hurt); a zero morre (Death).</summary>
        public void TakeDamage(float amount, float knockbackDistance = -1f)
        {
            if (isDead || amount <= 0f) return;

            currentHealth = Mathf.Max(0f, currentHealth - amount);

            OnHealthChanged?.Invoke(currentHealth, maxHealth);

            GenerateImpulse();

            // Impacto da arma do Player no corpo do Kankropt (toca em TODOS os hits,
            // incluindo o golpe fatal). A voz de dor (hurtSounds) toca por cima, em seguida.
            PlayRandomSound(impactSounds);

            if (enableDebugLogs)
                Debug.Log($"[{nameof(KankroptController)}] Levou {amount:F1} de dano. HP: {currentHealth:F0}/{maxHealth:F0}.", this);

            if (currentHealth <= 0f)
            {
                Die();
                return;
            }

            PlayRandomSound(hurtSounds);
            TriggerHurt();
        }

        // ---------------------------------------------------------------
        // WEAPON HITBOX (Animation Events)
        // ---------------------------------------------------------------

        // Animation Events só chamam métodos no mesmo GameObject do Animator (Kankropt).
        // A hitbox está na espada (filho), por isso estes wrappers públicos fazem a ponte:
        // colocar nos clips Kan_Atack1/Kan_Atack2 na frame certa de cada golpe.

        /// <summary>Abre a janela de dano da espada. Chamar por Animation Event na frame em que a lâmina começa a ferir.</summary>
        public void WeaponHitboxEnable()
        {
            if (weaponHitbox == null) weaponHitbox = GetComponentInChildren<EnemyWeaponHitbox>();
            if (weaponHitbox != null)
            {
                weaponHitbox.BeginSwing();
                if (enableDebugLogs)
                    Debug.Log($"[{nameof(KankroptController)}] Janela de dano da espada ABERTA.", this);
            }
            else
            {
                Debug.LogWarning($"[{nameof(KankroptController)}] WeaponHitboxEnable: nenhuma EnemyWeaponHitbox " +
                                 "encontrada — coloca o componente (com Collider em Trigger) na espada.", this);
            }
        }

        /// <summary>Fecha a janela de dano da espada. Chamar por Animation Event na frame em que o golpe deixa de ferir.</summary>
        public void WeaponHitboxDisable()
        {
            if (weaponHitbox == null) weaponHitbox = GetComponentInChildren<EnemyWeaponHitbox>();
            if (weaponHitbox != null)
            {
                weaponHitbox.EndSwing();
                if (enableDebugLogs)
                    Debug.Log($"[{nameof(KankroptController)}] Janela de dano da espada FECHADA.", this);
            }
        }

        private void Reset()
        {
            body = GetComponent<Rigidbody>();
            animator = GetComponentInChildren<Animator>();
            weaponHitbox = GetComponentInChildren<EnemyWeaponHitbox>();
        }

        private void OnValidate()
        {
            // Hierarquia: distanceToPlayer <= attackRadius < detectionRadius.
            if (attackRadius >= detectionRadius)
                attackRadius = Mathf.Max(0.1f, detectionRadius - 0.1f);

            if (distanceToPlayer > attackRadius)
                distanceToPlayer = attackRadius;

            if (chaseSpeed < walkSpeed) chaseSpeed = walkSpeed;
        }

        private void Awake()
        {
            if (body == null) body = GetComponent<Rigidbody>();
            if (animator == null) animator = GetComponentInChildren<Animator>();
            if (weaponHitbox == null) weaponHitbox = GetComponentInChildren<EnemyWeaponHitbox>();
            if (heavyAttack == null) heavyAttack = GetComponentInChildren<EnemyHeavyAttack>();
            if (impulseSource == null) impulseSource = GetComponent<CinemachineImpulseSource>();
            if (swordVFX == null) swordVFX = GetComponentInChildren<ParticleSystem>();

            // Dano da espada: configurado na própria EnemyWeaponHitbox (Inspector).

            ConfigureSwordVFX();

            knockback = GetComponent<KnockbackReceiver>();
            if (knockback == null)
                knockback = gameObject.AddComponent<KnockbackReceiver>();

            EnsureAudioSources();

            facingDirection = initialFacingEast ? Vector3.right : Vector3.left;
            currentHealth = maxHealth;

            attack1StateHash = Animator.StringToHash(attack1StateName);
            attack2StateHash = Animator.StringToHash(attack2StateName);
            combo1StateHash = Animator.StringToHash(combo1StateName);
            combo2StateHash = Animator.StringToHash(combo2StateName);
            hurtStateHash = Animator.StringToHash(hurtStateName);
            deathStateHash = Animator.StringToHash(deathStateName);
            idleStateHash = Animator.StringToHash(idleStateName);

            ConfigureBody();
            ApplyFacingRotation();
            CacheAnimatorParameters();
            CacheAttackDurations();
        }

        private void Start()
        {
            if (HasValidPatrol())
            {
                AdvancePatrol();
            }
            else
            {
                if (enableDebugLogs)
                    Debug.LogWarning("[KankroptController] Sem waypoints válidos — Kankropt fica em Idle.", this);
                EnterIdle();
            }
        }

        private void OnDisable()
        {
            // Segurança: nunca deixar hitbox ligada, trigger pendente ou física congelada se o objeto
            // for desativado a meio do ataque.
            if (state == KankroptState.Attack)
            {
                if (weaponHitbox != null) weaponHitbox.EndSwing();

                state = KankroptState.Idle;
                chaseHoldActive = false;
                idleTimer = idleDuration;
            }

            ClearAttackTriggers();
            movementLocked = false;
            SetPhysicsLock(false);
        }

        // Toda a lógica corre no FixedUpdate: decisões e física no mesmo passo (determinístico).
        private void FixedUpdate()
        {
            // Root Motion nunca pode mexer no Kankropt: o movimento é 100% do Rigidbody.
            if (animator != null && animator.applyRootMotion)
                animator.applyRootMotion = false;

            // Morte detetada pelo state do Animator (funciona com trigger manual ou por script).
            if (!isDead && IsDeathStatePlaying())
                EnterDeath();

            if (isDead)
            {
                TickDead();
                UpdateAnimator();
                return;
            }

            // Rede de segurança do abismo: rastreia a última posição com chão e recoloca o
            // Kankropt se cair abaixo do limite (borda da plataforma ou atravessar o chão).
            if (body != null && !body.isKinematic)
            {
                if (body.position.y < voidFallLimitY)
                    RecoverFromVoid();
                else if (HasGroundBelow())
                {
                    lastGroundedPosition = body.position;
                    hasLastGroundedPosition = true;
                }
            }

            // Hurt: stagger — parado enquanto a animação de Hurt estiver a tocar.
            if (IsHurtStatePlaying())
            {
                // O controller do Kankropt não tem transição de saída de Kan_Hurt: quando o clip
                // termina (normalizedTime >= 1), força o regresso ao Kan_Idle — senão o stagger
                // nunca acabava.
                if (animator != null && animator.runtimeAnimatorController != null &&
                    !animator.IsInTransition(animatorLayer))
                {
                    AnimatorStateInfo currentHurt = animator.GetCurrentAnimatorStateInfo(animatorLayer);
                    if (currentHurt.shortNameHash == hurtStateHash && currentHurt.normalizedTime >= 1f)
                        ForceReturnToIdle();
                }

                // O hit chegou possivelmente durante o ataque, que congelou X/Z. Com a trava
                // ativa o KnockbackReceiver escreve velocidade mas o corpo NÃO se move — e o
                // early-return abaixo impedia SetPhysicsLock(false) de correr. Soltar aqui
                // para o recuo ter efeito durante o stagger.
                if (physicsLocked)
                    SetPhysicsLock(false);

                // O cooldown também corre durante o stagger — senão ficava congelado
                // enquanto o KnockbackReceiver durar e a recuperação alongava sem motivo.
                if (attackCooldownTimer > 0f)
                    attackCooldownTimer -= Time.fixedDeltaTime;

                ApplyStopMovement();
                UpdateAnimator();
                return;
            }

            if (attackCooldownTimer > 0f)
                attackCooldownTimer -= Time.fixedDeltaTime;

            UpdatePlayerReference();
            UpdateDetection();

            // Física congelada exatamente enquanto o estado for Attack — mas NÃO durante o recuo,
            // senão o KnockbackReceiver escreve velocidade e os constraints Freeze X/Z anulam-na.
            SetPhysicsLock(state == KankroptState.Attack && !IsKnockedBack);

            switch (state)
            {
                case KankroptState.Chase:
                    TickChase();
                    break;
                case KankroptState.Walk:
                    TickWalk();
                    break;
                case KankroptState.Idle:
                    TickIdle();
                    break;
                case KankroptState.Attack:
                    TickAttack();
                    break;
            }

            // Garantia final: com a trava ativa, a velocidade horizontal é sempre zero.
            if (movementLocked)
                ApplyStopMovement();

            SetPhysicsLock(state == KankroptState.Attack && !IsKnockedBack);

            UpdateAnimator();
        }

        // ---------------------------------------------------------------
        // ESTADOS
        // ---------------------------------------------------------------

        // Chase: só corre atrás do Player. Ao alcançar a Distance to Player pára (Idle2) — nunca ataca em movimento.
        private void TickChase()
        {
            if (!HasPlayer() || body == null)
            {
                AbandonChase();
                return;
            }

            Vector3 toPlayer = FlatVector(player.position - body.position);

            if (toPlayer.sqrMagnitude <= distanceToPlayer * distanceToPlayer)
            {
                EnterAttackHold();
                return;
            }

            moveDirection = SnapToEightDirections(toPlayer);

            // Precisão de ataque: perto da zona de ataque o facing segue o PLAYER
            // (não a direção de movimento) — chega ao golpe já alinhado com o alvo.
            if (distanceToPlayer <= attackRadius + attackPrecisionRadius)
                FacePlayer();
            else
                UpdateFacing(moveDirection);

            ApplyMovementAtSpeed(chaseSpeed);
        }

        private void TickWalk()
        {
            if (body == null)
            {
                EnterIdle();
                return;
            }

            Transform target = GetPatrolTarget();
            if (target == null)
            {
                EnterIdle();
                return;
            }

            Vector3 toTarget = FlatVector(target.position - body.position);

            if (toTarget.sqrMagnitude <= waypointStopDistance * waypointStopDistance)
            {
                resumeCurrentWaypoint = false;
                EnterIdle();
                return;
            }

            moveDirection = SnapToEightDirections(toTarget);
            UpdateFacing(moveDirection);
            ApplyMovementAtSpeed(walkSpeed);
        }

        private void TickIdle()
        {
            ApplyStopMovement();

            // Idle2: parado junto do Player. Olha para ele e ataca quando o cooldown terminar
            // E o Player estiver dentro do Raio de Ataque.
            if (chaseHoldActive)
            {
                FacePlayer();

                if (CanAttack() && DistanceToPlayer() <= attackRadius)
                    EnterAttack();
                return;
            }

            // Idle1: pausa da patrulha.
            idleTimer -= Time.fixedDeltaTime;
            if (idleTimer <= 0f && HasValidPatrol())
            {
                if (resumeCurrentWaypoint && GetPatrolTarget() != null)
                {
                    resumeCurrentWaypoint = false;
                    EnterWalk();
                }
                else
                {
                    AdvancePatrol();
                }
            }
        }

        private bool CanAttack()
        {
            return attackCooldownTimer <= 0f && HasPlayer();
        }

        private void TickAttack()
        {
            // Parado por completo até a animação terminar.
            ApplyStopMovement();

            attackElapsed += Time.fixedDeltaTime;

            // 1) A duração mínima do golpe (clip.length / motionSpeed) ainda não terminou.
            if (attackElapsed < attackMinDuration)
                return;

            // 2) A duração terminou, mas o Animator ainda está no state de ataque (ou a entrar nele):
            //    espera, com um limite de segurança.
            if (IsAttackAnimationPlaying() && attackElapsed < attackMinDuration + attackSafetyMargin)
                return;

            // O controller do Kankropt não tem transições de saída dos states de ataque:
            // se o Animator ainda estiver preso no golpe, força o regresso ao Kan_Idle.
            if (IsAttackAnimationPlaying())
                ForceReturnToIdle();

            ExitAttack();
        }

        // true enquanto o Animator estiver a tocar (ou a transitar para) o state do ataque atual.
        private bool IsAttackAnimationPlaying()
        {
            if (animator == null || animator.runtimeAnimatorController == null)
                return false;

            AnimatorStateInfo current = animator.GetCurrentAnimatorStateInfo(animatorLayer);
            if (current.shortNameHash == currentAttackStateHash && current.normalizedTime < 1f)
                return true;

            if (animator.IsInTransition(animatorLayer))
            {
                AnimatorStateInfo next = animator.GetNextAnimatorStateInfo(animatorLayer);
                if (next.shortNameHash == currentAttackStateHash)
                    return true;
            }

            return false;
        }

        // O controller atual do Kankropt não tem transições de saída de Kan_Atack1/Kan_Atack2/
        // Kan_Combo_All nem de Kan_Hurt. Este helper devolve o Animator ao Kan_Idle quando um
        // golpe ou o stagger termina — sem ele o Kankropt ficava preso no state para sempre.
        private void ForceReturnToIdle()
        {
            if (animator == null || animator.runtimeAnimatorController == null) return;

            animator.Play(idleStateHash, animatorLayer, 0f);
        }

        private void EnterAttack()
        {
            // Guarda rigorosa: só ataca com o Player válido E dentro do Raio de Ataque.
            if (!HasPlayer()) return;

            float distance = DistanceToPlayer();
            if (distance > attackRadius) return;

            state = KankroptState.Attack;
            chaseHoldActive = false;
            moveDirection = Vector3.zero;

            ApplyStopMovement();
            FacePlayer(); // última rotação permitida: depois fica travado até o fim do ataque.

            movementLocked = true;
            SetPhysicsLock(true);

            // Golpe aleatório entre os que EXISTEM no Animator:
            // 0 = Attack1, 1 = Attack2, 2 = Combo1, 3 = Combo2.
            int[] stateHashes = { attack1StateHash, attack2StateHash, combo1StateHash, combo2StateHash };
            string[] stateNames = { attack1StateName, attack2StateName, combo1StateName, combo2StateName };
            float[] durations = { attack1Duration, attack2Duration, combo1Duration, combo2Duration };
            bool[] hasFlags = { hasAttack1, hasAttack2, hasCombo1, hasCombo2 };

            int count = 0;
            for (int i = 0; i < hasFlags.Length; i++)
                if (hasFlags[i]) count++;

            if (count == 0)
            {
                if (enableDebugLogs)
                    Debug.LogWarning("[KankroptController] Sem golpes disponíveis (nenhum clip " +
                                     "de ataque encontrado no Animator).", this);
                return;
            }

            int pick = Random.Range(0, count);
            int option = -1;
            for (int i = 0; i < hasFlags.Length; i++)
            {
                if (!hasFlags[i]) continue;
                if (pick == 0) { option = i; break; }
                pick--;
            }

            int launchHash = stateHashes[option];
            attackMinDuration = durations[option];
            currentAttackStateHash = stateHashes[option];
            attackElapsed = 0f;

            // Cadeia de combos: o Combo1 pode encadear para o Combo2 (sequência) com
            // probabilidade comboChainChance. A trava física passa a cobrir os DOIS golpes e
            // o trigger Combo2 é disparado logo após o lançamento — o Animator consome-o na
            // transição Kan_Combo_All → Kan_Combo2 (com exit time). Sem trigger, o Combo1 sai
            // para Kan_Idle pela transição sem condições (só 1 combo).
            bool chain = option == 2 && hasCombo2 && Random.value < comboChainChance;
            if (chain)
            {
                attackMinDuration += durations[3];
                currentAttackStateHash = stateHashes[3];
            }

            // Avisa a EnemyHeavyAttack qual golpe começou (ela decide se é pesado
            // comparando com o array Heavy Attack Names configurado no Inspector).
            heavyAttack?.SetAttackName(chain ? combo2StateName : stateNames[option]);

            PlaySwordSound();

            // A janela de dano NÃO abre aqui: abre via Animation Event (WeaponHitboxEnable)
            // na frame exata em que a lâmina começa a ferir.

            if (animator != null)
            {
                ClearAttackTriggers();

                // Lançamento determinístico via Play: funciona com o controller atual do Kankropt,
                // que não tem Triggers Attack1/Attack2/Combo1/Combo2 nem transições a partir do Kan_Idle.
                animator.Play(launchHash, animatorLayer, 0f);

                if (chain)
                    animator.SetTrigger(combo2Hash);
            }

            if (enableDebugLogs)
                Debug.Log($"[KankroptController] {stateNames[option]} a {distance:F2}u (raio {attackRadius:F2}) — " +
                          $"física travada no mínimo {attackMinDuration:F3}s.", this);
        }

        /// <summary>
        /// Interrompe o ataque em curso (chamado pelo Clash de espadas via IClashInterruptible).
        /// Só age em Attack — fora dele não tem efeitos. Reaproveita o caminho normal de fim de
        /// golpe: liberta movimento/física, fecha a janela de hit e retoma a IA.
        /// </summary>
        public void InterruptAttack()
        {
            if (state != KankroptState.Attack) return;
            ExitAttack();
        }

        private void ExitAttack()
        {
            attackCooldownTimer = attackCooldown;
            movementLocked = false; // a animação terminou: movimento liberado.

            // Nunca deixar um trigger pendente: dispararia um ataque fora de hora.
            ClearAttackTriggers();

            // Segurança: se faltar o Animation Event Stop, o VFX nunca fica a emitir.
            StopSwordVFX();

            if (weaponHitbox != null)
                weaponHitbox.EndSwing();

            if (!HasPlayer())
            {
                AbandonChase();
                return;
            }

            float distance = DistanceToPlayer();

            if (distance <= attackRadius)
                EnterAttackHold();      // Player ainda na zona de ataque → Idle2 até o cooldown acabar.
            else if (distance <= detectionRadius)
                EnterChase();           // Player escapou da zona de ataque → Run.
            else
                AbandonChase();         // Player saiu da deteção → Idle1 e patrulha.
        }

        private void ClearAttackTriggers()
        {
            if (animator == null) return;

            if (hasAttack1) animator.ResetTrigger(attack1Hash);
            if (hasAttack2) animator.ResetTrigger(attack2Hash);
            if (hasCombo1) animator.ResetTrigger(combo1Hash);
            if (hasCombo2) animator.ResetTrigger(combo2Hash);
        }

        // ---------------------------------------------------------------
        // HURT & DEATH
        // ---------------------------------------------------------------

        // true enquanto o Animator estiver a tocar (ou a entrar) no state de Death.
        private bool IsDeathStatePlaying()
        {
            if (animator == null || animator.runtimeAnimatorController == null)
                return false;

            AnimatorStateInfo current = animator.GetCurrentAnimatorStateInfo(animatorLayer);
            if (current.shortNameHash == deathStateHash)
                return true;

            return animator.IsInTransition(animatorLayer) &&
                   animator.GetNextAnimatorStateInfo(animatorLayer).shortNameHash == deathStateHash;
        }

        // true enquanto o Animator estiver a tocar (ou a entrar) no state de Hurt.
        private bool IsHurtStatePlaying()
        {
            if (animator == null || animator.runtimeAnimatorController == null)
                return false;

            AnimatorStateInfo current = animator.GetCurrentAnimatorStateInfo(animatorLayer);
            if (current.shortNameHash == hurtStateHash)
                return true;

            return animator.IsInTransition(animatorLayer) &&
                   animator.GetNextAnimatorStateInfo(animatorLayer).shortNameHash == hurtStateHash;
        }

        // Morte detetada: desliga a IA por completo. O corpo só assenta quando a animação terminar.
        private void EnterDeath()
        {
            isDead = true;
            state = KankroptState.Idle;
            chaseHoldActive = false;
            moveDirection = Vector3.zero;
            movementLocked = true;

            // Sem recuo no cadáver (o golpe que mata não empurra o corpo durante a animação de morte).
            if (knockback != null)
                knockback.enabled = false;

            ClearAttackTriggers();

            if (weaponHitbox != null)
                weaponHitbox.EndSwing();

            ApplyStopMovement();
            SetPhysicsLock(false);

            if (enableDebugLogs)
                Debug.Log("[KankroptController] Death — IA desligada; corpo assenta no fim da animação.", this);
        }

        // Espera a animação de Death terminar (normalizedTime >= 1 ou saída do state)
        // e depois assenta o corpo: Colliders em Trigger + Rigidbody Kinematic.
        private void TickDead()
        {
            ApplyStopMovement();
            if (corpseSettled) return;

            if (animator != null && animator.runtimeAnimatorController != null)
            {
                AnimatorStateInfo current = animator.GetCurrentAnimatorStateInfo(animatorLayer);
                if (current.shortNameHash == deathStateHash && current.normalizedTime < 1f)
                    return;
            }

            SettleCorpse();
        }

        private void SettleCorpse()
        {
            corpseSettled = true;

            Collider[] colliders = GetComponentsInChildren<Collider>(true);
            for (int i = 0; i < colliders.Length; i++)
            {
                if (colliders[i] != null)
                    colliders[i].isTrigger = true;
            }

            if (body != null)
            {
                body.linearVelocity = Vector3.zero;
                body.angularVelocity = Vector3.zero;
                body.isKinematic = true;
            }

            if (enableDebugLogs)
                Debug.Log("[KankroptController] Corpo assentado — Colliders em Trigger, Rigidbody Kinematic.", this);
        }

        /// <summary>Dispara o Trigger de Hurt no Animator (stagger — fica parado durante a animação).</summary>
        public void TriggerHurt()
        {
            if (isDead) return;

            // Um hit recebido cancela o ataque em curso: sem isto o código ficava preso no
            // estado Attack até attackMinDuration acabar (até 3.67s na cadeia de combos) com
            // o Kankropt parado em Idle2 — o animator já tinha saído de Hurt há muito.
            if (cancelAttackOnHurt && state == KankroptState.Attack)
                InterruptAttack();

            if (animator != null && hasHurt)
                animator.SetTrigger(hurtHash);
        }

        /// <summary>Dispara o Trigger de Death no Animator (morte do Kankropt).</summary>
        public void Die()
        {
            if (isDead) return;

            isDead = true;
            EnterDeath();

            // Trigger + Play determinístico: o SetTrigger sozinho podia não ser consumido
            // (Animator no meio de outra transição não-interrompível) e o Kankropt ficava
            // em Idle em vez de morrer. O Play garante a entrada no state de Death.
            if (animator != null)
            {
                if (hasDeath)
                    animator.ResetTrigger(deathHash); // não deixar o trigger armado (re-dispararia a morte)

                animator.Play(deathStateHash, animatorLayer, 0f);
            }

            PlayRandomSound(deathSounds);

            OnDeath?.Invoke();
        }

        /// <summary>
        /// IMPACTO DO CORPO AO CHÃO NA MORTE. Chamar por Animation Event no clip de Death,
        /// na frame exata em que o corpo toca o chão — é o nome a escolher no evento.
        /// </summary>
        public void GenerateDeathImpact()
        {
            GenerateImpulse();
            PlayRandomSound(impactSounds);
        }

        /// <summary>Impulso de câmara (Cinemachine Impulse Source). Sem componente, não faz nada.
        /// Público para poder ser chamado diretamente por Animation Events (ex.: impacto do golpe).</summary>
        public void GenerateImpulse()
        {
            if (impulseSource == null) return;

            impulseSource.GenerateImpulse();

            if (enableDebugLogs)
                Debug.Log($"[{nameof(KankroptController)}] Impulso de câmara gerado.", this);
        }

        /// <summary>Versão com força (para Animation Events com Float definido, ex.: GenerateImpulse 1.5).
        /// O Unity Animation Event tenta primeiro a assinatura com o parâmetro do evento; com esta
        /// sobrecarga o evento com Float funciona sem avisos na consola.</summary>
        public void GenerateImpulse(float strength)
        {
            if (impulseSource == null) return;

            impulseSource.GenerateImpulse(Mathf.Max(0f, strength));

            if (enableDebugLogs)
                Debug.Log($"[{nameof(KankroptController)}] Impulso de câmara gerado (força {strength:F2}).", this);
        }

        // ---------------------------------------------------------------
        // ÁUDIO (SoundData — Element + para variar)
        // ---------------------------------------------------------------

        /// <summary>
        /// Toca um som do Kankropt por NOME — para usar em Animation Events com parâmetro String.
        /// functionName: PlaySound | String Parameter: Footstep, Anger, Impact, Hurt, Death ou Sword
        /// (insensível a maiúsculas). Escolhe uma variação ao acaso no respetivo array Element(+).
        /// </summary>
        public void PlaySound(string soundName)
        {
            if (string.IsNullOrEmpty(soundName)) return;

            if (string.Equals(soundName, "Footstep", System.StringComparison.OrdinalIgnoreCase))
                PlayRandomSound(footstepSounds);
            else if (string.Equals(soundName, "Anger", System.StringComparison.OrdinalIgnoreCase))
                PlayRandomSound(angerSounds);
            else if (string.Equals(soundName, "Impact", System.StringComparison.OrdinalIgnoreCase))
                PlayRandomSound(impactSounds);
            else if (string.Equals(soundName, "Hurt", System.StringComparison.OrdinalIgnoreCase))
                PlayRandomSound(hurtSounds);
            else if (string.Equals(soundName, "Death", System.StringComparison.OrdinalIgnoreCase))
                PlayRandomSound(deathSounds);
            else if (string.Equals(soundName, "Sword", System.StringComparison.OrdinalIgnoreCase))
                PlayRandomSound(swordSounds);
            else
                Debug.LogWarning($"[{nameof(KankroptController)}] PlaySound: nome desconhecido '{soundName}'. " +
                                 "Usa: Footstep, Anger, Impact, Hurt, Death ou Sword.", this);
        }

        /// <summary>Som de passo (pé direito) — Animation Event nos clips de andar/atacar.</summary>
        public void FootR()
        {
            PlayRandomSound(footstepSounds);
        }

        /// <summary>Som de passo (pé esquerdo) — Animation Event nos clips de andar/atacar.</summary>
        public void FootL()
        {
            PlayRandomSound(footstepSounds);
        }

        /// <summary>Som da espada (swing) — tocado no início de cada ataque.</summary>
        private void PlaySwordSound()
        {
            PlayRandomSound(swordSounds);
        }

        // Garante comportamento de burst por golpe: sem loop, sem auto-play.
        private void ConfigureSwordVFX()
        {
            if (swordVFX == null) return;

            var main = swordVFX.main;
            main.playOnAwake = false;
            main.loop = false;
        }

        /// <summary>
        /// VFX DA ESPADA — chamar por Animation Event no clip de ataque, na frame em que a lâmina
        /// começa a golpear. Limpa partículas antigas antes de tocar (burst sempre igual).
        /// </summary>
        public void PlaySwordVFX()
        {
            if (swordVFX == null) return;

            swordVFX.Clear(true);
            swordVFX.Play(true);
        }

        /// <summary>
        /// VFX DA ESPADA — chamar por Animation Event no fim do golpe. Para de emitir e limpa,
        /// garantindo que nunca fica em loop.
        /// </summary>
        public void StopSwordVFX()
        {
            if (swordVFX == null) return;

            swordVFX.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }

        // Cria a AudioSource se não existir (3D, playOnAwake off) — mesmo padrão da EnemySpiderAI.
        private void EnsureAudioSources()
        {
            if (audioSource != null) return;

            audioSource = GetComponent<AudioSource>();
            if (audioSource == null)
            {
                audioSource = gameObject.AddComponent<AudioSource>();
                audioSource.playOnAwake = false;
                audioSource.spatialBlend = 1f;
            }
        }

        // Escolhe um SoundData ao acaso e toca-o com pitch/volume/alcance próprios.
        private void PlayRandomSound(SoundData[] sounds)
        {
            if (sounds == null || sounds.Length == 0) return;

            PlayOne(sounds[Random.Range(0, sounds.Length)]);
        }

        // Toca um único SoundData com pitch/volume/alcance próprios (via PlayOneShot).
        private void PlayOne(SoundData selectedSound)
        {
            if (selectedSound == null || selectedSound.clip == null) return;
            if (audioSource == null) return;

            audioSource.pitch = selectedSound.GetPitch();
            audioSource.minDistance = selectedSound.minDistance;
            audioSource.maxDistance = selectedSound.maxDistance;
            audioSource.PlayOneShot(selectedSound.clip, selectedSound.volume);

            if (enableDebugLogs)
                Debug.Log($"[{nameof(KankroptController)}] Som: '{selectedSound.clip.name}'.", this);
        }

        /// <summary>
        /// Toca DIRETAMENTE um asset SoundData (SFX) — para usar em Animation Events:
        /// functionName: PlaySFX | Object Parameter: arrasta o asset SoundData para o campo Object.
        /// Não usa os arrays Element(+) nem aleatoriedade — toca exatamente o SFX indicado.
        /// </summary>
        public void PlaySFX(SoundData sfx)
        {
            if (sfx == null)
            {
                Debug.LogWarning($"[{nameof(KankroptController)}] PlaySFX: nenhum SoundData no Object Parameter.", this);
                return;
            }

            PlayOne(sfx);
        }

        private void EnterChase()
        {
            chaseHoldActive = false;
            state = KankroptState.Chase;

            PlayRandomSound(angerSounds);

            if (enableDebugLogs)
                Debug.Log("[KankroptController] Chase (Run) — a perseguir o Player.", this);
        }

        // Pára (Idle2) junto do Player, à espera de poder atacar.
        private void EnterAttackHold()
        {
            state = KankroptState.Idle;
            chaseHoldActive = true;
            moveDirection = Vector3.zero;

            if (enableDebugLogs)
                Debug.Log("[KankroptController] Distance to Player — Idle2 virado para o Player.", this);
        }

        // Player perdido/morto/fora da deteção: Idle1 e depois retoma a patrulha.
        private void AbandonChase()
        {
            chaseHoldActive = false;
            resumeCurrentWaypoint = HasValidPatrol() && patrolIndex >= 0;
            EnterIdle();
        }

        private void EnterWalk()
        {
            state = KankroptState.Walk;

            if (enableDebugLogs)
                Debug.Log($"[KankroptController] Walk → waypoint {patrolIndex} ({GetPatrolTarget()?.name}).", this);
        }

        private void EnterIdle()
        {
            state = KankroptState.Idle;
            idleTimer = idleDuration;
            moveDirection = Vector3.zero;

            if (enableDebugLogs)
                Debug.Log($"[KankroptController] Idle1 ({idleDuration:F2}s) — facing mantido.", this);
        }

        private void AdvancePatrol()
        {
            patrolIndex = FindNextValidIndex(patrolIndex);
            if (patrolIndex < 0)
            {
                EnterIdle();
                return;
            }

            EnterWalk();
        }

        // ---------------------------------------------------------------
        // DETEÇÃO (distância plana, sem raycasts)
        // ---------------------------------------------------------------

        private void UpdatePlayerReference()
        {
            if (playerTarget != null && !playerTarget.gameObject.activeInHierarchy)
            {
                playerTarget = null;
                player = null;
                playerBrain = null;
            }
            else if (player != null && !player.gameObject.activeInHierarchy)
            {
                player = null;
                playerBrain = null;
            }

            if (playerTarget != null)
            {
                SetPlayer(playerTarget);
                return;
            }

            if (player != null) return;

            if (Time.time < nextPlayerLookupTime) return;
            nextPlayerLookupTime = Time.time + PlayerLookupInterval;

            GameObject candidate = GameObject.FindGameObjectWithTag(playerTag);
            if (candidate != null) SetPlayer(candidate.transform);
        }

        private void SetPlayer(Transform target)
        {
            if (player == target) return;

            player = target;
            playerBrain = target != null ? target.GetComponentInParent<PlayerBrain>() : null;
        }

        private bool HasPlayer()
        {
            if (player == null || !player.gameObject.activeInHierarchy) return false;
            if (playerBrain != null && !playerBrain.IsAlive) return false;
            return true;
        }

        /// <summary>Distância no plano XZ entre o Kankropt e o Player (ignora diferenças de altura).</summary>
        private float DistanceToPlayer()
        {
            if (player == null) return Mathf.Infinity;

            Vector3 origin = body != null ? body.position : transform.position;
            return FlatVector(player.position - origin).magnitude;
        }

        private void UpdateDetection()
        {
            // Durante o ataque a deteção NUNCA interrompe a animação:
            // o ExitAttack decide o que fazer quando a animação terminar.
            if (state == KankroptState.Attack)
                return;

            bool engaged = state == KankroptState.Chase || chaseHoldActive;

            if (!HasPlayer())
            {
                if (engaged)
                {
                    if (enableDebugLogs)
                        Debug.Log("[KankroptController] Player inválido — regressar à patrulha.", this);
                    AbandonChase();
                }
                return;
            }

            float distance = DistanceToPlayer();

            if (engaged)
            {
                // Player saiu do Raio de Detecção → Idle1 e patrulha.
                if (distance > detectionRadius)
                {
                    if (enableDebugLogs)
                        Debug.Log("[KankroptController] Player fora do Raio de Detecção — regressar à patrulha.", this);
                    AbandonChase();
                    return;
                }

                // Parado em Idle2 mas o Player saiu do Raio de Ataque → volta a perseguir (Run).
                if (chaseHoldActive && distance > attackRadius)
                    EnterChase();
                return;
            }

            // Patrulha/Idle1: Player entrou no Raio de Detecção → persegue.
            if (distance <= detectionRadius)
                EnterChase();
        }

        // ---------------------------------------------------------------
        // PATRULHA
        // ---------------------------------------------------------------

        private bool HasValidPatrol()
        {
            if (patrolPoints == null) return false;
            for (int i = 0; i < patrolPoints.Length; i++)
            {
                if (patrolPoints[i] != null) return true;
            }
            return false;
        }

        private int FindNextValidIndex(int from)
        {
            if (patrolPoints == null || patrolPoints.Length == 0) return -1;

            for (int n = 1; n <= patrolPoints.Length; n++)
            {
                int index = (from + n) % patrolPoints.Length;
                if (patrolPoints[index] != null) return index;
            }
            return -1;
        }

        private Transform GetPatrolTarget()
        {
            if (patrolPoints == null || patrolIndex < 0 || patrolIndex >= patrolPoints.Length) return null;
            return patrolPoints[patrolIndex];
        }

        // ---------------------------------------------------------------
        // MOVIMENTO (Rigidbody, plano XZ)
        // ---------------------------------------------------------------

        private static Vector3 FlatVector(Vector3 v)
        {
            v.y = 0f;
            return v;
        }

        private void ApplyMovementAtSpeed(float speed)
        {
            if (body == null) return;

            // Recuo em curso: o KnockbackReceiver controla a velocidade neste intervalo.
            if (IsKnockedBack) return;

            // Trava rígida: sem movimento enquanto o ataque não terminar.
            if (movementLocked || state == KankroptState.Attack)
            {
                ApplyStopMovement();
                return;
            }

            // Segurança de borda: só anda se houver chão à frente do movimento
            // (não persegue o Player para fora da plataforma / não cai no abismo).
            if (!IsKnockedBack && !HasGroundAhead(moveDirection))
            {
                ApplyStopMovement();
                return;
            }

            Vector3 desired = moveDirection * speed;

            if (body.isKinematic)
            {
                body.MovePosition(body.position + desired * Time.fixedDeltaTime);
                return;
            }

            // Velocidade direta (retrô). Preserva gravidade e corta impulsos ascendentes de despenetração.
            Vector3 v = body.linearVelocity;
            body.linearVelocity = new Vector3(desired.x, Mathf.Min(v.y, 0f), desired.z);
        }

        // True se existe chão por baixo do Kankropt (sonda vertical curta, ignora triggers).
        private bool HasGroundBelow()
        {
            if (body == null) return true;

            Vector3 origin = body.position + Vector3.up * groundProbeOriginHeight;
            return Physics.Raycast(origin, Vector3.down, groundProbeOriginHeight + groundProbeDepth,
                                   groundMask, QueryTriggerInteraction.Ignore);
        }

        // True se existe chão sob o ponto à frente do movimento — impede andar para fora da plataforma.
        private bool HasGroundAhead(Vector3 direction)
        {
            if (body == null) return true;

            Vector3 flat = FlatVector(direction);
            if (flat.sqrMagnitude < 0.0001f) return true;

            Vector3 origin = body.position + flat.normalized * groundProbeAhead
                             + Vector3.up * groundProbeOriginHeight;
            return Physics.Raycast(origin, Vector3.down, groundProbeOriginHeight + groundProbeDepth,
                                   groundMask, QueryTriggerInteraction.Ignore);
        }

        // O Kankropt caiu para o abismo (ou atravessou o chão): recolocação na última posição
        // válida com chão, velocidade zerada e regresso ao Idle da patrulha.
        private void RecoverFromVoid()
        {
            Vector3 target;
            if (hasLastGroundedPosition)
            {
                target = lastGroundedPosition;
            }
            else if (patrolPoints != null && patrolPoints.Length > 0 && patrolPoints[0] != null)
            {
                target = patrolPoints[0].position + Vector3.up * 1f;
            }
            else
            {
                return; // sem referência segura para recolocar
            }

            target.y += 0.05f; // pequena margem acima do solo para não renascer entalado

            body.linearVelocity = Vector3.zero;
            body.position = target;

            state = KankroptState.Idle;
            chaseHoldActive = false;
            movementLocked = false;
            SetPhysicsLock(false);
            EnterIdle();

            if (enableDebugLogs)
                Debug.Log("[KankroptController] Rede do abismo: Kankropt recolocado na última posição com chão.", this);
        }

        private void ApplyStopMovement()
        {
            if (body == null || body.isKinematic) return;

            // Recuo em curso: não zerar a velocidade, senão o recuo não se move.
            if (IsKnockedBack) return;

            Vector3 v = body.linearVelocity;
            if (Mathf.Abs(v.x) < 0.0001f && Mathf.Abs(v.z) < 0.0001f) return;

            body.linearVelocity = new Vector3(0f, Mathf.Min(v.y, 0f), 0f);
        }

        // Congela/descongela a posição X/Z do Rigidbody. Com a trava ligada nada empurra o Kankropt
        // (nem o Player, nem o solver de física, nem impulsos de despenetração).
        private void SetPhysicsLock(bool locked)
        {
            if (body == null || physicsLocked == locked) return;

            physicsLocked = locked;

            if (body.isKinematic) return;

            if (locked)
            {
                body.linearVelocity = new Vector3(0f, Mathf.Min(body.linearVelocity.y, 0f), 0f);
                body.angularVelocity = Vector3.zero;
                body.constraints = LockedConstraints;
            }
            else
            {
                body.constraints = FreeConstraints;
            }
        }

        private void ConfigureBody()
        {
            if (body == null) return;

            body.constraints = FreeConstraints;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            body.maxDepenetrationVelocity = maxDepenetrationVelocity;

            // Root motion desativado: o movimento é 100% controlado pelo Rigidbody.
            if (animator != null && animator.applyRootMotion)
                animator.applyRootMotion = false;
        }

        // Duração real de cada golpe: clip.length / motionSpeed (bate com o Speed de cada state
        // do Animator). Fallback: frames / (frameRate * motionSpeed) se o clip não for encontrado.
        private void CacheAttackDurations()
        {
            attack1Duration = ResolveAttackDuration(attack1ClipName, attack1MotionSpeed);
            attack2Duration = ResolveAttackDuration(attack2ClipName, attack2MotionSpeed);
            combo1Duration = ResolveAttackDuration(combo1ClipName, combo1MotionSpeed);
            combo2Duration = ResolveAttackDuration(combo2ClipName, combo2MotionSpeed);

            // Disponibilidade por CLIP existente no controller (o lançamento é via Play,
            // não via Trigger — alinhado com o controller atual do Kankropt).
            hasAttack1 = attack1Duration > 0f;
            hasAttack2 = attack2Duration > 0f;
            hasCombo1 = combo1Duration > 0f;
            hasCombo2 = combo2Duration > 0f;

            if (enableDebugLogs)
                Debug.Log($"[{nameof(KankroptController)}] Duração dos ataques: " +
                          $"Attack1={attack1Duration:F3}s (x{attack1MotionSpeed}), " +
                          $"Attack2={attack2Duration:F3}s (x{attack2MotionSpeed}), " +
                          $"Combo1={combo1Duration:F3}s (x{combo1MotionSpeed}), " +
                          $"Combo2={combo2Duration:F3}s (x{combo2MotionSpeed}).", this);
        }

        // clip.length / motionSpeed; se o clip não existir no Animator, usa o fallback por frames.
        private float ResolveAttackDuration(string clipName, float motionSpeed)
        {
            float speed = Mathf.Max(0.01f, motionSpeed);
            float length = GetClipLength(clipName);

            if (length > 0f)
                return length / speed;

            return attackFrames / (Mathf.Max(1f, fallbackFrameRate) * speed);
        }

        // Procura o clip por nome (total ou parcial) e devolve o length real. 0 se não encontrar.
        private float GetClipLength(string clipName)
        {
            if (animator == null || animator.runtimeAnimatorController == null || string.IsNullOrEmpty(clipName))
                return 0f;

            AnimationClip[] clips = animator.runtimeAnimatorController.animationClips;
            if (clips == null) return 0f;

            for (int i = 0; i < clips.Length; i++)
            {
                AnimationClip clip = clips[i];
                if (clip == null) continue;

                if (clip.name.Contains(clipName))
                    return clip.length;
            }

            return 0f;
        }

        // ---------------------------------------------------------------
        // SNAP DE DIREÇÕES (8 movimento / 8 facing)
        // ---------------------------------------------------------------

        private static Vector3 SnapToEightDirections(Vector3 direction)
        {
            float angle = Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg;
            int index = Mathf.RoundToInt(angle / 45f);
            index = ((index % 8) + 8) % 8;
            return EightDirections[index];
        }

        private Vector3 SnapToHorizontalFacing(Vector3 direction)
        {
            // Facing agora em 8 direções (snap de 45°), igual ao movimento.
            return SnapToEightDirections(direction);
        }

        private void UpdateFacing(Vector3 direction)
        {
            // Durante o ataque o Kankropt não vira.
            if (movementLocked) return;

            ApplyFacing(SnapToHorizontalFacing(direction));
        }

        private void ApplyFacing(Vector3 newFacing)
        {
            if (newFacing == facingDirection) return;

            facingDirection = newFacing;
            ApplyFacingRotation();
        }

        private void ApplyFacingRotation()
        {
            Quaternion rotation = Quaternion.LookRotation(facingDirection, Vector3.up);

            if (body != null)
                body.MoveRotation(rotation);
            else
                transform.rotation = rotation;
        }

        private void FacePlayer()
        {
            if (body == null || player == null) return;

            Vector3 toPlayer = FlatVector(player.position - body.position);
            if (toPlayer.sqrMagnitude < 0.0001f) return;

            // Chamado antes de a trava ativar (EnterAttack) ou em Idle2 (sem trava).
            ApplyFacing(SnapToHorizontalFacing(toPlayer));
        }

        // ---------------------------------------------------------------
        // ANIMATOR (Moving / Run / Velocity / Idle2)
        // ---------------------------------------------------------------

        private void CacheAnimatorParameters()
        {
            hasMoving = hasRun = hasVelocity = hasAttack1 = hasAttack2 =
                hasCombo1 = hasCombo2 = hasIdle2 = hasHurt = hasDeath = false;

            movingHash = Animator.StringToHash(movingParameterName);
            runHash = Animator.StringToHash(runParameterName);
            velocityHash = Animator.StringToHash(velocityParameterName);
            attack1Hash = Animator.StringToHash(attack1ParameterName);
            attack2Hash = Animator.StringToHash(attack2ParameterName);
            combo1Hash = Animator.StringToHash(combo1ParameterName);
            combo2Hash = Animator.StringToHash(combo2ParameterName);
            hurtHash = Animator.StringToHash(hurtParameterName);
            deathHash = Animator.StringToHash(deathParameterName);
            idle2Hash = Animator.StringToHash(idle2ParameterName);

            if (animator == null || animator.runtimeAnimatorController == null)
            {
                if (animator != null)
                    Debug.LogWarning($"[{nameof(KankroptController)}] O Animator de '{name}' não tem controller atribuído.", this);
                return;
            }

            AnimatorControllerParameter[] parameters = animator.parameters;
            for (int i = 0; i < parameters.Length; i++)
            {
                AnimatorControllerParameter p = parameters[i];

                if (p.nameHash == movingHash && p.type == AnimatorControllerParameterType.Bool)
                    hasMoving = true;
                else if (p.nameHash == runHash && p.type == AnimatorControllerParameterType.Bool)
                    hasRun = true;
                else if (p.nameHash == velocityHash && p.type == AnimatorControllerParameterType.Float)
                    hasVelocity = true;
                else if (p.nameHash == attack1Hash && p.type == AnimatorControllerParameterType.Trigger)
                    hasAttack1 = true;
                else if (p.nameHash == attack2Hash && p.type == AnimatorControllerParameterType.Trigger)
                    hasAttack2 = true;
                else if (p.nameHash == combo1Hash && p.type == AnimatorControllerParameterType.Trigger)
                    hasCombo1 = true;
                else if (p.nameHash == combo2Hash && p.type == AnimatorControllerParameterType.Trigger)
                    hasCombo2 = true;
                else if (p.nameHash == hurtHash && p.type == AnimatorControllerParameterType.Trigger)
                    hasHurt = true;
                else if (p.nameHash == deathHash && p.type == AnimatorControllerParameterType.Trigger)
                    hasDeath = true;
                else if (p.nameHash == idle2Hash && p.type == AnimatorControllerParameterType.Bool)
                    hasIdle2 = true;
            }

            if (!hasMoving || !hasVelocity)
                Debug.LogWarning($"[{nameof(KankroptController)}] Animator sem os parâmetros " +
                                 $"'{movingParameterName}' (Bool) e/ou '{velocityParameterName}' (Float).", this);

            // Nota: os Triggers Attack1/Attack2/Combo1/Combo2 NÃO são necessários — os golpes são
            // lançados via Animator.Play. A disponibilidade vem dos clips (CacheAttackDurations).

            if (!hasHurt || !hasDeath)
                Debug.LogWarning($"[{nameof(KankroptController)}] Animator sem os Triggers " +
                                 $"'{hurtParameterName}' e/ou '{deathParameterName}'.", this);

            if (!hasIdle2)
                Debug.LogWarning($"[{nameof(KankroptController)}] Animator sem o parâmetro " +
                                 $"'{idle2ParameterName}' (Bool).", this);

            if (!hasRun && enableDebugLogs)
                Debug.Log($"[{nameof(KankroptController)}] Parâmetro '{runParameterName}' (Bool) não encontrado — " +
                          "o Chase usa a animação Walk acelerada.", this);
        }

        private void UpdateAnimator()
        {
            if (animator == null) return;

            float speed = 0f;
            if (body != null && !body.isKinematic)
            {
                Vector3 v = body.linearVelocity;
                speed = Mathf.Sqrt(v.x * v.x + v.z * v.z);
            }

            if (hasVelocity && Mathf.Abs(speed - lastSentVelocity) > velocityWriteEpsilon)
            {
                animator.SetFloat(velocityHash, speed);
                lastSentVelocity = speed;
            }

            bool chasingInMotion = state == KankroptState.Chase && !chaseHoldActive;
            bool moving = state == KankroptState.Walk || chasingInMotion;

            if (hasMoving && moving != lastSentMoving)
            {
                animator.SetBool(movingHash, moving);
                lastSentMoving = moving;
            }

            if (hasRun && chasingInMotion != lastSentRun)
            {
                animator.SetBool(runHash, chasingInMotion);
                lastSentRun = chasingInMotion;
            }

            // Idle2 = parado junto do Player. Em false o Animator volta ao Idle1.
            bool idle2 = state == KankroptState.Idle && chaseHoldActive;
            if (hasIdle2 && idle2 != lastSentIdle2)
            {
                animator.SetBool(idle2Hash, idle2);
                lastSentIdle2 = idle2;
            }

            UpdateAnimationSpeed(chasingInMotion);
        }

        /// <summary>Fallback: sem parâmetro Run, acelera a animação Walk durante o Chase.</summary>
        private void UpdateAnimationSpeed(bool chasingInMotion)
        {
            float target = (!hasRun && chasingInMotion) ? chaseAnimationSpeedFallback : 1f;

            if (Mathf.Abs(animator.speed - target) > 0.001f)
                animator.speed = target;
        }

        // ---------------------------------------------------------------
        // GIZMOS (Scene view)
        // ---------------------------------------------------------------

        private void OnDrawGizmosSelected()
        {
            if (!drawGizmos) return;

            Vector3 center = transform.position;

            DrawFlatCircle(center, detectionRadius, new Color(1f, 0.5f, 0f, 0.9f));   // Raio de Detecção (laranja)
            DrawFlatCircle(center, attackRadius, new Color(1f, 0.1f, 0.1f, 0.9f)); // Raio de Ataque (vermelho)
            DrawFlatCircle(center, distanceToPlayer, new Color(1f, 0f, 1f, 0.9f));     // Distance to Player (magenta)

            if (patrolPoints == null || patrolPoints.Length == 0) return;

            Vector3 first = Vector3.zero;
            Vector3 previous = Vector3.zero;
            bool hasFirst = false;
            bool hasPrevious = false;

            for (int i = 0; i < patrolPoints.Length; i++)
            {
                Transform point = patrolPoints[i];
                if (point == null) continue;

                Vector3 position = point.position;

                Gizmos.color = Application.isPlaying && i == patrolIndex ? Color.red : Color.yellow;
                Gizmos.DrawWireSphere(position, 0.3f);

                if (hasPrevious)
                {
                    Gizmos.color = new Color(0f, 1f, 1f, 0.6f);
                    Gizmos.DrawLine(previous, position);
                }

                if (!hasFirst) first = position;
                hasFirst = true;
                previous = position;
                hasPrevious = true;
            }

            if (hasPrevious && first != previous)
            {
                Gizmos.color = new Color(0f, 1f, 1f, 0.35f);
                Gizmos.DrawLine(previous, first);
            }
        }

        private static void DrawFlatCircle(Vector3 center, float radius, Color color)
        {
            if (radius <= 0f) return;

            const int segments = 32;
            Vector3 previousPoint = center + new Vector3(radius, 0f, 0f);

            Gizmos.color = color;
            for (int i = 1; i <= segments; i++)
            {
                float angle = (i / (float)segments) * Mathf.PI * 2f;
                Vector3 point = center + new Vector3(Mathf.Cos(angle) * radius, 0f, Mathf.Sin(angle) * radius);
                Gizmos.DrawLine(previousPoint, point);
                previousPoint = point;
            }
        }
    }
}