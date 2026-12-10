using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Unity.Cinemachine;

namespace MolimoByLulucaGameDev
{
    /// <summary>Modo de facing do Zakar — mesma semântica do Satanon.</summary>
    public enum ZakarFacingMode
    {
        Directions8,
        Directions6,
        Directions2
    }

    /// <summary>
    /// Boss Controller do Zakar — LOCOMOÇÃO (passo 1 da campanha).
    /// FSM: Idle → Walk → Idle. O Zakar segue SEMPRE o Player (é o Boss,
    /// não o pode perder de vista). Círculo único de distância: quando o
    /// Player sai dele, o Zakar persegue; dentro do círculo fica parado.
    /// Animator: Velocity (Float, m/s reais), Walk (Bool) e os Triggers Hurt/Death.
    /// Vida/dano via IDamageable + IEnemyHealthUI (a barra da Core liga-se pelos eventos).
    /// Facing retro 8/6/2. Os próximos passos acrescentarão ataques por cima.
    /// </summary>
    [DisallowMultipleComponent]
    [AddComponentMenu("Molimo/Boss/Zakar Boss Controller")]
    public class ZakarBossController : MonoBehaviour, IDamageable, IEnemyHealthUI, IClashInterruptible
    {
        // ---------------------------------------------------------------
        // REFERÊNCIAS
        // ---------------------------------------------------------------

        [Header("=== referências ===")]
        [Tooltip("Rigidbody do Zakar (auto-resolvido se vazio). O movimento é 100% por aqui.")]
        [SerializeField] private Rigidbody body;
        [SerializeField] private Animator animator;
        [Tooltip("EnemyHeavyAttack na raiz do Zakar. É usado para classificar o TwinRush/DashAttack como golpe pesado.")]
        [SerializeField] private EnemyHeavyAttack heavyAttack;
        [Tooltip("GhostTrail do dash (TwinRush). Se vazio, é procurado no mesmo GameObject/filhos.")]
        [SerializeField] private GhostTrail ghostTrail;
        [Tooltip("Tag do Player (usado só se a resolução por PlayerBrain falhar).")]
        [SerializeField] private string playerTag = "Player";

        [Header("=== facing (rotação retro 8/6/2, igual Satanon/Player) ===")]
        [Tooltip("Directions8 = todas as direções (Norte/Sul incluídos); " +
                 "Directions6 = Este, Oeste e diagonais (nunca olha para Norte/Sul); " +
                 "Directions2 = SUPER RETRO, só Este/Oeste. O movimento continua sempre em 8 direções.")]
        [SerializeField] private ZakarFacingMode facingMode = ZakarFacingMode.Directions6;
        [Tooltip("Velocidade de rotação (graus/segundo).")]
        [SerializeField] private float turnSpeed = 540f;

        [Header("=== seguimento do Player (sempre) ===")]
        [Tooltip("ON: o Zakar segue o Player em TODOS os lados (360°). OFF: só avança/recua no eixo do facing (estilo retrô restrito).")]
        [SerializeField] private bool followPlayerAllSides = true;
        [Tooltip("Raio do círculo único: fora dele o Zakar persegue o Player; dentro dele fica parado.")]
        [SerializeField] private float desiredDistance = 3.5f;
        [Tooltip("Velocidade de caminhada (bool Walk a true, Velocity ~ este valor).")]
        [SerializeField] private float walkSpeed = 3.2f;
        [Tooltip("Velocidade quando está longe (clip Z_Walk_Faster_Velocity via float Velocity).")]
        [SerializeField] private float walkFasterSpeed = 6.5f;
        [Tooltip("Acima desta distância o Zakar corre em vez de andar.")]
        [SerializeField] private float fasterDistance = 7f;

        [Header("=== suavização temporal (janela de tempo, não é aceleração) ===")]
        [Tooltip("Segundos que o Player tem de permanecer FORA do círculo antes de o Zakar começar a mover-se. Evita que a animação pisque a cada passo do Player.")]
        [SerializeField, Min(0f)] private float moveStartDelay = 0.25f;
        [Tooltip("Segundos que o Player tem de permanecer DENTRO do círculo antes de o Zakar parar. Durante a janela o Zakar continua o movimento atual.")]
        [SerializeField, Min(0f)] private float moveStopDelay = 0.35f;
        [Tooltip("Rapidez com que a direção do movimento se reorienta (só a direção; a velocidade mantém-se constante). Maior = responde mais depressa.")]
        [SerializeField, Min(0.1f)] private float directionSmoothSpeed = 8f;

        [Header("=== vida / dano (passo 2 da campanha) ===")]
        [Tooltip("Vida máxima do Zakar.")]
        [SerializeField, Min(1f)] private float maxHealth = 500f;
        [Tooltip("Nome do Trigger no Animator quando o Zakar é atingido.")]
        [SerializeField] private string hurtTriggerName = "Hurt";
        [Tooltip("Nome do Trigger no Animator quando o Zakar morre.")]
        [SerializeField] private string deathTriggerName = "Death";

        [Header("=== vfx / loot (passo 5) ===")]
        [Tooltip("Prefab de sangue instanciado em cada golpe recebido (padrão Satanon). Criado SEM parent — sobrevive à destruição do Zakar — e limpa-se sozinho via VFXAutoDestroy/IVfxPlayback.")]
        [SerializeField] private GameObject bloodHitVfx;
        [Tooltip("Deslocamento do ponto de spawn do sangue relativamente à raiz do Zakar.")]
        [SerializeField] private Vector3 bloodHitOffset = new Vector3(0f, 1f, 0f);
        [Tooltip("Prefab de DISSOLVE lançado no momento em que a morte é declarada (padrão Satanon). Criado SEM parent e auto-destrói-se.")]
        [SerializeField] private GameObject vfxDied;
        [Tooltip("Deslocamento do ponto de spawn do dissolve relativamente à raiz do Zakar.")]
        [SerializeField] private Vector3 vfxDiedOffset = new Vector3(0f, 1f, 0f);
        [Tooltip("LootDropper chamado na morte. Se vazio, é procurado em filhos; sem LootDropper não há drop.")]
        [SerializeField] private LootDropper lootDropper;

