using UnityEngine;
using UnityEngine.Serialization;
using Unity.Cinemachine;

namespace MolimoByLulucaGameDev
{
    /// <summary>
    /// IA do Satanon — Idle, Walk (patrulha), Chase (Run) e Attack.
    /// Movimento retrô em 8 direções no plano XZ via Rigidbody, facing apenas Este/Oeste.
    ///
    /// Três raios (plano XZ):
    ///   1) detectionRadius  → Player dentro: persegue (Run), SEM atacar. Fora: Idle1 e patrulha.
    ///   2) attackRadius     → Player dentro: pode ser atacado. Fora (ou escapou): volta a perseguir (Run).
    ///   3) distanceToPlayer → distância a que o Satanon pára (Idle2) durante o Chase. Deve ser <= attackRadius.
    ///
    /// REGRA RÍGIDA: durante o Attack a física fica CONGELADA (Freeze Position X/Z) e o Satanon não vira.
    /// O ataque só termina quando (a) passaram os 24 frames (frames / (fps * motionSpeed)) E
    /// (b) o Animator já saiu do state de ataque. O TIMING não usa AnimationEvents; a janela de dano
    /// da espada sim: Animation Events nos clips de ataque chamam WeaponHitboxEnable / WeaponHitboxDisable
    /// (definidos aqui, no mesmo GameObject do Animator).
    ///
    /// Hurt (Trigger): enquanto o state de Hurt estiver a tocar, o Satanon fica parado (stagger).
    /// Death (Trigger): a IA desliga no início do state; quando a animação de Death termina, o corpo
    /// assenta — Colliders ficam em Trigger e o Rigidbody passa a Kinematic.
    ///
    /// Implementa IDamageable: leva dano do Player (WeaponHitBox/DashAttack via interface).
    /// Dano com vida restante → TriggerHurt (stagger). Vida a zero → Die() (Trigger Death).
    /// </summary>
    [DisallowMultipleComponent]
    public class SatanoController : MonoBehaviour, IDamageable, IClashInterruptible, IEnemyHealthUI
    {
        public enum SatanoState { Idle, Walk, Chase, Attack }

        /// <summary>Modos de facing (olhar) do Satanon — 8 completo, 6 sem Norte/Sul, 2 só Este/Oeste.</summary>
        public enum SatanoFacingMode { Directions8, Directions6, Directions2 }

        [Header("References")]
        [Tooltip("Rigidbody do Satanon (auto-resolvido se vazio). Movimento é feito por aqui.")]
        [SerializeField] private Rigidbody body;
        [Tooltip("Animator do Satanon (auto-resolvido em children se vazio).")]
        [SerializeField] private Animator animator;

        [Header("Patrol Settings")]
        [Tooltip("Waypoints percorridos em ordem, em loop contínuo. Vazio = Satanon permanece em Idle.")]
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
        [Tooltip("Se o Satanon cair abaixo desta altura Y (abismo), é recolocado na última posição com chão.")]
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
        [Tooltip("2 - Raio de Ataque: Player dentro = pode ser atacado. Fora = Satanon persegue (Run). " +
                 "Deve ser menor que o Raio de Detecção.")]
        [FormerlySerializedAs("attackInitiationRange")]
        [SerializeField, Min(0.1f)] private float attackRadius = 2f;
        [Tooltip("3 - Distance to Player: distância a que o Satanon pára (Idle2) durante a perseguição. " +
                 "Deve ser <= Raio de Ataque.")]
        [FormerlySerializedAs("stopRadius")]
        [SerializeField, Min(0.1f)] private float distanceToPlayer = 1.5f;
        [Tooltip("4 - Precisão de Ataque: margem extra além do Raio de Ataque em que o facing passa a seguir " +
                 "o PLAYER (e não a direção de movimento) durante a perseguição — o Satanon chega ao golpe " +
                 "já alinhado com o alvo.")]
        [SerializeField, Min(0f)] private float attackPrecisionRadius = 1.5f;