        [Header("=== sons (padrão Satanon: SoundData + AudioSource 3D) ===")]
        [Tooltip("AudioSource do Zakar. Se vazio, é adicionado automaticamente (3D, playOnAwake off).")]
        [SerializeField] private AudioSource audioSource;
        [Tooltip("Impacto do golpe no CORPO do Zakar — tocado em cada TakeDamage.")]
        [SerializeField] private SoundData[] hitImpactSounds = new SoundData[0];
        [Tooltip("VOZ de dor do Zakar — tocada em cada TakeDamage, junto do impacto.")]
        [SerializeField] private SoundData[] hurtVoiceSounds = new SoundData[0];
        [Tooltip("VOZ do COMANDO aos capangas — tocada no momento em que ordena o ataque.")]
        [SerializeField] private SoundData[] commandVoiceSounds = new SoundData[0];
        [Tooltip("SWOOSH da espada — tocado no arranque de cada golpe normal (Attack_01/Combo_All/Kick).")]
        [SerializeField] private SoundData[] attackSwooshSounds = new SoundData[0];
        [Tooltip("DASH ATTACK (TwinRush) — tocado no momento em que a investida arranca.")]
        [SerializeField] private SoundData[] twinRushSounds = new SoundData[0];
        [Tooltip("INVOCAR CLONES (CloneSiege) — tocado no gesto de cerco, antes dos clones surgirem.")]
        [SerializeField] private SoundData[] summonSounds = new SoundData[0];

        [Header("=== comando dos capangas (voz Command) ===")]
        [Tooltip("ON: ao engajar, o Zakar ordena os capangas (voz Command) e AGUARDA parado enquanto eles atacam; entra em ação só quando todos caírem. Sem capangas atribuídos, a fase é ignorada.")]
        [SerializeField] private bool enableCommandPhase = true;
        [Tooltip("Capangas do Zakar (Array +). Podem estar pré-desativados na cena.")]
        [SerializeField] private GameObject[] minionObjects = new GameObject[0];
        [Tooltip("Se ON, ativa os GameObjects dos capangas no momento da ordem.")]
        [SerializeField] private bool activateMinionsOnCommand = true;
        [Tooltip("Nome do Trigger no Animator para o gesto de comando.")]
        [SerializeField] private string commandTriggerName = "Command";

        [Header("=== ataques (lista configurável) ===")]
        [Tooltip("ON: o Zakar ataca quando o Player está ao alcance, respeitando os cooldowns. Os danos são configurados nas EnemyWeaponHitbox (espada e pé), não aqui.")]
        [SerializeField] private bool enableAttacks = true;
        [Tooltip("Golpes disponíveis: cada entrada = Trigger do Animator + cooldown + alcance. Combo_All fica OPCIONAL (enabled OFF por defeito); para repor o Kick do boss, acrescenta uma entrada com triggerName Kick.")]
        [SerializeField] private List<ZakarAttackSetup> attacks = new List<ZakarAttackSetup>
        {
            new ZakarAttackSetup { enabled = true,  triggerName = "Attack_01", cooldown = 2.5f, range = 3.2f },
            new ZakarAttackSetup { enabled = true,  triggerName = "Attack_02", cooldown = 2.5f, range = 3.2f },
            new ZakarAttackSetup { enabled = true,  triggerName = "Combo_01",  cooldown = 4f,   range = 3.6f },
            new ZakarAttackSetup { enabled = true,  triggerName = "Combo_02",  cooldown = 4f,   range = 3.6f },
            new ZakarAttackSetup { enabled = false, triggerName = "Combo_All", cooldown = 6f,   range = 3.6f },
        };
        [Tooltip("Alcance mínimo: mais perto do que isto não tenta golpe.")]
        [SerializeField, Min(0f)] private float attackMinRange = 0.9f;
        [Tooltip("Segurança: encerra o ataque se o Animation Event AttackEnd não chegar.")]
        [SerializeField, Min(0.5f)] private float attackEndFallback = 3f;

        // Direção dos ataques: antes e durante os ataques o corpo encara o Player com
        // o MESMO facing retro da locomoção (8/6/2 direções), ao turnSpeed do modo —
        // sem campo de velocidade extra (attackFaceSpeed removido).

        [Header("=== ataques fortes — telegraphs (passo 6) ===")]
        [Tooltip("ON: mostra telegraphs (linhas no chão) antes dos ataques fortes. Requer o ZakarTelegraphDirector com um indicadorPrefab.")]
        [SerializeField] private bool enableStrongAttacks = true;
        [Tooltip("ZakarTelegraphDirector (pool de indicadores). Se vazio, é procurado no mesmo GameObject.")]
        [SerializeField] private ZakarTelegraphDirector telegraphs;
        [Tooltip("Segundos de aviso antes do ataque forte arrancar (janela de esquiva).")]
        [SerializeField, Min(0f)] private float telegraphLeadTime = 0.45f;
        [Tooltip("Largura da linha telegrafada (m).")]
        [SerializeField, Min(0.1f)] private float telegraphWidth = 1.5f;

        [Header("=== ataque forte: TwinRush (investida com espada) ===")]
        [Tooltip("ON: investida em linha reta com a espada aberta, com telegraph prévio.")]
        [SerializeField] private bool enableTwinRush = true;
        [Tooltip("Cooldown do TwinRush em segundos.")]
        [SerializeField, Min(0.1f)] private float twinRushCooldown = 8f;
        [Tooltip("Alcance mínimo para arrancar a investida.")]
        [SerializeField, Min(0.5f)] private float twinRushMinRange = 3.5f;
        [Tooltip("Alcance máximo para arrancar a investida (comprimento da linha telegrafada).")]
        [SerializeField, Min(1f)] private float twinRushMaxRange = 9f;
        [Tooltip("Velocidade da investida (m/s).")]
        [SerializeField, Min(1f)] private float twinRushSpeed = 24f;
        [Tooltip("Duração da investida (s).")]
        [SerializeField, Min(0.1f)] private float twinRushDuration = 0.4f;
        [Tooltip("Nome do Trigger no Animator da investida (estado Z_Dash).")]
        [SerializeField] private string twinRushTriggerName = "TwinRush";

        [Header("=== ataque forte: CloneSiege (cerco de clones) ===")]
        [Tooltip("ON: cerco cíclico de clones ao redor do Player (cada clone olha TOTALMENTE para o Player, telegrafa e golpeia).")]
        [SerializeField] private bool enableCloneSiege = true;
        [Tooltip("ZakarCloneSiege (pool de clones). Se vazio, é procurado no mesmo GameObject.")]
        [SerializeField] private ZakarCloneSiege cloneSiege;
        [Tooltip("Cooldown entre cercos em segundos.")]
        [SerializeField, Min(1f)] private float siegeCooldown = 18f;
        [Tooltip("Fração de vida abaixo da qual o cerco fica disponível (0.7 = a partir de 70% de vida). 1 = desde o início.")]
        [Range(0f, 1f)]
        [SerializeField] private float siegeHealthThreshold = 0.7f;
        [Tooltip("Nome do Trigger no Animator do gesto de cerco (estado Z_CloneSiege; usa o motion do Z_Command até teres clip próprio).")]
        [SerializeField] private string siegeTriggerName = "CloneSiege";
        [Tooltip("Distância final entre o Zakar e o Player antes de invocar os clones.")]
        [SerializeField, Min(0.5f)] private float siegePreparationDistance = 5f;
        [Tooltip("Velocidade a que o Zakar recua até ao ponto de preparação do cerco.")]
        [SerializeField, Min(0.1f)] private float siegePreparationSpeed = 3.5f;
        [Tooltip("Tolerância para considerar alcançado o ponto de preparação.")]
        [SerializeField, Min(0.01f)] private float siegePreparationTolerance = 0.08f;

        [Header("=== animator ===")]
        [SerializeField] private string walkBool = "Walk";
        [SerializeField] private string velocityParameterName = "Velocity";
        [Tooltip("Variação mínima de Velocity para reescrever o parâmetro.")]
        [SerializeField, Min(0f)] private float velocityWriteEpsilon = 0.01f;

        [Header("Camera Shake (Cinemachine Impulse)")]
        [Tooltip("Componente CinemachineImpulseSource anexado ao Satanon. Gera impulso quando o Satanon " +
                 "leva dano e no impacto do corpo ao chão na morte (via Animation Event GenerateDeathImpact). " +
                 "Se vazio, auto-resolvido no próprio GameObject.")]
        [SerializeField] private CinemachineImpulseSource impulseSource;

        // ---------------------------------------------------------------
        // ESTADO INTERNO
        // ---------------------------------------------------------------

        private bool isWalking;

        // Vida (passo 2 da campanha).
        private float currentHealth;
        private bool isDead;

        // Comando dos capangas.
        private class MinionEntry
        {
            public GameObject go;
            public IDamageable health;
        }

        private List<MinionEntry> minionRoster;
        private bool commandOrdered;
        private int commandTriggerHash;

        // Ataques (lista configurável): hashes/cooldowns por entrada, construídos no Awake.
        private ZakarAnimationEventRelay attackRelay;
        private bool attacking;
        private int currentAttackIndex = -1;
        private bool siegePreparing;
        private Vector3 siegePreparationTarget;
        // Centro fixo do círculo: capturado na posição B antes de Zakar se deslocar para A.
        private Vector3 siegeSpawnOrigin;
        private Vector3 siegeRetreatDirection;
        private bool siegePlayerFrozen;
        private float attackEndTime;
        private float[] attackLastUseTime = new float[0];

        // Ataques fortes (passo 6): telegraph + TwinRush + CloneSiege.
        private Coroutine telegraphRoutine;
        private Coroutine siegeRoutine;
        private bool dashActive;
        private Vector3 dashAim;
        private float dashEndTime;
        private float nextDashGhostTime;
        private float twinRushLastUse = -999f;
        private float lastSiegeTime = -999f;
        private bool deathVfxPlayed;
        private int[] attackHashes = new int[0];
        private int twinRushHash;
        private int siegeHash;

        // Suavização temporal: janela de arranque/paragem + direção contínua.
        private bool motionEngaged;
        private float moveStartTimer;
        private float moveStopTimer;
        private Vector3 smoothedDir;

        private Transform playerTarget;
        private PlayerBrain playerBrain;
        private float nextPlayerResolveTime;

        private readonly HashSet<int> animatorParameterHashes = new HashSet<int>();
        private int velocityHash;
        private int hurtTriggerHash;
        private int deathTriggerHash;
        private float lastSentVelocity;
        private bool walkAnimOn;

        // ---------------------------------------------------------------
        // CICLO
        // ---------------------------------------------------------------

        private void Awake()
        {
            if (body == null) body = GetComponent<Rigidbody>();
            if (animator == null) animator = GetComponentInChildren<Animator>();

            // Rodopio: sem isto, colisões giram o corpo do boss.
            if (body != null) body.freezeRotation = true;

            // Física manda: sem isto, o Animator (clips humanoides têm root motion
            // implícito) escreve a velocity do Rigidbody por cima do controlador
            // e o boss fica parado — mesmo problema já resolvido no Satanon.
            if (animator != null && animator.applyRootMotion)
                animator.applyRootMotion = false;

            // Índice dos parâmetros reais do controller — só escreve o que existir.
            if (animator != null)
            {
                AnimatorControllerParameter[] parameters = animator.parameters;
                for (int i = 0; i < parameters.Length; i++)
                    animatorParameterHashes.Add(parameters[i].nameHash);
                velocityHash = Animator.StringToHash(velocityParameterName);
                hurtTriggerHash = Animator.StringToHash(hurtTriggerName);
                deathTriggerHash = Animator.StringToHash(deathTriggerName);
                commandTriggerHash = Animator.StringToHash(commandTriggerName);
                attackHashes = new int[attacks != null ? attacks.Count : 0];
                attackLastUseTime = new float[attackHashes.Length];
                for (int i = 0; i < attackHashes.Length; i++)
                {
                    attackHashes[i] = Animator.StringToHash(attacks[i].triggerName);
                    attackLastUseTime[i] = -999f;
                }
                twinRushHash = Animator.StringToHash(twinRushTriggerName);
                siegeHash = Animator.StringToHash(siegeTriggerName);
            }

            attackRelay = GetComponent<ZakarAnimationEventRelay>();
            if (attackRelay == null) attackRelay = GetComponentInChildren<ZakarAnimationEventRelay>();

            if (heavyAttack == null) heavyAttack = GetComponent<EnemyHeavyAttack>();
            if (heavyAttack != null) heavyAttack.AddHeavyAttackName("DashAttack");

            if (telegraphs == null) telegraphs = GetComponent<ZakarTelegraphDirector>();
            if (cloneSiege == null) cloneSiege = GetComponent<ZakarCloneSiege>();

            if (impulseSource == null) impulseSource = GetComponent<CinemachineImpulseSource>();

            currentHealth = maxHealth;
            EnsureAudioSource();
            EnsureGhostTrail();
        }

        private void EnsureGhostTrail()
        {
            if (ghostTrail != null) return;
            ghostTrail = GetComponent<GhostTrail>();
            if (ghostTrail == null) ghostTrail = GetComponentInChildren<GhostTrail>(true);
        }

        // AudioSource 3D, playOnAwake off — mesmo padrão do Satanon.
        private void EnsureAudioSource()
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