        [Header("Attack Timing (sem AnimationEvents)")]
        [Tooltip("Tempo de espera entre o fim de um ataque e o início do seguinte (s).")]
        [SerializeField, Min(0f)] private float attackCooldown = 0.8f;
        [Tooltip("Número de frames dos clips de ataque (Attack1 e Attack2).")]
        [SerializeField, Min(1)] private int attackFrames = 24;
        [Tooltip("Frame rate de fallback, usado só se o clip não for encontrado no Animator.")]
        [SerializeField, Min(1f)] private float fallbackFrameRate = 24f;
        [Tooltip("Motion Speed (Speed do state) de Sat_Attack1 no Animator. Tem de coincidir com o state.")]
        [SerializeField, Min(0.1f)] private float attack1MotionSpeed = 1.3f;
        [Tooltip("Motion Speed (Speed do state) de Sat_Attack2 no Animator. Tem de coincidir com o state.")]
        [SerializeField, Min(0.1f)] private float attack2MotionSpeed = 1.3f;
        [Tooltip("Nome (total ou parcial) do CLIP do ataque 1, usado para ler o frame rate.")]
        [SerializeField] private string attack1ClipName = "Attack1";
        [Tooltip("Nome (total ou parcial) do CLIP do ataque 2, usado para ler o frame rate.")]
        [SerializeField] private string attack2ClipName = "Attack2";
        [Tooltip("Motion Speed (Speed do state) de Sat_Combo1 no Animator. Tem de coincidir com o state.")]
        [SerializeField, Min(0.1f)] private float combo1MotionSpeed = 1.3f;
        [Tooltip("Motion Speed (Speed do state) de Sat_Combo2 no Animator. Tem de coincidir com o state.")]
        [SerializeField, Min(0.1f)] private float combo2MotionSpeed = 1.3f;
        [Tooltip("Nome (total ou parcial) do CLIP do combo 1, usado para ler o frame rate.")]
        [SerializeField] private string combo1ClipName = "Combo1";
        [Tooltip("Nome (total ou parcial) do CLIP do combo 2, usado para ler o frame rate.")]
        [SerializeField] private string combo2ClipName = "Combo2";
        [Tooltip("Probabilidade (0-1) de o Combo1 encadear para o Combo2 (sequência de combos). " +
                 "0 = nunca encadeia (só 1 combo), 1 = sempre a sequência completa.")]
        [SerializeField, Range(0f, 1f)] private float comboChainChance = 0.5f;

        [Header("Attack Animator Sync")]
        [Tooltip("Nome EXATO do STATE do ataque 1 no Animator. O Satanon só se move depois de o Animator sair deste state.")]
        [SerializeField] private string attack1StateName = "Sat_Attack1";
        [Tooltip("Nome EXATO do STATE do ataque 2 no Animator.")]
        [SerializeField] private string attack2StateName = "Sat_Attack2";
        [Tooltip("Nome EXATO do STATE do combo 1 no Animator (usado no sync e no matching do EnemyHeavyAttack).")] 
        [SerializeField] private string combo1StateName = "Sat_Combo1";
        [Tooltip("Nome EXATO do STATE do combo 2 no Animator.")]
        [SerializeField] private string combo2StateName = "Sat_Combo2";
        [Tooltip("Layer do Animator onde estão os states de ataque.")]
        [SerializeField, Min(0)] private int animatorLayer = 0;
        [Tooltip("Tempo máximo extra (s) a esperar que o Animator saia do state de ataque, depois dos 24 frames. " +
                 "Evita ficar preso se os nomes dos states estiverem errados.")]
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

        [Header("Death — Loot & VFX de Almas")]
        [Tooltip("Prefab do VFX de morte (almas a sair do corpo para o ar). É instanciado NO MOMENTO em " +
                 "que a morte é declarada (Trigger Died), na posição do corpo, SEM parent, e limpa-se " +
                 "sozinho (VFXAutoDestroy). Deixar vazio até o prefab de VFX estar pronto.")]
        [SerializeField] private GameObject vfxDied;
        [Tooltip("Offset de spawn do VFX de morte, somado à posição do corpo.")]
        [SerializeField] private Vector3 vfxDiedOffset = new Vector3(0f, 1f, 0f);
        [Tooltip("LootDropper que larga o drop para o Molimo quando a morte termina. " +
                 "Se vazio, é auto-resolvido em children.")]
        [SerializeField] private LootDropper lootDropper;