        // Toda a lógica corre no FixedUpdate: decisões e física no mesmo passo
        // (padrão do Satanon — determinístico e seguro para o Rigidbody).
        private void FixedUpdate()
        {
            // Seguro contra algo reativar o root motion em runtime.
            if (animator != null && animator.applyRootMotion)
                animator.applyRootMotion = false;

            // Morto: corpo parado, sem locomoção nem facing.
            if (isDead)
            {
                StopMotion();
                UpdateWalkAnimation(false);
                UpdateVelocityParameter();
                return;
            }

            ResolvePlayerThrottled();
            if (!HasPlayer())
            {
                motionEngaged = false;
                moveStartTimer = 0f;
                moveStopTimer = 0f;
                EndAttack();
                StopMotion();
                UpdateWalkAnimation(false);
                UpdateVelocityParameter();
                return;
            }

            // Ataque em curso: termina por evento AttackEnd, pelo fallback de
            // segurança ou pelo fim da investida/cerco. O corpo SEMPRE encara o
            // Player (360°) — os ataques ficam direcionados ao alvo.
            if (attacking)
            {
                isWalking = siegePreparing && !dashActive;
                UpdateWalkAnimation(isWalking);

                if (dashActive)
                {
                    FaceDirection(dashAim); // investida trancada na direção telegrafada
                    ApplyDashMotion();
                    // Ghost trail determinístico: spawna em lockstep com a física
                    // da investida (coroutines de timer podiam falhar/ficar behind).
                    if (ghostTrail != null && Time.time >= nextDashGhostTime)
                    {
                        nextDashGhostTime = Time.time + 0.03f; // ghostInterval
                        ghostTrail.SpawnGhostNow();
                    }
                }
                else if (siegePreparing)
                {
                    FaceDirection(siegeRetreatDirection);
                    Vector3 toPreparation = ZakarCombatUtility.Flat(siegePreparationTarget - transform.position);
                    float remaining = toPreparation.magnitude;
                    if (remaining <= siegePreparationTolerance)
                    {
                        StopMotion();
                        siegePreparing = false;
                        isWalking = false;
                    }
                    else
                    {
                        float preparationSpeed = Mathf.Min(siegePreparationSpeed, remaining / Time.fixedDeltaTime);
                        ApplyMotion(toPreparation / remaining, preparationSpeed);
                        isWalking = true;
                    }
                    UpdateWalkAnimation(isWalking);
                }
                else
                {
                    StopMotion();
                    FacePlayer();
                }

                UpdateVelocityParameter();
                if (Time.time >= attackEndTime) EndAttack();
                return;
            }

            float distance = ZakarCombatUtility.FlatDistance(transform.position, playerTarget.position);
            float dt = Time.fixedDeltaTime;

            // Fase Command: capangas atacam primeiro — o Zakar aguarda PARADO,
            // virado para o Player, e só entra em ação quando todos caírem.
            if (minionRoster != null)
            {
                StopMotion();
                isWalking = false;
                UpdateWalkAnimation(false);
                FacePlayer();
                UpdateVelocityParameter();
                if (AllMinionsDefeated()) minionRoster = null;
                return;
            }

            // Círculo único + janelas de tempo: o Player TEM de se manter fora do
            // círculo durante moveStartDelay para o Zakar arrancar, e dentro dele
            // durante moveStopDelay para o Zakar parar. Assim a animação deixa de
            // piscar a cada passo/direção nova do Player.
            bool outsideCircle = distance > desiredDistance;
            if (outsideCircle)
            {
                moveStartTimer += dt;
                moveStopTimer = 0f;
            }
            else
            {
                moveStopTimer += dt;
                moveStartTimer = 0f;
            }

            if (!motionEngaged && moveStartTimer >= moveStartDelay)
            {
                if (enableCommandPhase && !commandOrdered && HasMinionsToOrder())
                {
                    // Capangas primeiro: ordem + voz Command, e o Zakar aguarda.
                    BeginCommanding();
                    moveStartTimer = 0f;
                }
                else
                {
                    motionEngaged = true;
                    smoothedDir = CurrentTargetDirection();
                }
            }
            else if (motionEngaged && moveStopTimer >= moveStopDelay)
            {
                motionEngaged = false;
            }

            if (motionEngaged)
            {
                // Reorienta só a DIREÇÃO, de forma contínua; a velocidade é constante.
                Vector3 targetDir = CurrentTargetDirection();
                if (targetDir.sqrMagnitude > 0.0001f)
                {
                    float t = 1f - Mathf.Exp(-directionSmoothSpeed * dt);
                    smoothedDir = Vector3.Slerp(smoothedDir, targetDir, t).normalized;
                }

                float speed = distance > fasterDistance ? walkFasterSpeed : walkSpeed;
                ApplyMotion(smoothedDir, speed);
                isWalking = true;
            }
            else
            {
                StopMotion();
                isWalking = false;
            }

            FacePlayer();
            TryStartAttack(distance);
            if (!attacking) TryStartStrongAttack(distance);
            UpdateWalkAnimation(isWalking);
            UpdateVelocityParameter();
        }

        /// <summary>Direção de perseguição deste passo (zero se dentro do círculo).</summary>
        private Vector3 CurrentTargetDirection()
        {
            if (playerTarget == null) return Vector3.zero;
            float distance = ZakarCombatUtility.FlatDistance(transform.position, playerTarget.position);
            if (distance <= desiredDistance) return Vector3.zero;

            Vector3 dir = ZakarCombatUtility.Flat(playerTarget.position - transform.position).normalized;
            if (!followPlayerAllSides)
                dir = ConstrainToFacingAxis(dir);
            return dir;
        }

        // ---------------------------------------------------------------
        // MOVIMENTO / FACING
        // ---------------------------------------------------------------

        private void ApplyMotion(Vector3 direction, float speed)
        {
            if (body != null && !body.isKinematic)
            {
                Vector3 velocity = direction.normalized * speed;
                // Y nunca sobe por causa do movimento (gravidade manda, igual Satanon).
                body.linearVelocity = new Vector3(velocity.x, Mathf.Min(body.linearVelocity.y, 0f), velocity.z);
            }
            else
            {
                Vector3 step = direction.normalized * (speed * Time.fixedDeltaTime);
                if (body != null) body.MovePosition(body.position + step);
                else transform.position += step;
            }
        }

        private void StopMotion()
        {
            if (body != null && !body.isKinematic)
                body.linearVelocity = new Vector3(0f, Mathf.Min(body.linearVelocity.y, 0f), 0f);
        }

        /// <summary>Modo retro restrito (followPlayerAllSides OFF): só avança/recua no eixo do facing;
        /// correção puramente lateral não move — o facing gira e o passo seguinte resolve.</summary>
        private Vector3 ConstrainToFacingAxis(Vector3 direction)
        {
            Vector3 facingAxis = ZakarCombatUtility.Flat(transform.forward).normalized;
            float along = Vector3.Dot(direction, facingAxis);
            if (Mathf.Abs(along) < 0.35f) return Vector3.zero;
            return facingAxis * Mathf.Sign(along);
        }

        /// <summary>Encara o Player com o filtro retro do modo escolhido (8/6/2).</summary>
        private void FacePlayer()
        {
            if (playerTarget == null) return;

            Vector3 currentFacing = ZakarCombatUtility.Flat(transform.forward);
            Vector3 desired = ZakarCombatUtility.SnapToFacing(playerTarget.position - transform.position, facingMode, currentFacing);
            if (desired.sqrMagnitude < 0.0001f) return;

            Quaternion target = Quaternion.LookRotation(desired);
            if (Quaternion.Angle(transform.rotation, target) < 0.5f) return;

            float step = turnSpeed * Time.fixedDeltaTime;
            if (body != null && !body.isKinematic)
                body.MoveRotation(Quaternion.RotateTowards(transform.rotation, target, step));
            else
                transform.rotation = Quaternion.RotateTowards(transform.rotation, target, step);
        }

        // ---------------------------------------------------------------
        // PLAYER
        // ---------------------------------------------------------------

        private void ResolvePlayerThrottled()
        {
            if (Time.time < nextPlayerResolveTime) return;
            nextPlayerResolveTime = Time.time + 0.5f;

            if (playerBrain != null && !playerBrain.gameObject.activeInHierarchy) playerBrain = null;
            if (playerTarget != null && !playerTarget.gameObject.activeInHierarchy) playerTarget = null;

            if (playerBrain == null && playerTarget != null)
                playerBrain = playerTarget.GetComponentInParent<PlayerBrain>();
            if (playerBrain == null)
                playerBrain = FindAnyObjectByType<PlayerBrain>();
            if (playerBrain != null && playerTarget == null)
                playerTarget = playerBrain.transform;
            if (playerTarget == null)
            {
                GameObject candidate = GameObject.FindGameObjectWithTag(playerTag);
                if (candidate != null) playerTarget = candidate.transform;
            }
        }

        private bool HasPlayer()
        {
            if (playerTarget == null || !playerTarget.gameObject.activeInHierarchy) return false;
            if (playerBrain != null && !playerBrain.IsAlive) return false;
            return true;
        }

        // ---------------------------------------------------------------
        // ANIMATOR (Velocity Float + Walk Bool, somente)
        // ---------------------------------------------------------------

        private void UpdateWalkAnimation(bool moving)
        {
            if (animator == null) return;

            int walkHash = Animator.StringToHash(walkBool);
            if (animatorParameterHashes.Contains(walkHash) && walkAnimOn != moving)
            {
                walkAnimOn = moving;
                animator.SetBool(walkHash, moving);
            }
        }

        /// <summary>Float Velocity = velocidade horizontal real do Zakar em m/s
        /// (mesma semântica do Satanon: lê o linearVelocity do Rigidbody no plano XZ).</summary>
        private void UpdateVelocityParameter()
        {
            if (animator == null || !animatorParameterHashes.Contains(velocityHash)) return;

            float speed = 0f;
            if (body != null)
            {
                Vector3 v = body.linearVelocity;
                speed = Mathf.Sqrt(v.x * v.x + v.z * v.z);
            }

            if (Mathf.Abs(speed - lastSentVelocity) <= velocityWriteEpsilon) return;
            animator.SetFloat(velocityHash, speed);
            lastSentVelocity = speed;
        }

        // ---------------------------------------------------------------
        // VIDA / DANO (IDamageable + IEnemyHealthUI — passo 2 da campanha)
        // ---------------------------------------------------------------

        public event Action<float, float> OnHealthChanged;
        public event Action OnDeath;

        public float CurrentHealth => currentHealth;
        public float MaxHealth => maxHealth;
        public bool IsAlive => !isDead;

        /// <summary>Recebe dano do EnemyWeaponHitbox (e de futuras fontes).
        /// Atingido → Trigger Hurt; vida a zero → Trigger Death + fade da barra.
        /// O knockback é ignorado: é um Boss.</summary>
        public void TakeDamage(float amount, float knockbackDistance = -1f)
        {
            // Invulnerável durante a sequência ofensiva: o dano só é aceite
            // depois de EndAttack(), durante a janela de cooldown.
            if (isDead || amount <= 0f || attacking) return;

            currentHealth = Mathf.Max(0f, currentHealth - amount);
            OnHealthChanged?.Invoke(currentHealth, maxHealth);
            PlayHitSounds();
            PlayBloodHitVFX();

            GenerateImpulse();


            if (currentHealth <= 0f)
            {
                Die();
                return;
            }
            SetAnimatorTrigger(hurtTriggerHash);
        }

        private void Die()
        {
            if (isDead) return;
            isDead = true;
            motionEngaged = false;
            moveStartTimer = 0f;
            moveStopTimer = 0f;
            minionRoster = null;
            EndAttack();
            StopMotion();
            SetAnimatorTrigger(deathTriggerHash);
            // O dissolve nasce NO MOMENTO em que a morte é declarada — não no cleanup
            // (mesma lição do Satanon: depois da animação demorava a surgir).
            PlayDeathVFX();
            OnDeath?.Invoke();
            BeginDeathCleanup();
        }

        // Dissolve de morte (padrão Satanon): instanciado SEM parent — vive
        // independente do Zakar — e limpa-se sozinho quando as partículas terminam.
        // Público: é também o Animation Event "PlayDeathVFX" do clip Z_Death (t=0).
        // O Die() já lança o dissolve no momento da morte — o guard evita spawn duplo.
        public void PlayDeathVFX()
        {
            if (deathVfxPlayed) return;
            deathVfxPlayed = true;
            SpawnVfxDied();
        }

        /// <summary>Animation Event "Play" do clip Z_Death (t=4.5s): relança o dissolve
        /// (almas a subir) no momento em que o corpo assenta.</summary>
        public void Play() => SpawnVfxDied();

        private void SpawnVfxDied()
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
        // à destruição do Zakar — e limpa-se sozinho quando a animação de partículas termina.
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

        // Morte: larga o loot (se houver LootDropper) e programa a destruição do objeto com o
        // VFXAutoDestroy já existente (sem partículas na raiz = fallback 6s + buffer 0.5s).
        private void BeginDeathCleanup()
        {
            DropLoot();

            VFXAutoDestroy autoDestroy = GetComponent<VFXAutoDestroy>();
            if (autoDestroy == null)
                autoDestroy = gameObject.AddComponent<VFXAutoDestroy>();
            autoDestroy.enabled = true;
        }

        private void DropLoot()
        {
            if (lootDropper == null)
            {
                lootDropper = GetComponentInChildren<LootDropper>();

                if (lootDropper == null)
                {
                    Debug.LogWarning("[ZakarBossController] Sem LootDropper — nenhum drop foi largado. " +
                                     "Adiciona o componente (com uma LootTable) ao Zakar.", this);
                    return;
                }
            }

            lootDropper.DropLoot();
        }