        [Header("Blood VFX (Hit)")]
        [Tooltip("Prefab do VFX de sangue (com ParticleSystem) instanciado TODA VEZ que o Satanon leva " +
                 "um hit — incluindo o golpe fatal. É instanciado na posição do corpo, SEM parent, e " +
                 "limpa-se sozinho (VFXAutoDestroy). Deixar vazio enquanto o prefab não estiver pronto.")]
        [SerializeField] private GameObject bloodHitVfx;
        [Tooltip("Offset de spawn do sangue, somado à posição do corpo (ex.: peito).")]
        [SerializeField] private Vector3 bloodHitOffset = new Vector3(0f, 1f, 0f);

        [Header("Hurt & Death (Animator)")]
        [Tooltip("Nome EXATO do STATE de Hurt no Animator. Enquanto estiver a tocar, o Satanon fica parado (stagger).")]
        [SerializeField] private string hurtStateName = "Sat_Hurt";
        [Tooltip("Nome EXATO do STATE de Death no Animator. No fim da animação o corpo assenta: " +
                 "Colliders em Trigger + Rigidbody Kinematic.")]
        [SerializeField] private string deathStateName = "Sat_Died";
        [Tooltip("Parâmetro Trigger do Hurt (usado por TriggerHurt()).")]
        [SerializeField] private string hurtParameterName = "Hurt";
        [Tooltip("Parâmetro Trigger da morte (usado por Die()).")]
        [SerializeField] private string deathParameterName = "Died";
        [Tooltip("Se um hit cancela o ataque em curso (recomendado): solta a trava física e retoma a IA " +
                 "logo que a animação de Hurt acabe, em vez de ficar parado até ao fim do golpe cancelado " +
                 "(que podia ser 2s num combo ou 3.7s na sequência Combo1+Combo2).")]
        [SerializeField] private bool cancelAttackOnHurt = true;

        [Header("Health Settings")]
        [Tooltip("Vida máxima do Satanon. A arma do Player causa dano via IDamageable.")]
        [SerializeField, Min(1f)] private float maxHealth = 250f;

        // NOTA: o dano que o Satanon INFLIGE no Player vive exclusivamente na EnemyWeaponHitbox
        // (campo Damage no Inspector da hitbox). Este controller apenas abre/fecha a janela de
        // dano via Animation Events — não aplica dano a ninguém.

        [Header("Camera Shake (Cinemachine Impulse)")]
        [Tooltip("Componente CinemachineImpulseSource anexado ao Satanon. Gera impulso quando o Satanon " +
                 "leva dano e no impacto do corpo ao chão na morte (via Animation Event GenerateDeathImpact). " +
                 "Se vazio, auto-resolvido no próprio GameObject.")]
        [SerializeField] private CinemachineImpulseSource impulseSource;

        [Header("Audio Settings (SoundData — Element + para variar)")]
        [Tooltip("AudioSource do Satanon. Se vazio, é adicionado automaticamente (3D, playOnAwake off).")]
        [SerializeField] private AudioSource audioSource;
        [Tooltip("Sons de passos (Element +): tocados pelos Animation Events FootR / FootL nos clips.")]
        [SerializeField] private SoundData[] footstepSounds;
        [Tooltip("Sons de raiva (Element +): tocados quando o Satanon entra em Chase (deteção do Player).")]
        [SerializeField] private SoundData[] angerSounds;
        [Tooltip("Sons de impacto (Element +): tocados sempre que a espada do Player atinge o Satanon " +
                 "(TakeDamage), no impacto do corpo ao chão na morte (Animation Event GenerateDeathImpact) " +
                 "e via Animation Event PlaySound 'Impact'.")]
        [SerializeField] private SoundData[] impactSounds;
        [Tooltip("Sons de dor (Element +): tocados quando o Satanon leva dano e sobrevive (Hurt).")]
        [SerializeField] private SoundData[] hurtSounds;
        [Tooltip("Sons de morte (Element +): tocados no momento da morte (Trigger Death).")]
        [SerializeField] private SoundData[] deathSounds;
        [Tooltip("Sons da espada (Element +): tocados no início do ataque (swing).")]
        [SerializeField] private SoundData[] swordSounds;