        private void SetAnimatorTrigger(int triggerHash)
        {
            if (animator == null || !animatorParameterHashes.Contains(triggerHash)) return;
            animator.SetTrigger(triggerHash);
        }

        // ---------------------------------------------------------------
        // ATAQUES (passo 4): Attack_01 / Combo_All (espada) e Kick (esfera)
        // ---------------------------------------------------------------

        /// <summary>Escolhe um ataque pronto (no alcance e fora de cooldown) e dispara-o.
        /// As janelas de dano abrem/fecham por Animation Events no ZakarAnimationEventRelay.</summary>
        private void TryStartAttack(float distance)
        {
            if (!enableAttacks || isDead || attacking) return;
            if (attacks == null || attacks.Count == 0) return;

            float now = Time.time;
            int[] ready = new int[attacks.Count];
            int n = 0;
            for (int i = 0; i < attacks.Count; i++)
            {
                ZakarAttackSetup a = attacks[i];
                if (a == null || !a.enabled) continue;
                if (distance < attackMinRange || distance > a.range) continue;
                if (now < attackLastUseTime[i] + a.cooldown) continue;
                ready[n++] = i;
            }
            if (n == 0) return;

            int pick = ready[UnityEngine.Random.Range(0, n)];
            attacking = true;
            attackEndTime = now + attackEndFallback;
            currentAttackIndex = pick;

            StopMotion();
            isWalking = false;
            FacePlayer(); // golpe nasce já virado para o Player (facing retro, turnSpeed)
            SetAnimatorTrigger(attackHashes[pick]);
            // O som da espada (swoosh) é disparado por Animation Event nos clips
            // (PlaySwooshSound — no ZakarAnimationEventRelay), no momento do swing.
        }

        // ---------------------------------------------------------------
        // ATAQUES FORTES (passo 6): telegraphs + TwinRush + CloneSiege
        // ---------------------------------------------------------------

        /// <summary>Ataques fortes em standby reativados: TwinRush (investida com telegraph)
        /// e CloneSiege (cerco de clones). Correm fora do ciclo dos ataques normais.</summary>
        private void TryStartStrongAttack(float distance)
        {
            if (!enableStrongAttacks || isDead || attacking || telegraphRoutine != null || siegeRoutine != null) return;

            float now = Time.time;

            // CloneSiege: disponível quando a vida desce abaixo do limiar, depois por cooldown.
            if (enableCloneSiege && cloneSiege != null &&
                currentHealth <= maxHealth * siegeHealthThreshold &&
                now >= lastSiegeTime + siegeCooldown)
            {
                BeginSiege(now);
                return;
            }

            if (!enableTwinRush) return;
            bool rushReady = distance >= twinRushMinRange && distance <= twinRushMaxRange &&
                             now >= twinRushLastUse + twinRushCooldown;
            if (!rushReady) return;

            twinRushLastUse = now;
            attacking = true;
            attackEndTime = now + telegraphLeadTime + twinRushDuration + 1.5f;
            telegraphRoutine = StartCoroutine(TwinRushRoutine());
        }

        /// <summary>Telegraph em linha (direção trancada) → Trigger TwinRush → investida com a
        /// espada aberta. A esquiva do Player é ler a linha e sair do caminho.</summary>
        private IEnumerator TwinRushRoutine()
        {
            Vector3 origin = transform.position;
            Vector3 aim = ZakarCombatUtility.Flat(playerTarget.position - origin);
            if (aim.sqrMagnitude < 0.01f) aim = ZakarCombatUtility.Flat(transform.forward);
            dashAim = aim.normalized;

            if (telegraphs != null)
                telegraphs.ShowLine(origin, origin + dashAim * twinRushMaxRange,
                                    telegraphWidth, telegraphLeadTime + twinRushDuration * 0.5f);

            if (telegraphLeadTime > 0f) yield return new WaitForSeconds(telegraphLeadTime);
            if (isDead) yield break;

            SetAnimatorTrigger(twinRushHash);

            dashActive = true;
            if (heavyAttack != null) heavyAttack.SetAttackName("DashAttack");
            dashEndTime = Time.time + twinRushDuration;
            nextDashGhostTime = 0f; // o primeiro ghost spawna já no próximo passo de física
            PlayRandomSound(twinRushSounds); // som do dash attack
            if (attackRelay != null) attackRelay.HitEnable(); // espada aberta durante a investida

            while (Time.time < dashEndTime && !isDead)
                yield return null;

            dashActive = false;
            if (attackRelay != null) attackRelay.HitDisable();
            EndAttack();
        }

        /// <summary>Corpo parado, gesto de cerco, e o ZakarCloneSiege corre o ciclo completo
        /// (clones entram em formação, telegrafam e golpeiam um por um).</summary>
        private void BeginSiege(float now)
        {
            lastSiegeTime = now;
            attacking = true;
            attackEndTime = now + 60f; // segurança; o fim real é o fim do cerco
            StopMotion();
            isWalking = false;
            UpdateWalkAnimation(false);

            // Mantém o Player no mesmo ponto durante o reposicionamento e o cerco.
            if (playerBrain != null)
            {
                playerBrain.SetMovementFrozen(true);
                siegePlayerFrozen = true;
            }

            // Guardar B ANTES do recuo. A invocação nunca deve usar a posição final de Zakar (A).
            siegeSpawnOrigin = transform.position;

            Vector3 away = ZakarCombatUtility.Flat(transform.position - playerTarget.position);
            if (away.sqrMagnitude < 0.0001f)
                away = -ZakarCombatUtility.Flat(playerTarget.forward);
            if (away.sqrMagnitude < 0.0001f)
                away = -ZakarCombatUtility.Flat(transform.forward);
            siegeRetreatDirection = away.normalized;

            Vector3 playerPosition = playerTarget.position;
            siegePreparationTarget = playerPosition + siegeRetreatDirection * siegePreparationDistance;
            siegePreparationTarget.y = transform.position.y;
            siegePreparing = true;

            siegeRoutine = StartCoroutine(SiegeRoutine());
        }

        private IEnumerator SiegeRoutine()
        {
            // Primeiro abre espaço: o Zakar vira as costas ao Player e recua
            // até à distância configurada no Inspector.
            while (siegePreparing && !isDead && playerTarget != null)
                yield return new WaitForFixedUpdate();

            if (isDead || playerTarget == null || cloneSiege == null)
            {
                siegeRoutine = null;
                EndAttack();
                yield break;
            }

            StopMotion();

            // Só depois de alcançar o ponto de preparação volta a encarar o Player.
            // Aqui usamos facing DIRECTO, sem o filtro Directions6/2 da locomoção:
            // esse filtro pode recusar direções verticais e prender a rotina para sempre.
            float turnDeadline = Time.time + 2f;
            while (!isDead && playerTarget != null)
            {
                Vector3 desiredFacing = ZakarCombatUtility.Flat(playerTarget.position - transform.position);
                if (desiredFacing.sqrMagnitude < 0.0001f) break;

                FaceDirection(desiredFacing);
                if (Vector3.Angle(transform.forward, desiredFacing) <= 2f ||
                    Time.time >= turnDeadline)
                    break;

                yield return new WaitForFixedUpdate();
            }

            if (isDead || playerTarget == null || cloneSiege == null)
            {
                siegeRoutine = null;
                EndAttack();
                yield break;
            }

            // O gesto e o som de invocação só acontecem depois do reposicionamento.
            SetAnimatorTrigger(siegeHash);
            PlayRandomSound(summonSounds);
            yield return new WaitForSeconds(0.35f);

            if (isDead || playerTarget == null || cloneSiege == null)
            {
                siegeRoutine = null;
                EndAttack();
                yield break;
            }

            yield return StartCoroutine(cloneSiege.RunSiege(playerTarget, telegraphs, siegeSpawnOrigin));

            siegeRoutine = null;
            if (!isDead) EndAttack();
        }

        private void ReleaseSiegePlayer()
        {
            if (!siegePlayerFrozen) return;
            siegePlayerFrozen = false;
            if (playerBrain != null) playerBrain.SetMovementFrozen(false);
        }

        /// <summary>Física da investida: velocity trancada na direção do telegraph (Y sempre cai).</summary>
        private void ApplyDashMotion()
        {
            if (body != null && !body.isKinematic)
            {
                body.linearVelocity = new Vector3(dashAim.x * twinRushSpeed,
                                                  Mathf.Min(body.linearVelocity.y, 0f),
                                                  dashAim.z * twinRushSpeed);
            }
            else
            {
                Vector3 step = dashAim * (twinRushSpeed * Time.fixedDeltaTime);
                if (body != null) body.MovePosition(body.position + step);
                else transform.position += step;
            }
        }

        private void FaceDirection(Vector3 flatDirection)
        {
            if (flatDirection.sqrMagnitude < 0.0001f) return;

            Quaternion target = Quaternion.LookRotation(flatDirection.normalized);
            if (Quaternion.Angle(transform.rotation, target) < 0.5f) return;

            float step = turnSpeed * Time.fixedDeltaTime;
            if (body != null && !body.isKinematic)
                body.MoveRotation(Quaternion.RotateTowards(transform.rotation, target, step));
            else
                transform.rotation = Quaternion.RotateTowards(transform.rotation, target, step);
        }

        private void EndAttack()
        {
            if (currentAttackIndex >= 0 && currentAttackIndex < attackLastUseTime.Length)
                attackLastUseTime[currentAttackIndex] = Time.time;
            currentAttackIndex = -1;
            siegePreparing = false;
            if (heavyAttack != null) heavyAttack.ClearAttackName();
            ReleaseSiegePlayer();

            if (telegraphRoutine != null)
            {
                StopCoroutine(telegraphRoutine);
                telegraphRoutine = null;
            }
            if (siegeRoutine != null)
            {
                StopCoroutine(siegeRoutine);
                siegeRoutine = null;
                if (cloneSiege != null) cloneSiege.ReturnAll(); // morte/interrupção = clones regressam ao pool
            }
            if (dashActive)
            {
                dashActive = false;
                if (attackRelay != null) attackRelay.HitDisable();
            }
            attacking = false;
        }

        /// <summary>Interrompe o ataque em curso (chamado pelo Clash de espadas via IClashInterruptible).
        /// Sem isto, o Zakar continuava a investida/lógica de ataque por cima do Clash — daí a
        /// dessincronia com o Clash do Player.</summary>
        public void InterruptAttack()
        {
            if (isDead || !attacking) return;
            EndAttack();
            StopMotion();
            if (attackRelay != null) attackRelay.HitDisable();
        }

        /// <summary>Chamado pelo ZakarAnimationEventRelay (Animation Event AttackEnd):
        /// devolve a locomoção ao Zakar no fim exato do clip.</summary>
        public void NotifyAttackAnimationEnded()
        {
            // TwinRush e CloneSiege têm ciclo próprio; um Animation Event genérico
            // não pode terminar a investida nem libertar o cerco antes dos clones.
            if (dashActive || siegePreparing || siegeRoutine != null) return;
            EndAttack();
        }

        // ---------------------------------------------------------------
        // COMANDO DOS CAPANGAS (voz Command + espera até caírem todos)
        // ---------------------------------------------------------------

        private bool HasMinionsToOrder()
        {
            // Só comanda se a lista tiver um minion VÁLIDO: sem ativação por
            // comando, um minion inativo não conta (não há nada para comandar).
            if (minionObjects == null || minionObjects.Length == 0) return false;
            for (int i = 0; i < minionObjects.Length; i++)
            {
                GameObject minion = minionObjects[i];
                if (minion == null) continue;
                if (!activateMinionsOnCommand && !minion.activeInHierarchy) continue;
                return true;
            }
            return false;
        }

        /// <summary>Ordena o avanço dos capangas: Trigger Command + voz Command,
        /// ativa-os se necessário e fica a aguardar até caírem todos.</summary>
        private void BeginCommanding()
        {
            commandOrdered = true;
            motionEngaged = false;
            moveStartTimer = 0f;
            moveStopTimer = 0f;
            StopMotion();
            isWalking = false;
            UpdateWalkAnimation(false);

            OrderMinions();
            SetAnimatorTrigger(commandTriggerHash);
            PlayRandomSound(commandVoiceSounds);
        }

        private void OrderMinions()
        {
            minionRoster = new List<MinionEntry>();
            if (minionObjects == null) return;
            for (int i = 0; i < minionObjects.Length; i++)
            {
                GameObject minion = minionObjects[i];
                if (minion == null) continue;
                if (activateMinionsOnCommand && !minion.activeSelf) minion.SetActive(true);
                minionRoster.Add(new MinionEntry
                {
                    go = minion,
                    health = minion.GetComponentInParent<IDamageable>()
                });
            }
        }

        private bool AllMinionsDefeated()
        {
            if (minionRoster == null || minionRoster.Count == 0) return true;
            for (int i = 0; i < minionRoster.Count; i++)
            {
                MinionEntry entry = minionRoster[i];
                if (entry.go == null) continue; // destruído = derrotado
                if (entry.health != null)
                {
                    if (entry.health.IsAlive) return false;
                }
                else if (entry.go.activeInHierarchy)
                {
                    return false; // sem IDamageable: considera vivo enquanto ativo
                }
            }
            return true;
        }