        [Header("Facing (Retro)")]
        [Tooltip("Modo de facing: Directions8 = todas as direções (Norte/Sul incluídas); " +
                 "Directions6 = Este, Oeste e diagonais (nunca olha para Norte/Sul); " +
                 "Directions2 = SUPER RETRO, só Este/Oeste (movimento vertical mantém o facing).")]
        [SerializeField] private SatanoFacingMode facingMode = SatanoFacingMode.Directions6;
        [Tooltip("Direção inicial: ativo = Este (direita), inativo = Oeste (esquerda).")]
        [SerializeField] private bool initialFacingEast = true;

        [Header("Animator Settings")]
        [SerializeField] private string movingParameterName = "Moving";
        [SerializeField] private string runParameterName = "Run";
        [SerializeField] private string velocityParameterName = "Velocity";
        [SerializeField] private string attack1ParameterName = "Attack1";
        [SerializeField] private string attack2ParameterName = "Attack2";
        [Tooltip("Parâmetros Trigger dos combos (adicionar Combo1/Combo2 ao Animator como Trigger).")]
        [SerializeField] private string combo1ParameterName = "Combo1";
        [SerializeField] private string combo2ParameterName = "Combo2";
        [Tooltip("Parâmetro Bool: true enquanto o Satanon está parado junto do Player (Idle2). " +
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

        // FACING: conjuntos de direções de olhar por modo. O movimento usa sempre 8 direções.
        private static readonly Vector3[] FacingDirections6 =
        {
            new Vector3(1f, 0f, 1f).normalized,
            new Vector3(1f, 0f, 0f),
            new Vector3(1f, 0f, -1f).normalized,
            new Vector3(-1f, 0f, -1f).normalized,
            new Vector3(-1f, 0f, 0f),
            new Vector3(-1f, 0f, 1f).normalized
        };

        private static readonly Vector3[] FacingDirections2 =
        {
            new Vector3(1f, 0f, 0f),
            new Vector3(-1f, 0f, 0f)
        };

        private SatanoState state = SatanoState.Idle;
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

        public SatanoState CurrentState => state;
        public bool IsWalking => state == SatanoState.Walk;
        public bool IsChasing => state == SatanoState.Chase;
        public bool IsAttacking => state == SatanoState.Attack;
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

            // Impacto da arma do Player no corpo do Satanon (toca em TODOS os hits,
            // incluindo o golpe fatal). A voz de dor (hurtSounds) toca por cima, em seguida.
            PlayRandomSound(impactSounds);

            PlayBloodHitVFX();

            if (enableDebugLogs)
                Debug.Log($"[{nameof(SatanoController)}] Levou {amount:F1} de dano. HP: {currentHealth:F0}/{maxHealth:F0}.", this);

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

        // Animation Events só chamam métodos no mesmo GameObject do Animator (Satanon).
        // A hitbox está na espada (filho), por isso estes wrappers públicos fazem a ponte:
        // colocar nos clips Sat_Attack1/Sat_Attack2 na frame certa de cada golpe.

        /// <summary>Abre a janela de dano da espada. Chamar por Animation Event na frame em que a lâmina começa a ferir.</summary>
        public void WeaponHitboxEnable()
        {
            if (weaponHitbox == null) weaponHitbox = GetComponentInChildren<EnemyWeaponHitbox>();
            if (weaponHitbox != null)
            {
                weaponHitbox.BeginSwing();
                if (enableDebugLogs)
                    Debug.Log($"[{nameof(SatanoController)}] Janela de dano da espada ABERTA.", this);
            }
            else
            {
                Debug.LogWarning($"[{nameof(SatanoController)}] WeaponHitboxEnable: nenhuma EnemyWeaponHitbox " +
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
                    Debug.Log($"[{nameof(SatanoController)}] Janela de dano da espada FECHADA.", this);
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
            if (lootDropper == null) lootDropper = GetComponentInChildren<LootDropper>();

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
                    Debug.LogWarning("[SatanoController] Sem waypoints válidos — Satanon fica em Idle.", this);
                EnterIdle();
            }
        }

        private void OnDisable()
        {
            // Segurança: nunca deixar hitbox ligada, trigger pendente ou física congelada se o objeto
            // for desativado a meio do ataque.
            if (state == SatanoState.Attack)
            {
                if (weaponHitbox != null) weaponHitbox.EndSwing();

                state = SatanoState.Idle;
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
            // Root Motion nunca pode mexer no Satanon: o movimento é 100% do Rigidbody.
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
            // Satanon se cair abaixo do limite (borda da plataforma ou atravessar o chão).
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
            SetPhysicsLock(state == SatanoState.Attack && !IsKnockedBack);

            switch (state)
            {
                case SatanoState.Chase:
                    TickChase();
                    break;
                case SatanoState.Walk:
                    TickWalk();
                    break;
                case SatanoState.Idle:
                    TickIdle();
                    break;
                case SatanoState.Attack:
                    TickAttack();
                    break;
            }

            // Garantia final: com a trava ativa, a velocidade horizontal é sempre zero.
            if (movementLocked)
                ApplyStopMovement();

            SetPhysicsLock(state == SatanoState.Attack && !IsKnockedBack);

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

            // 1) Os 24 frames (ajustados ao Motion Speed) ainda não terminaram.
            if (attackElapsed < attackMinDuration)
                return;

            // 2) Os frames terminaram, mas o Animator ainda está no state de ataque (ou a entrar nele):
            //    espera, com um limite de segurança.
            if (IsAttackAnimationPlaying() && attackElapsed < attackMinDuration + attackSafetyMargin)
                return;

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

        private void EnterAttack()
        {
            // Guarda rigorosa: só ataca com o Player válido E dentro do Raio de Ataque.
            if (!HasPlayer()) return;

            float distance = DistanceToPlayer();
            if (distance > attackRadius) return;

            state = SatanoState.Attack;
            chaseHoldActive = false;
            moveDirection = Vector3.zero;

            ApplyStopMovement();
            FacePlayer(); // última rotação permitida: depois fica travado até o fim do ataque.

            movementLocked = true;
            SetPhysicsLock(true);

            // Golpe aleatório entre os que EXISTEM no Animator:
            // 0 = Attack1, 1 = Attack2, 2 = Combo1, 3 = Combo2.
            int[] triggerHashes = { attack1Hash, attack2Hash, combo1Hash, combo2Hash };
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
                    Debug.LogWarning("[SatanoController] Sem golpes disponíveis (nenhum Trigger " +
                                     "Attack1/Attack2/Combo1/Combo2 no Animator).", this);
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
            // transição Sat_Combo1 → Sat_Combo2 (com exit time). Sem trigger, o Combo1 sai
            // para Sat_Idle pela transição sem condições (só 1 combo).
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

                if (option < 2)
                {
                    // Básicos: entram via trigger a partir do Sat_Idle (Idle → Attack1/Attack2).
                    animator.SetTrigger(triggerHashes[option]);
                }
                else
                {
                    // Combos: lançamento determinístico — não dependem de transições do Idle.
                    animator.Play(launchHash, animatorLayer, 0f);

                    if (chain)
                        animator.SetTrigger(combo2Hash);
                }
            }

            if (enableDebugLogs)
                Debug.Log($"[SatanoController] {stateNames[option]} a {distance:F2}u (raio {attackRadius:F2}) — " +
                          $"física travada no mínimo {attackMinDuration:F3}s.", this);
        }

        /// <summary>
        /// Interrompe o ataque em curso (chamado pelo Clash de espadas via IClashInterruptible).
        /// Só age em Attack — fora dele não tem efeitos. Reaproveita o caminho normal de fim de
        /// golpe: liberta movimento/física, fecha a janela de hit e retoma a IA.
        /// </summary>
        public void InterruptAttack()
        {
            if (state != SatanoState.Attack) return;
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
            state = SatanoState.Idle;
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

            // O dissolve nasce NO MOMENTO em que a morte é declarada — antes demorava porque
            // só nascia em BeginDeathCleanup (depois da animação de morte terminar).
            PlayDeathVFX();

            if (enableDebugLogs)
                Debug.Log("[SatanoController] Death — IA desligada; dissolve lançado; corpo assenta no fim da animação.", this);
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
                body.detectCollisions = false;
            }

            if (enableDebugLogs)
                Debug.Log("[SatanoController] Corpo assentado — carcaça permanece em cena sem física ativa " +
                          "(Colliders em Trigger, colisões desligadas, Rigidbody Kinematic).", this);

            BeginDeathCleanup();
        }

        // Fim da morte: a carcaça permanece em cena (sem física ativa — ver SettleCorpse).
        // Larga o loot para o Molimo e faz nascer as partículas do corpo para o ar.
        private void BeginDeathCleanup()
        {
            DropLoot();

            if (enableDebugLogs)
                Debug.Log($"[{nameof(SatanoController)}] Cleanup de morte concluído — carcaça em cena " +
                          "sem física ativa; loot e VFX de almas criados.", this);
        }

        private void DropLoot()
        {
            if (lootDropper == null)
            {
                lootDropper = GetComponentInChildren<LootDropper>();

                if (lootDropper == null)
                {
                    Debug.LogWarning("[SatanoController] Sem LootDropper — nenhum drop foi largado. " +
                                     "Adiciona o componente (com uma LootTable) ao Satanon.", this);
                    return;
                }
            }

            lootDropper.DropLoot();
        }

        // Instancia o VFX de almas SEM parent — vive independentemente da carcaça — e limpa-se
        // sozinho quando a animação de partículas termina.
        private void PlayDeathVFX()
        {
            if (vfxDied == null) return;

            Vector3 spawnPosition = transform.position + vfxDiedOffset;
            Quaternion spawnRotation = vfxDied.transform.rotation;

            GameObject vfxInstance = Instantiate(vfxDied, spawnPosition, spawnRotation);

            VFXAutoDestroy autoDestroy = vfxInstance.GetComponent<VFXAutoDestroy>();
            if (autoDestroy == null)
                autoDestroy = vfxInstance.AddComponent<VFXAutoDestroy>();

            autoDestroy.Play();
        }

        // Sangue em TODOS os hits (inclui o golpe fatal): instanciado SEM parent — sobrevive
        // à destruição do inimigo — e limpa-se sozinho quando a animação de partículas termina.
        private void PlayBloodHitVFX()
        {
            if (bloodHitVfx == null) return;

            Vector3 spawnPosition = transform.position + bloodHitOffset;
            Quaternion spawnRotation = bloodHitVfx.transform.rotation;

            GameObject vfxInstance = Instantiate(bloodHitVfx, spawnPosition, spawnRotation);

            VFXAutoDestroy autoDestroy = vfxInstance.GetComponent<VFXAutoDestroy>();
            if (autoDestroy == null)
            {
                // Prefabs com gestão própria (ex.: sangue pixel com mancha no chão) tratam
                // do próprio ciclo de vida via IVfxPlayback.
                IVfxPlayback playback = vfxInstance.GetComponent<IVfxPlayback>();
                if (playback != null)
                {
                    playback.Play();
                    return;
                }

                autoDestroy = vfxInstance.AddComponent<VFXAutoDestroy>();
            }

            // O prefab de sangue chega tipicamente em loop do editor: cada hit teria de deixar
            // um emissor eterno a replicar partículas na cena. O clone é sempre one-shot.
            ParticleSystem[] bloodSystems = vfxInstance.GetComponentsInChildren<ParticleSystem>(true);
            for (int i = 0; i < bloodSystems.Length; i++)
            {
                ParticleSystem.MainModule main = bloodSystems[i].main;
                main.loop = false;
            }

            // Se o Awake do VFXAutoDestroy correu com o loop ainda ligado (prefab já trazia o
            // componente), o lifetime caiu no fallback — reagenda a destruição com o valor real.
            float looplessLifetime = VFXAutoDestroy.EstimateLifetime(vfxInstance, autoDestroy.LifetimeSeconds);
            if (looplessLifetime < autoDestroy.LifetimeSeconds)
                Destroy(vfxInstance, looplessLifetime + 0.5f);

            autoDestroy.Play();
        }

        /// <summary>Dispara o Trigger de Hurt no Animator (stagger — fica parado durante a animação).</summary>
        public void TriggerHurt()
        {
            if (isDead) return;

            // Um hit recebido cancela o ataque em curso: sem isto o código ficava preso no
            // estado Attack até attackMinDuration acabar (até 3.67s na cadeia de combos) com
            // o Satanon parado em Idle2 — o animator já tinha saído de Hurt há muito.
            if (cancelAttackOnHurt && state == SatanoState.Attack)
                InterruptAttack();

            if (animator != null && hasHurt)
                animator.SetTrigger(hurtHash);
        }

        /// <summary>Dispara o Trigger de Died no Animator (morte do Satanon).</summary>
        public void Die()
        {
            if (isDead) return;

            isDead = true;
            EnterDeath();

            // Trigger + Play determinístico: o SetTrigger sozinho podia não ser consumido
            // (Animator no meio de outra transição não-interrompível) e o Satanon ficava
            // em Idle em vez de morrer. O Play garante a entrada no state de Died.
            if (animator != null)
            {
                if (hasDeath)
                    animator.ResetTrigger(deathHash); // não deixar o trigger armado (re-dispararia a morte)

                // Um Hurt pendente (ex.: duplo hit no mesmo swing) roubava o state de morte pela
                // transição AnyState→Hurt (0.01s, mais rápida que a AnyState→Died) e o Satanon
                // voltava ao Idle. Reset ao trigger antes do Play.
                if (hasHurt)
                    animator.ResetTrigger(hurtHash);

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
                Debug.Log($"[{nameof(SatanoController)}] Impulso de câmara gerado.", this);
        }

        /// <summary>Versão com força (para Animation Events com Float definido, ex.: GenerateImpulse 1.5).
        /// O Unity Animation Event tenta primeiro a assinatura com o parâmetro do evento; com esta
        /// sobrecarga o evento com Float funciona sem avisos na consola.</summary>
        public void GenerateImpulse(float strength)
        {
            if (impulseSource == null) return;

            impulseSource.GenerateImpulse(Mathf.Max(0f, strength));

            if (enableDebugLogs)
                Debug.Log($"[{nameof(SatanoController)}] Impulso de câmara gerado (força {strength:F2}).", this);
        }

        // ---------------------------------------------------------------
        // ÁUDIO (SoundData — Element + para variar)
        // ---------------------------------------------------------------

        /// <summary>
        /// Toca um som do Satanon por NOME — para usar em Animation Events com parâmetro String.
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
                Debug.LogWarning($"[{nameof(SatanoController)}] PlaySound: nome desconhecido '{soundName}'. " +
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
                Debug.Log($"[{nameof(SatanoController)}] Som: '{selectedSound.clip.name}'.", this);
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
                Debug.LogWarning($"[{nameof(SatanoController)}] PlaySFX: nenhum SoundData no Object Parameter.", this);
                return;
            }

            PlayOne(sfx);
        }

        private void EnterChase()
        {
            chaseHoldActive = false;
            state = SatanoState.Chase;

            PlayRandomSound(angerSounds);

            if (enableDebugLogs)
                Debug.Log("[SatanoController] Chase (Run) — a perseguir o Player.", this);
        }

        // Pára (Idle2) junto do Player, à espera de poder atacar.
        private void EnterAttackHold()
        {
            state = SatanoState.Idle;
            chaseHoldActive = true;
            moveDirection = Vector3.zero;

            if (enableDebugLogs)
                Debug.Log("[SatanoController] Distance to Player — Idle2 virado para o Player.", this);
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
            state = SatanoState.Walk;

            if (enableDebugLogs)
                Debug.Log($"[SatanoController] Walk → waypoint {patrolIndex} ({GetPatrolTarget()?.name}).", this);
        }

        private void EnterIdle()
        {
            state = SatanoState.Idle;
            idleTimer = idleDuration;
            moveDirection = Vector3.zero;

            if (enableDebugLogs)
                Debug.Log($"[SatanoController] Idle1 ({idleDuration:F2}s) — facing mantido.", this);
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

        /// <summary>Distância no plano XZ entre o Satanon e o Player (ignora diferenças de altura).</summary>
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
            if (state == SatanoState.Attack)
                return;

            bool engaged = state == SatanoState.Chase || chaseHoldActive;

            if (!HasPlayer())
            {
                if (engaged)
                {
                    if (enableDebugLogs)
                        Debug.Log("[SatanoController] Player inválido — regressar à patrulha.", this);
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
                        Debug.Log("[SatanoController] Player fora do Raio de Detecção — regressar à patrulha.", this);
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
            if (movementLocked || state == SatanoState.Attack)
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

        // True se existe chão por baixo do Satanon (sonda vertical curta, ignora triggers).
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

        // O Satanon caiu para o abismo (ou atravessou o chão): recolocação na última posição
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

            state = SatanoState.Idle;
            chaseHoldActive = false;
            movementLocked = false;
            SetPhysicsLock(false);
            EnterIdle();

            if (enableDebugLogs)
                Debug.Log("[SatanoController] Rede do abismo: Satanon recolocado na última posição com chão.", this);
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

        // Congela/descongela a posição X/Z do Rigidbody. Com a trava ligada nada empurra o Satanon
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

            if (enableDebugLogs)
                Debug.Log($"[{nameof(SatanoController)}] Duração dos ataques: " +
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
        // SNAP DE DIREÇÕES (movimento 8 / facing 8-6-2 por modo)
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
            Vector3 flat = direction;
            flat.y = 0f;
            if (flat.sqrMagnitude < 0.0001f) return facingDirection;
            flat.Normalize();

            switch (facingMode)
            {
                case SatanoFacingMode.Directions2:
                    // SUPER RETRO: só Este/Oeste. Movimento puramente vertical mantém o último facing.
                    if (Mathf.Abs(flat.x) < 0.01f) return facingDirection;
                    return flat.x > 0f ? FacingDirections2[0] : FacingDirections2[1];

                case SatanoFacingMode.Directions6:
                    // RETRO: 6 direções — o Satanon NUNCA olha para Norte ou Sul.
                    // Cone vertical (±45° em torno de N/S) mantém o último facing.
                    float angle = Mathf.Atan2(flat.x, flat.z) * Mathf.Rad2Deg;
                    angle = (angle + 360f) % 360f;
                    if (angle <= 45f || angle >= 315f) return facingDirection;   // cone Norte
                    if (angle > 135f && angle < 225f) return facingDirection;    // cone Sul
                    return SnapToNearestFacing(flat, FacingDirections6);

                default:
                    // COMPLETO: 8 direções (snap de 45°, igual ao movimento).
                    return SnapToEightDirections(direction);
            }
        }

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

        private void UpdateFacing(Vector3 direction)
        {
            // Durante o ataque o Satanon não vira.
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
                    Debug.LogWarning($"[{nameof(SatanoController)}] O Animator de '{name}' não tem controller atribuído.", this);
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
                Debug.LogWarning($"[{nameof(SatanoController)}] Animator sem os parâmetros " +
                                 $"'{movingParameterName}' (Bool) e/ou '{velocityParameterName}' (Float).", this);

            if (!hasAttack1 || !hasAttack2)
                Debug.LogWarning($"[{nameof(SatanoController)}] Animator sem os Triggers " +
                                 $"'{attack1ParameterName}' e/ou '{attack2ParameterName}'.", this);

            if (!hasHurt || !hasDeath)
                Debug.LogWarning($"[{nameof(SatanoController)}] Animator sem os Triggers " +
                                 $"'{hurtParameterName}' e/ou '{deathParameterName}'.", this);

            if (!hasIdle2)
                Debug.LogWarning($"[{nameof(SatanoController)}] Animator sem o parâmetro " +
                                 $"'{idle2ParameterName}' (Bool).", this);

            if (!hasRun && enableDebugLogs)
                Debug.Log($"[{nameof(SatanoController)}] Parâmetro '{runParameterName}' (Bool) não encontrado — " +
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

            bool chasingInMotion = state == SatanoState.Chase && !chaseHoldActive;
            bool moving = state == SatanoState.Walk || chasingInMotion;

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
            bool idle2 = state == SatanoState.Idle && chaseHoldActive;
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