        // ---------------------------------------------------------------
        // SONS (mesmo padrão do Satanon: SoundData + PlayOneShot 3D)
        // ---------------------------------------------------------------

        /// <summary>Impacto do golpe no corpo + voz de dor (cada TakeDamage).</summary>
        private void PlayHitSounds()
        {
            PlayRandomSound(hitImpactSounds);
            PlayRandomSound(hurtVoiceSounds);
        }

        private void PlayRandomSound(SoundData[] sounds)
        {
            if (sounds == null || sounds.Length == 0) return;
            PlayOne(sounds[UnityEngine.Random.Range(0, sounds.Length)]);
        }

        /// <summary>Animation Event: toca um SoundData específico (definir no
        /// objectReferenceParameter do evento, ex.: sd_sfx_zak_swoosh_01).</summary>
        public void PlaySoundOneShot(SoundData sound) => PlayOne(sound);

        /// <summary>Animation Event sem parâmetros: toca um swoosh aleatório do
        /// attackSwooshSounds (o som da espada).</summary>
        public void PlaySwooshSound() => PlayRandomSound(attackSwooshSounds);

        private void PlayOne(SoundData selectedSound)
        {
            if (selectedSound == null || selectedSound.clip == null || audioSource == null) return;
            audioSource.pitch = selectedSound.GetPitch();
            audioSource.minDistance = selectedSound.minDistance;
            audioSource.maxDistance = selectedSound.maxDistance;
            audioSource.PlayOneShot(selectedSound.clip, selectedSound.volume);
        }

        /// <summary>Impulso de câmara (Cinemachine Impulse Source). Sem componente, não faz nada.
        /// Público para poder ser chamado diretamente por Animation Events (ex.: impacto do golpe).</summary>
        public void GenerateImpulse()
        {
            if (impulseSource == null) return;

            impulseSource.GenerateImpulse();
        }

        /// <summary>Versão com força (para Animation Events com Float definido, ex.: GenerateImpulse 1.5).
        /// O Unity Animation Event tenta primeiro a assinatura com o parâmetro do evento; com esta
        /// sobrecarga o evento com Float funciona sem avisos na consola.</summary>
        public void GenerateImpulse(float strength)
        {
            if (impulseSource == null) return;

            impulseSource.GenerateImpulse(Mathf.Max(0f, strength));
        }

        // ---------------------------------------------------------------
        // GIZMOS (tuning no editor)
        // ---------------------------------------------------------------

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(0.3f, 0.8f, 1f, 0.6f);
            Gizmos.DrawWireSphere(transform.position, desiredDistance);

            Gizmos.color = new Color(1f, 0.85f, 0.2f, 0.7f);
            float maxAttackRange = 0f;
            if (attacks != null)
            {
                for (int i = 0; i < attacks.Count; i++)
                    if (attacks[i] != null && attacks[i].enabled) maxAttackRange = Mathf.Max(maxAttackRange, attacks[i].range);
            }
            Gizmos.DrawWireSphere(transform.position, maxAttackRange);
            Gizmos.color = new Color(1f, 0.4f, 0.2f, 0.6f);
            Gizmos.DrawWireSphere(transform.position, attackMinRange);
        }
    }

    /// <summary>Configuração de um golpe normal do Zakar (lista "Attacks" no Inspector).
    /// Cada entrada = Trigger no Animator + cooldown + alcance máximo.</summary>
    [Serializable]
    public class ZakarAttackSetup
    {
        [Tooltip("ON/OFF deste golpe.")]
        public bool enabled = true;
        [Tooltip("Nome do Trigger no Animator (tem de existir como Trigger e estado).")]
        public string triggerName = "Attack_01";
        [Tooltip("Cooldown em segundos.")]
        [Min(0.1f)] public float cooldown = 2.5f;
        [Tooltip("Alcance máximo (plano XZ) em metros.")]
        [Min(0.5f)] public float range = 3.2f;
    }

    /// <summary>Utilitários de combate do Zakar — embutidos no controlador (o boss é autossuficiente).</summary>
    internal static class ZakarCombatUtility
    {
        public static Vector3 Flat(Vector3 v)
        {
            v.y = 0f;
            return v;
        }

        public static float FlatDistance(Vector3 a, Vector3 b)
        {
            return Flat(a - b).magnitude;
        }

        // Estilo retro: mesmo snap de 8 direções do Satanon (tabela idêntica).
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

        /// <summary>Encaixa qualquer direção XZ na grade de 8 direções do jogo (N, NE, E, SE, S, SO, O, NO).</summary>
        public static Vector3 SnapToEightDirections(Vector3 direction)
        {
            Vector3 flat = Flat(direction);
            if (flat.sqrMagnitude < 0.0001f) return Vector3.zero;

            float angle = Mathf.Atan2(flat.x, flat.z) * Mathf.Rad2Deg;
            int index = Mathf.RoundToInt(angle / 45f);
            index = ((index % 8) + 8) % 8;
            return EightDirections[index];
        }

        // FACING: conjuntos de direções de olhar por modo (igual ao Satanon). O movimento usa sempre 8.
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

        /// <summary>
        /// Encaixa uma direção XZ no modo de facing escolhido (igual ao Satanon):
        /// Directions8 = 45°; Directions6 = nunca olha N/S (cone vertical ±45° mantém o facing atual);
        /// Directions2 = só Este/Oeste (movimento vertical mantém o facing atual).
        /// </summary>
        public static Vector3 SnapToFacing(Vector3 direction, ZakarFacingMode mode, Vector3 currentFacing)
        {
            Vector3 flat = Flat(direction);
            if (flat.sqrMagnitude < 0.0001f) return currentFacing;
            flat.Normalize();

            switch (mode)
            {
                case ZakarFacingMode.Directions2:
                    if (Mathf.Abs(flat.x) < 0.01f) return currentFacing;
                    return flat.x > 0f ? FacingDirections2[0] : FacingDirections2[1];

                case ZakarFacingMode.Directions6:
                    float angle = Mathf.Atan2(flat.x, flat.z) * Mathf.Rad2Deg;
                    angle = (angle + 360f) % 360f;
                    if (angle <= 45f || angle >= 315f) return currentFacing;
                    if (angle > 135f && angle < 225f) return currentFacing;
                    return SnapToNearest(flat, FacingDirections6);

                default:
                    return SnapToEightDirections(flat);
            }
        }

        private static Vector3 SnapToNearest(Vector3 normalizedDirection, Vector3[] options)
        {
            float best = -2f;
            Vector3 bestVector = options[0];
            for (int i = 0; i < options.Length; i++)
            {
                float dot = Vector3.Dot(normalizedDirection, options[i]);
                if (dot > best)
                {
                    best = dot;
                    bestVector = options[i];
                }
            }
            return bestVector;
        }
    }
}
