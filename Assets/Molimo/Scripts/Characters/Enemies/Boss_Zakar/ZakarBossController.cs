using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace MolimoByLulucaGameDev
{
    /// <summary>
    /// Boss Controller do Zakar — espadachim de 2m, ágil e agressivo, com identidade de dash attacks
    /// e padrões geométricos rítmicos. FSM principal (Idle → Chase → Attack → Recover) com execução
    /// de ataques em coroutines isoladas, seleção ponderada anti-repetição, fases por vida, telegraphs
    /// via pool e cerco de clones cíclico. Integra-se com os sistemas existentes: IDamageable (arma do
    /// Player), IEnemyHealthUI (barras de mundo) e resolução robusta do player (tag + PlayerBrain).
    /// </summary>
    [DisallowMultipleComponent]
    [AddComponentMenu("Molimo/Boss/Zakar Boss Controller")]
    public class ZakarBossController : MonoBehaviour, IDamageable, IEnemyHealthUI
    {
        public enum ZakarState { Idle, Commanding, Chasing, Attacking, Recovering, Exhausted, Staggered, Die }
        public enum ZakarAttackId { DashStrike, CrescentVolley, TwinRushCombo, SpiralDanceCombo, CloneSiegeCombo }

        // ---------------------------------------------------------------
        // PERFIS DE ATAQUE + FASES (dados de tuning)
        // ---------------------------------------------------------------

        [Serializable]
        public class ZakarAttackProfile
        {
            public ZakarAttackId id;
            [Tooltip("Peso base na roleta de seleção.")]
            public float weight = 1f;
            [Tooltip("Distância mínima (plano XZ) para ser candidato.")]
            public float minRange = 0f;
            [Tooltip("Distância máxima (plano XZ) para ser candidato.")]
            public float maxRange = 10f;
            [Tooltip("Cooldown próprio (segundos).")]
            public float cooldown = 3f;

            [NonSerialized] public float lastUseTime = -999f;

            public bool IsReady => Time.time >= lastUseTime + cooldown;
        }

        [Serializable]
        public class ZakarPhase
        {
            [Tooltip("O boss entra nesta fase quando a vida fica abaixo desta fração (0-1).")]
            [Range(0f, 1f)] public float healthFractionBelow = 1f;
            [Tooltip("Multiplicador da velocidade de dash.")]
            public float dashSpeedMultiplier = 1f;
            [Tooltip(">=1 acelera o ritmo: telegraphs e batidas ficam mais curtos (divide por este valor).")]
            public float rhythmScale = 1f;
            [Tooltip("Multiplicador do peso dos combos na roleta.")]
            public float comboChanceMultiplier = 1f;
        }

        // ---------------------------------------------------------------
        // REFERÊNCIAS
        // ---------------------------------------------------------------

        [Header("=== referências ===")]
        [Tooltip("Rigidbody do Zakar (auto-resolvido se vazio). Movimento é 100% por aqui.")]
        [SerializeField] private Rigidbody body;
        [SerializeField] private Animator animator;
        [Tooltip("Diretor de telegraphs (auto-resolvido nos filhos se vazio).")]
        [SerializeField] private ZakarTelegraphDirector telegraphs;
        [Tooltip("Manager do cerco de clones (auto-resolvido nos filhos se vazio).")]
        [SerializeField] private ZakarCloneSiege siege;
        [Tooltip("GhostTrail do dash (auto-resolvido nos filhos se vazio). Mesmo componente do player.")]
        [SerializeField] private GhostTrail ghostTrail;
        [Tooltip("Hitbox da espada (auto-resolvida nos filhos se vazio). TODO o dano do Zakar vem daqui —\nnão há dano por zona. Adicionar EnemyWeaponHitbox + Collider Trigger na lâmina.")]
        [SerializeField] private EnemyWeaponHitbox swordHitbox;
        [Tooltip("Marcação de ataques pesados (auto-resolvida se vazio). Os nomes em heavyAttackNames\nfazem o golpe causar Knockdown mesmo em block (ex.: TwinRush, Siege).")]
        [SerializeField] private EnemyHeavyAttack heavyAttack;

        [Header("=== facing (estilo retro, igual Satanon) ===")]
        [Tooltip("Directions8 = todas as direções (Norte/Sul incluídas); " +
                 "Directions6 = Este, Oeste e diagonais (nunca olha para Norte/Sul); " +
                 "Directions2 = SUPER RETRO, só Este/Oeste (movimento vertical mantém o facing). " +
                 "O movimento/dash continua sempre em 8 direções.")]
        [SerializeField] private ZakarFacingMode facingMode = ZakarFacingMode.Directions6;

        [Header("=== player / deteção ===")]
        [SerializeField] private string playerTag = "Player";
        [Tooltip("Raio de ativação do boss.")]
        [SerializeField] private float detectionRadius = 14f;
        [Tooltip("Acima desta distância o boss volta a Idle.")]
        [SerializeField] private float loseInterestRadius = 26f;
        [SerializeField] private float chaseSpeed = 6.5f;
        [Tooltip("Distância a que o boss para de andar em direção ao player.")]
        [SerializeField] private float stopDistance = 1.8f;
        [SerializeField] private float turnSpeed = 540f;

        [Header("=== dash strike (ataque normal 1) ===")]
        [SerializeField] private float dashSpeed = 18f;
        [Tooltip("Distância extra para além do player (passa por ele).")]
        [SerializeField] private float dashOvershoot = 2f;
        [SerializeField] private float dashMinDistance = 2f;
        [SerializeField] private float dashMaxDistance = 12f;
        [SerializeField] private float dashDamage = 14f;
        [Tooltip("Tempo de telegraph da linha do dash — janela de esquiva.")]
        [SerializeField] private float dashTelegraphTime = 0.55f;
        [SerializeField] private float dashTelegraphWidth = 1.6f;

        [Header("=== crescent volley (ataque normal 2 — padrão geométrico) ===")]
        [SerializeField] private ZakarPatternShape volleyPattern = ZakarPatternShape.Star;
        [SerializeField] private int volleyPoints = 8;
        [SerializeField] private float volleyRadius = 4.5f;
        [Tooltip("Impactos divididos por batidas rítmicas (grupos de pontos).")]
        [SerializeField] private int volleyBeats = 4;
        [Tooltip("Intervalo entre batidas (segundos; dividido pelo rhythmScale da fase).")]
        [SerializeField] private float volleyBeatInterval = 0.25f;
        [SerializeField] private float volleyTelegraphTime = 0.8f;
        [SerializeField] private float volleyPointDiameter = 1.1f;
        [Tooltip("Duração da janela da hitbox em cada batida (o golpe em si, não o aviso).")]
        [SerializeField] private float volleySwingTime = 0.25f;
        [SerializeField] private float volleyDamage = 10f;

        [Header("=== combo twin rush (dash encadeado) ===")]
        [SerializeField] private int twinRushDashes = 3;
        [Tooltip("Ângulo de entrada alternado de cada dash do combo (graus).")]
        [SerializeField] private float twinRushAngleOffset = 35f;
        [SerializeField] private float twinRushOvershoot = 1.5f;
        [SerializeField] private float twinRushTelegraphTime = 0.35f;
        [Tooltip("Batida entre os dashes do combo.")]
        [SerializeField] private float twinRushBeat = 0.2f;
        [SerializeField] private float twinRushDamage = 12f;

        [Header("=== combo spiral dance (dash orbital + cortes) ===")]
        [SerializeField] private int spiralDancePoints = 6;
        [SerializeField] private float spiralArcDeg = 420f;
        [Tooltip("Raio inicial da espiral orbital (distância ao player).")]
        [SerializeField] private float spiralRadiusStart = 5f;
        [Tooltip("Raio final da espiral (aperta o cerco).")]
        [SerializeField] private float spiralRadiusEnd = 2.2f;
        [SerializeField] private float spiralCutTelegraphTime = 0.3f;
        [SerializeField] private float spiralCutLength = 4f;
        [SerializeField] private float spiralCutWidth = 1.3f;
        [SerializeField] private float spiralCutDamage = 12f;

        [Header("=== seleção / ritmo ===")]
        [Tooltip("Perfis de ataque — pesos, ranges e cooldowns individuais.")]
        [SerializeField] private List<ZakarAttackProfile> attackProfiles = new List<ZakarAttackProfile>
        {
            new ZakarAttackProfile { id = ZakarAttackId.DashStrike,      weight = 1.0f, minRange = 2f,  maxRange = 11f, cooldown = 2.2f },
            new ZakarAttackProfile { id = ZakarAttackId.CrescentVolley,  weight = 0.9f, minRange = 0f,  maxRange = 8f,  cooldown = 4.5f },
            new ZakarAttackProfile { id = ZakarAttackId.TwinRushCombo,   weight = 0.6f, minRange = 3f,  maxRange = 12f, cooldown = 7f },
            new ZakarAttackProfile { id = ZakarAttackId.SpiralDanceCombo,weight = 0.5f, minRange = 2f,  maxRange = 10f, cooldown = 9f },
            new ZakarAttackProfile { id = ZakarAttackId.CloneSiegeCombo, weight = 0.4f, minRange = 0f,  maxRange = 14f, cooldown = 14f },
        };
        [Tooltip("Penalização de repetir o último ataque (anti-monotonia).")]
        [SerializeField] private float repeatPenalty = 0.35f;
        [Tooltip("Pausa global entre ataques (segundos; dividida pelo rhythmScale).")]
        [SerializeField] private float attackInterval = 1.2f;
        [Tooltip("Tempo de recover após cada ataque (segundos; dividido pelo rhythmScale).")]
        [SerializeField] private float recoverTime = 0.6f;

        [Header("=== fases (por vida) — ordenar por threshold descendente no Inspector ===")]
        [SerializeField] private List<ZakarPhase> phases = new List<ZakarPhase>
        {
            new ZakarPhase { healthFractionBelow = 1f,  dashSpeedMultiplier = 1f,   rhythmScale = 1f,    comboChanceMultiplier = 0.6f },
            new ZakarPhase { healthFractionBelow = 0.66f, dashSpeedMultiplier = 1.15f, rhythmScale = 1.15f, comboChanceMultiplier = 1f },
            new ZakarPhase { healthFractionBelow = 0.33f, dashSpeedMultiplier = 1.3f,  rhythmScale = 1.3f,  comboChanceMultiplier = 1.6f },
        };

        [Header("=== vida / stagger ===")]
        [SerializeField] private float maxHealth = 600f;
        [Tooltip("Se ON, o boss pode ser interrompido por dano mesmo durante ataques (senão tem poise total em ataque).")]
        [SerializeField] private bool interruptsOnHit = false;
        [SerializeField] private float staggerDuration = 0.55f;

        [Header("=== fadiga (janelas de vulnerabilidade) ===")]
        [Tooltip("Se ON, o Zakar só leva dano quando Exausto (guarda total). OFF (padrão): leva dano normal sempre, e a Exaustão amplia o dano recebido.")]
        [SerializeField] private bool guardWhileNotExhausted = false;
        [Tooltip("Multiplicador de dano recebido enquanto Exausto (ignorado com guarda total ON).")]
        [SerializeField] private float exhaustedDamageMultiplier = 2f;
        [Tooltip("Duração da janela Exausto pós-ataque (segundos; dividida pelo rhythmScale da fase).")]
        [SerializeField] private float exhaustedDuration = 1.4f;
        [Tooltip("Marcos de vida (fração) que disparam uma Exaustão longa e vulnerável: metade e quase no fim. Cada marco dispara uma única vez.")]
        [SerializeField] private float[] exhaustedHealthThresholds = { 0.5f, 0.15f };
        [Tooltip("Duração da Exaustão longa disparada ao cruzar um marco de vida (segundos).")]
        [SerializeField] private float exhaustedMilestoneDuration = 3f;
        [SerializeField] private string exhaustedTrigger = "Exhausted";

        [Header("=== comando dos capangas ===")]
        [Tooltip("Capangas do Zakar (Array +). Ao engajar, ele ordena que avancem e aguarda em Idle/Commanding; entra em ação só quando todos caírem.")]
        [SerializeField] private GameObject[] minionObjects = new GameObject[0];
        [Tooltip("Se ON, ativa os GameObjects dos capangas no momento da ordem (podem ficar pré-desativados na cena).")]
        [SerializeField] private bool activateMinionsOnCommand = true;
        [SerializeField] private string commandTrigger = "Command";
        [SerializeField] private string enterActionTrigger = "EnterAction";
        [Tooltip("Pausa dramática após ordenar a própria entrada em ação (segundos).")]
        [SerializeField] private float enterActionDelay = 0.8f;

        [Header("=== animator (ligado ao Zakar_Anim_Controller) ===")]
        [Tooltip("Locomoção: bools Walk (andar) e Walk_Faster (corrida do chase) no controller.")]
        [SerializeField] private string walkBool = "Walk";
        [SerializeField] private string walkFasterBool = "Walk_Faster";
        [Tooltip("Ataques: Dash = dash strike; Slash/Kick = golpe curto (clip Z_Kick); Combo = combos; Siege = cerco.")]
        [SerializeField] private string dashTrigger = "Dash";
        [SerializeField] private string slashTrigger = "Kick";
        [SerializeField] private string comboTrigger = "Combo";
        [SerializeField] private string siegeTrigger = "Siege";
        [SerializeField] private string staggerTrigger = "Hurt";
        [SerializeField] private string deathTrigger = "Death";

        [Header("=== ground probe (segurança do dash) ===")]
        [SerializeField] private LayerMask groundMask;
        [SerializeField] private float groundProbeHeight = 3f;

        // ---------------------------------------------------------------
        // ESTADO INTERNO
        // ---------------------------------------------------------------

        private ZakarState state = ZakarState.Idle;
        private bool isDead;
        private float currentHealth;

        private Transform playerTarget;
        private PlayerBrain playerBrain;
        private float nextPlayerResolveTime;

        private Coroutine activeAttack;
        private Coroutine exhaustedWindow;
        private readonly HashSet<int> animatorParameterHashes = new HashSet<int>();
        private bool walkAnimOn;
        private bool fasterAnimOn;
        private ZakarAttackProfile lastAttackProfile;
        private ZakarAttackProfile previousAttackProfile;
        private float nextAttackAllowedTime;
        private float staggerTimer;
        private ZakarPhase fallbackPhase;
        private bool[] exhaustedThresholdsUsed;

        private List<MinionEntry> minionRoster;
        private bool engaged;

        private class MinionEntry
        {
            public GameObject go;
            public IDamageable health;
        }

        // ---------------------------------------------------------------
        // API pública (UI / debug — mesmo padrão de SatanoController)
        // ---------------------------------------------------------------

        public ZakarState CurrentState => state;
        public bool IsAttacking => state == ZakarState.Attacking;
        public float CurrentHealth => currentHealth;
        public float MaxHealth => maxHealth;
        public bool IsAlive => !isDead && currentHealth > 0f;

        public event Action<float, float> OnHealthChanged;
        public event Action OnDeath;

        /// <summary>Disparado quando a batalha começa (sai de Idle) — usado pela barra de boss em screen-space.</summary>
        public event Action OnEngage;

        // ---------------------------------------------------------------
        // CICLO
        // ---------------------------------------------------------------

        private void Awake()
        {
            if (body == null) body = GetComponent<Rigidbody>();
            if (animator == null) animator = GetComponentInChildren<Animator>();
            if (telegraphs == null) telegraphs = GetComponentInChildren<ZakarTelegraphDirector>();
            if (siege == null) siege = GetComponentInChildren<ZakarCloneSiege>();
            if (ghostTrail == null) ghostTrail = GetComponentInChildren<GhostTrail>();
            if (swordHitbox == null) swordHitbox = GetComponentInChildren<EnemyWeaponHitbox>();
            if (heavyAttack == null)
            {
                heavyAttack = GetComponent<EnemyHeavyAttack>();
                if (heavyAttack == null) heavyAttack = GetComponentInChildren<EnemyHeavyAttack>();
            }

            // Rodopio: sem isto, colisões durante o chase/dash giram o corpo do boss.
            if (body != null) body.freezeRotation = true;

            // Índice dos parâmetros reais do controller — TryTrigger ignora os que não existem.
            if (animator != null)
            {
                AnimatorControllerParameter[] parameters = animator.parameters;
                for (int i = 0; i < parameters.Length; i++)
                    animatorParameterHashes.Add(parameters[i].nameHash);
            }

            currentHealth = maxHealth;
            exhaustedThresholdsUsed = new bool[exhaustedHealthThresholds != null ? exhaustedHealthThresholds.Length : 0];

            fallbackPhase = new ZakarPhase { healthFractionBelow = 2f, dashSpeedMultiplier = 1f, rhythmScale = 1f, comboChanceMultiplier = 1f };
        }

        private void Update()
        {
            if (isDead) return;

            ResolvePlayerThrottled();
            UpdateLocomotionAnimation();

            switch (state)
            {
                case ZakarState.Idle:
                    UpdateIdle();
                    break;
                case ZakarState.Chasing:
                    UpdateChase();
                    break;
                case ZakarState.Commanding:
                    UpdateCommanding();
                    break;
                case ZakarState.Recovering:
                    UpdateRecovering();
                    break;
                case ZakarState.Exhausted:
                    // Janela de punição cronometrada: pós-ataque vive dentro da coroutine do
                    // ataque; a de marco de vida tem coroutine própria (exhaustedWindow).
                    // Segurança: se nenhuma estiver ativa (stagger/disable), sai da janela.
                    if (activeAttack == null && exhaustedWindow == null)
                        state = HasPlayer() ? DetermineCombatState() : ZakarState.Idle;
                    break;
                case ZakarState.Staggered:
                    UpdateStaggered();
                    break;
                case ZakarState.Attacking:
                    break; // a coroutine do ataque manda
            }
        }

        private void OnDisable()
        {
            if (activeAttack != null)
            {
                StopCoroutine(activeAttack);
                activeAttack = null;
            }
            if (exhaustedWindow != null)
            {
                StopCoroutine(exhaustedWindow);
                exhaustedWindow = null;
            }
            if (body != null) body.linearVelocity = Vector3.zero;
        }

        // ---------------------------------------------------------------
        // FSM
        // ---------------------------------------------------------------

        private void UpdateIdle()
        {
            if (body != null) body.linearVelocity = Vector3.zero;
            if (HasPlayer() && FlatDistanceToPlayer() <= detectionRadius)
                EngageBattle();
        }

        // ---------------------------------------------------------------
        // COMANDO DOS CAPANGAS (eles avançam primeiro; Zakar aguarda)
        // ---------------------------------------------------------------

        private void EngageBattle()
        {
            if (!engaged)
            {
                engaged = true;
                OnEngage?.Invoke();
            }

            if (HasMinionsToCommand())
                EnterCommanding();
            else
                state = ZakarState.Chasing;
        }

        private void EnterCommanding()
        {
            state = ZakarState.Commanding;
            TryTrigger(commandTrigger);
            OrderMinions();
        }

        private void UpdateCommanding()
        {
            if (body != null) body.linearVelocity = Vector3.zero;
            if (!HasPlayer())
            {
                state = ZakarState.Idle;
                return;
            }

            TurnTowards(playerTarget.position);

            if (AllMinionsDefeated())
                EnterAction();
        }

        private void EnterAction()
        {
            minionRoster = null;
            TryTrigger(enterActionTrigger);
            state = HasPlayer() ? ZakarState.Chasing : ZakarState.Idle;
            nextAttackAllowedTime = Time.time + enterActionDelay;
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

        private bool HasMinionsToCommand()
        {
            if (minionObjects == null) return false;
            for (int i = 0; i < minionObjects.Length; i++)
            {
                if (minionObjects[i] != null) return true;
            }
            return false;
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

        private ZakarState DetermineCombatState()
        {
            // Se ainda há capangas de pé (ex.: boss interrompido a meio do cerco), volta a aguardar.
            return (minionRoster != null && !AllMinionsDefeated()) ? ZakarState.Commanding : ZakarState.Chasing;
        }

        private void UpdateChase()
        {
            if (!HasPlayer() || FlatDistanceToPlayer() > loseInterestRadius)
            {
                if (body != null) body.linearVelocity = Vector3.zero;
                state = ZakarState.Idle;
                return;
            }

            float distance = FlatDistanceToPlayer();
            TurnTowards(playerTarget.position);

            if (distance > stopDistance && body != null)
            {
                Vector3 dir = ZakarCombatUtility.Flat(playerTarget.position - transform.position).normalized;
                body.linearVelocity = dir * chaseSpeed;
            }
            else if (body != null)
            {
                body.linearVelocity = Vector3.zero;
            }

            if (Time.time >= nextAttackAllowedTime)
            {
                ZakarAttackProfile profile = PickAttack(distance);
                if (profile != null)
                    BeginAttack(profile);
            }
        }

        private void UpdateRecovering()
        {
            // O recover é contado dentro da coroutine do ataque; este estado só existe
            // para leitura externa (UI/debug) entre o fim do golpe e o regresso ao Chase.
        }

        private void UpdateStaggered()
        {
            staggerTimer -= Time.deltaTime;
            if (staggerTimer <= 0f)
                state = HasPlayer() ? DetermineCombatState() : ZakarState.Idle;
        }

        private void BeginAttack(ZakarAttackProfile profile)
        {
            state = ZakarState.Attacking;
            if (body != null) body.linearVelocity = Vector3.zero;
            profile.lastUseTime = Time.time;
            previousAttackProfile = lastAttackProfile;
            lastAttackProfile = profile;
            activeAttack = StartCoroutine(RunAttackRoutine(profile));
        }

        private IEnumerator RunAttackRoutine(ZakarAttackProfile profile)
        {
            switch (profile.id)
            {
                case ZakarAttackId.DashStrike:
                    yield return DashStrikeRoutine();
                    break;
                case ZakarAttackId.CrescentVolley:
                    yield return CrescentVolleyRoutine();
                    break;
                case ZakarAttackId.TwinRushCombo:
                    yield return TwinRushRoutine();
                    break;
                case ZakarAttackId.SpiralDanceCombo:
                    yield return SpiralDanceRoutine();
                    break;
                case ZakarAttackId.CloneSiegeCombo:
                    yield return CloneSiegeRoutine();
                    break;
            }

            if (isDead) yield break;

            // Recover → Exausto pós-ataque (janela curta de punição, dano amplificado) → combate.
            float rhythm = CurrentPhase().rhythmScale;
            state = ZakarState.Recovering;
            yield return new WaitForSeconds(recoverTime / rhythm);
            if (isDead) yield break;

            state = ZakarState.Exhausted;
            TryTrigger(exhaustedTrigger);
            yield return new WaitForSeconds(exhaustedDuration / rhythm);
            if (isDead) yield break;

            nextAttackAllowedTime = Time.time + attackInterval / rhythm;
            state = HasPlayer() ? DetermineCombatState() : ZakarState.Idle;
            activeAttack = null;
        }

        // ---------------------------------------------------------------
        // ATAQUES NORMAIS
        // ---------------------------------------------------------------

        private IEnumerator DashStrikeRoutine()
        {
            if (!HasPlayer()) yield break;

            Vector3 playerPos = playerTarget.position;
            float distance = ZakarCombatUtility.FlatDistance(transform.position, playerPos);
            float dashDistance = Mathf.Clamp(distance + dashOvershoot, dashMinDistance, dashMaxDistance);
            Vector3 dir = ZakarCombatUtility.SnapToEightDirections(playerPos - transform.position);
            Vector3 target = ClampDashTarget(transform.position + dir * dashDistance);

            if (telegraphs != null)
                telegraphs.ShowLine(transform.position, target, dashTelegraphWidth,
                    dashTelegraphTime / CurrentPhase().rhythmScale, telegraphs.DefaultColor);

            TryTrigger(dashTrigger);
            yield return new WaitForSeconds(dashTelegraphTime / CurrentPhase().rhythmScale);
            if (isDead) yield break;

            // Ataque normal: blockável (o Player anula com escudo + recuo).
            OpenSwing(dashDamage, "DashStrike", heavy: false);
            yield return DashThrough(target);
            CloseSwing();
        }

        private IEnumerator CrescentVolleyRoutine()
        {
            if (!HasPlayer()) yield break;

            Vector3 center = playerTarget.position;
            float startAngle = UnityEngine.Random.Range(0f, 360f);
            Vector3[] points = ZakarGeometricPattern.Build(volleyPattern, center, volleyRadius, volleyPoints, startAngle);

            // Leitura global primeiro: TODOS os pontos telegrafados de uma vez.
            if (telegraphs != null)
                telegraphs.ShowPattern(points, volleyPointDiameter,
                    volleyTelegraphTime + volleyBeatInterval * volleyBeats / CurrentPhase().rhythmScale,
                    telegraphs.DefaultColor);

            yield return new WaitForSeconds(volleyTelegraphTime / CurrentPhase().rhythmScale);
            if (isDead) yield break;

            // Cada batida é um golpe da lâmina: anima a espada e abre a janela da hitbox.
            // Os pontos telegrafados são leitura visual — o dano sai do contacto da espada.
            for (int beat = 0; beat < Mathf.Max(1, volleyBeats); beat++)
            {
                TryTrigger(slashTrigger);
                OpenSwing(volleyDamage, "Volley", heavy: false);
                yield return new WaitForSeconds(volleySwingTime / CurrentPhase().rhythmScale);
                CloseSwing();

                if (beat < volleyBeats - 1)
                    yield return new WaitForSeconds(volleyBeatInterval / CurrentPhase().rhythmScale);
            }
        }

        // ---------------------------------------------------------------
        // COMBOS
        // ---------------------------------------------------------------

        /// <summary>Twin Rush: dashes encadeados com entradas alternadas e ritmo crescente.</summary>
        private IEnumerator TwinRushRoutine()
        {
            if (!HasPlayer()) yield break;
            TryTrigger(comboTrigger);

            float rhythm = CurrentPhase().rhythmScale;
            for (int i = 0; i < twinRushDashes && !isDead && HasPlayer(); i++)
            {
                float side = (i % 2 == 0) ? 1f : -1f;
                Vector3 playerPos = playerTarget.position;
                Vector3 approach = Quaternion.Euler(0f, side * twinRushAngleOffset, 0f) *
                                   ZakarCombatUtility.SnapToEightDirections(playerPos - transform.position);
                Vector3 target = ClampDashTarget(playerPos + approach * twinRushOvershoot);

                if (telegraphs != null)
                    telegraphs.ShowLine(transform.position, target, dashTelegraphWidth,
                        twinRushTelegraphTime / rhythm, telegraphs.ComboColor);

                yield return new WaitForSeconds(twinRushTelegraphTime / rhythm);
                if (isDead) yield break;

                // Combo: pesado — em block reduz dano e causa Knockdown.
                OpenSwing(twinRushDamage, "TwinRush", heavy: true);
                yield return DashThrough(target);
                CloseSwing();
                yield return new WaitForSeconds(twinRushBeat / rhythm);
            }
        }

        /// <summary>Spiral Dance: dash orbital em espiral em volta do player, com corte em cada chegada.</summary>
        private IEnumerator SpiralDanceRoutine()
        {
            if (!HasPlayer()) yield break;
            TryTrigger(comboTrigger);

            float rhythm = CurrentPhase().rhythmScale;
            Vector3[] orbit = ZakarGeometricPattern.Spiral(playerTarget.position, spiralRadiusStart, spiralRadiusEnd,
                spiralArcDeg, spiralDancePoints, UnityEngine.Random.Range(0f, 360f));

            for (int i = 0; i < orbit.Length && !isDead && HasPlayer(); i++)
            {
                Vector3 point = ClampDashTarget(orbit[i]);
                yield return DashThrough(point, 0f, 0f, isHeavy: false); // deslocamento orbital sem dano

                // Corte curto na chegada: linha boss → player com janela apertada.
                Vector3 playerPos = playerTarget.position;
                Vector3 cutEnd = playerPos + ZakarCombatUtility.SnapToEightDirections(playerPos - transform.position) * spiralCutLength;
                if (telegraphs != null)
                    telegraphs.ShowLine(transform.position, cutEnd, spiralCutWidth,
                        spiralCutTelegraphTime / rhythm, telegraphs.ComboColor);

                yield return new WaitForSeconds(spiralCutTelegraphTime / rhythm);
                if (isDead) yield break;

                // Corte: golpe curto da lâmina com janela da hitbox.
                TryTrigger(slashTrigger);
                OpenSwing(spiralCutDamage, "SpiralDance", heavy: false);
                yield return new WaitForSeconds(0.15f / rhythm);
                CloseSwing();
            }
        }

        /// <summary>Clone Siege: cerco cíclico de clones + ação final do Zakar (dash pelo centro).</summary>
        private IEnumerator CloneSiegeRoutine()
        {
            if (!HasPlayer()) yield break;
            TryTrigger(siegeTrigger);

            if (siege != null)
            {
                yield return siege.RunSiege(playerTarget, telegraphs, transform.position);
            }
            else
            {
                // Fallback defensivo: sem manager, fecha com um volley em estrela.
                yield return CrescentVolleyRoutine();
            }

            if (isDead || !HasPlayer()) yield break;

            // Ação final do ciclo: dash limpo através do player.
            Vector3 playerPos = playerTarget.position;
            Vector3 dir = ZakarCombatUtility.SnapToEightDirections(playerPos - transform.position);
            Vector3 target = ClampDashTarget(playerPos + dir * dashOvershoot);
            if (telegraphs != null)
                telegraphs.ShowLine(transform.position, target, dashTelegraphWidth,
                    dashTelegraphTime / CurrentPhase().rhythmScale, telegraphs.ComboColor);

            yield return new WaitForSeconds(dashTelegraphTime / CurrentPhase().rhythmScale);
            if (isDead) yield break;
            // Ação final do combo: pesada — em block causa Knockdown.
            OpenSwing(dashDamage, "Siege", heavy: true);
            yield return DashThrough(target);
            CloseSwing();
        }

        // ---------------------------------------------------------------
        // MOVIMENTO (dash compartilhado por todos os ataques)
        // ---------------------------------------------------------------

        /// <summary>Dash puro (movimento + facing + ghost trail). O dano vem da hitbox da espada,
        /// cuja janela é aberta/fechada por quem chama (OpenSwing/CloseSwing).</summary>
        private IEnumerator DashThrough(Vector3 target)
        {
            Vector3 flat = ZakarCombatUtility.Flat(target - transform.position);
            float distance = flat.magnitude;
            if (distance < 0.05f || body == null) yield break;

            Vector3 dir = flat / distance;
            float speed = dashSpeed * CurrentPhase().dashSpeedMultiplier;
            FaceInstant(dir);

            // GhostTrail durante o dash (mesma assinatura visual do dash do player).
            if (ghostTrail != null)
                ghostTrail.ShowGhostTrail(distance / Mathf.Max(0.1f, speed));

            float traveled = 0f;

            while (traveled < distance && !isDead)
            {
                body.linearVelocity = dir * speed;
                traveled += speed * Time.fixedDeltaTime;

                yield return new WaitForFixedUpdate();
            }

            if (body != null) body.linearVelocity = Vector3.zero;
        }

        /// <summary>Abre a janela de dano da espada. heavy = golpe causa Knockdown mesmo em block
        /// (via EnemyHeavyAttack: o nome tem de constar em heavyAttackNames).</summary>
        private void OpenSwing(float damage, string attackName, bool heavy)
        {
            if (swordHitbox == null) return;
            swordHitbox.SetDamage(damage);
            if (heavyAttack != null)
            {
                if (heavy) heavyAttack.SetAttackName(attackName);
                else heavyAttack.ClearAttackName();
            }
            swordHitbox.BeginSwing();
        }

        private void CloseSwing()
        {
            if (swordHitbox != null) swordHitbox.EndSwing();
            if (heavyAttack != null) heavyAttack.ClearAttackName();
        }

        private void TurnTowards(Vector3 worldPosition)
        {
            Vector3 currentFacing = ZakarCombatUtility.Flat(transform.forward);
            Vector3 dir = ZakarCombatUtility.SnapToFacing(worldPosition - transform.position, facingMode, currentFacing);
            if (dir.sqrMagnitude < 0.0001f) return;
            Quaternion target = Quaternion.LookRotation(dir);
            if (Quaternion.Angle(transform.rotation, target) < 1f) return;

            if (body != null) body.MoveRotation(Quaternion.RotateTowards(transform.rotation, target, turnSpeed * Time.deltaTime));
            else transform.rotation = Quaternion.RotateTowards(transform.rotation, target, turnSpeed * Time.deltaTime);
        }

        private void FaceInstant(Vector3 flatDirection)
        {
            Vector3 currentFacing = ZakarCombatUtility.Flat(transform.forward);
            Vector3 dir = ZakarCombatUtility.SnapToFacing(flatDirection, facingMode, currentFacing);
            if (dir.sqrMagnitude < 0.0001f) return;
            if (body != null) body.MoveRotation(Quaternion.LookRotation(dir));
            else transform.rotation = Quaternion.LookRotation(dir);
        }

        private Vector3 ClampDashTarget(Vector3 target)
        {
            if (groundMask.value == 0) return target;

            Vector3 origin = target + Vector3.up * groundProbeHeight;
            if (Physics.Raycast(origin, Vector3.down, out RaycastHit hit, groundProbeHeight * 2f, groundMask, QueryTriggerInteraction.Ignore))
                target.y = hit.point.y;
            return target;
        }

        // ---------------------------------------------------------------
        // SELEÇÃO INTELIGENTE DE ATAQUES
        // ---------------------------------------------------------------

        private ZakarAttackProfile PickAttack(float distance)
        {
            float total = 0f;
            for (int i = 0; i < attackProfiles.Count; i++)
            {
                ZakarAttackProfile p = attackProfiles[i];
                if (p == null || !p.IsReady) continue;
                if (distance < p.minRange || distance > p.maxRange) continue;
                total += EffectiveWeight(p);
            }
            if (total <= 0f) return null;

            float roll = UnityEngine.Random.Range(0f, total);
            for (int i = 0; i < attackProfiles.Count; i++)
            {
                ZakarAttackProfile p = attackProfiles[i];
                if (p == null || !p.IsReady) continue;
                if (distance < p.minRange || distance > p.maxRange) continue;
                roll -= EffectiveWeight(p);
                if (roll <= 0f) return p;
            }
            return null;
        }

        private float EffectiveWeight(ZakarAttackProfile profile)
        {
            float weight = Mathf.Max(0.01f, profile.weight);

            // Anti-monotonia: o último ataque pesa pouco, o penúltimo pesa meio pouco.
            if (profile == lastAttackProfile) weight *= repeatPenalty;
            else if (profile == previousAttackProfile) weight *= repeatPenalty * 0.5f;

            // Combos (enum ordenado: normais primeiro) escalam com a fase.
            if (profile.id >= ZakarAttackId.TwinRushCombo)
                weight *= CurrentPhase().comboChanceMultiplier;

            return weight;
        }

        private ZakarPhase CurrentPhase()
        {
            if (phases == null || phases.Count == 0) return fallbackPhase;

            float fraction = maxHealth > 0f ? currentHealth / maxHealth : 1f;
            ZakarPhase best = null;
            for (int i = 0; i < phases.Count; i++)
            {
                ZakarPhase phase = phases[i];
                if (phase == null) continue;
                // A fase ativa é a de MENOR threshold que ainda contém a vida atual.
                if (fraction <= phase.healthFractionBelow &&
                    (best == null || phase.healthFractionBelow < best.healthFractionBelow))
                    best = phase;
            }
            return best != null ? best : phases[0];
        }

        // ---------------------------------------------------------------
        // DANO / STAGGER / MORTE (IDamageable + IEnemyHealthUI)
        // ---------------------------------------------------------------

        public void TakeDamage(float amount, float knockbackDistance = -1f)
        {
            if (isDead || amount <= 0f) return;

            // Regra: dano normal em qualquer momento; na janela Exausto o golpe penetra
            // a guarda e é amplificado. Com guarda total ON, só a Exaustão aceita dano.
            bool exhausted = state == ZakarState.Exhausted;
            if (guardWhileNotExhausted && !exhausted)
                return;
            if (exhausted)
                amount *= Mathf.Max(1f, exhaustedDamageMultiplier);

            currentHealth = Mathf.Max(0f, currentHealth - amount);
            OnHealthChanged?.Invoke(currentHealth, maxHealth);

            if (currentHealth <= 0f)
            {
                Die();
                return;
            }

            // Exaustão longa ao cruzar marcos de vida (metade / quase no fim).
            CheckExhaustionMilestone();

            // Dentro do Exhausted o hit NÃO interrompe a janela (o player deve poder castigar).
            // Stagger fica disponível via EnterStagger() para mecânicas futuras (stuns telegrafados).
            if (state == ZakarState.Attacking && interruptsOnHit)
                EnterStagger(staggerDuration);
        }

        private void CheckExhaustionMilestone()
        {
            if (exhaustedHealthThresholds == null || exhaustedHealthThresholds.Length == 0) return;
            if (exhaustedThresholdsUsed == null || exhaustedThresholdsUsed.Length != exhaustedHealthThresholds.Length)
                exhaustedThresholdsUsed = new bool[exhaustedHealthThresholds.Length];

            float fraction = maxHealth > 0f ? currentHealth / maxHealth : 1f;
            for (int i = 0; i < exhaustedHealthThresholds.Length; i++)
            {
                if (exhaustedThresholdsUsed[i] || fraction > exhaustedHealthThresholds[i]) continue;

                exhaustedThresholdsUsed[i] = true;
                EnterExhausted(exhaustedMilestoneDuration);
                return;
            }
        }

        /// <summary>Exaustão voluntária: interrompe o que estiver fazendo e abre janela vulnerável.</summary>
        private void EnterExhausted(float duration)
        {
            if (isDead || state == ZakarState.Exhausted) return;

            if (activeAttack != null)
            {
                StopCoroutine(activeAttack);
                activeAttack = null;
            }
            if (exhaustedWindow != null)
            {
                StopCoroutine(exhaustedWindow);
                exhaustedWindow = null;
            }
            if (body != null) body.linearVelocity = Vector3.zero;

            state = ZakarState.Exhausted;
            TryTrigger(exhaustedTrigger);
            exhaustedWindow = StartCoroutine(ExhaustedWindowRoutine(Mathf.Max(0.1f, duration)));
        }

        private IEnumerator ExhaustedWindowRoutine(float duration)
        {
            yield return new WaitForSeconds(duration);
            exhaustedWindow = null;
            if (isDead) yield break;

            nextAttackAllowedTime = Time.time + attackInterval / CurrentPhase().rhythmScale;
            state = HasPlayer() ? DetermineCombatState() : ZakarState.Idle;
        }

        /// <summary>Interrompe o boss e entra em Staggered (para stuns telegrafados ou mecânicas futuras).</summary>
        public void EnterStagger(float duration)
        {
            if (isDead) return;

            if (activeAttack != null)
            {
                StopCoroutine(activeAttack);
                activeAttack = null;
            }
            if (body != null) body.linearVelocity = Vector3.zero;
            CloseSwing();

            state = ZakarState.Staggered;
            staggerTimer = Mathf.Max(0.1f, duration);
            TryTrigger(staggerTrigger);
        }

        private void Die()
        {
            isDead = true;
            state = ZakarState.Die;

            if (activeAttack != null)
            {
                StopCoroutine(activeAttack);
                activeAttack = null;
            }
            if (body != null)
            {
                body.linearVelocity = Vector3.zero;
                body.isKinematic = true;
            }
            CloseSwing();
            if (siege != null) siege.ReturnAll();

            // Congela a locomoção ao morrer — sem isto o clip Z_Walk continua no Animator.
            walkAnimOn = false;
            fasterAnimOn = false;
            if (animator != null)
            {
                animator.SetBool(walkBool, false);
                animator.SetBool(walkFasterBool, false);
            }

            TryTrigger(deathTrigger);
            OnDeath?.Invoke();
        }

        // ---------------------------------------------------------------
        // PLAYER (mesma resolução robusta dos outros inimigos)
        // ---------------------------------------------------------------

        private void ResolvePlayerThrottled()
        {
            if (Time.time < nextPlayerResolveTime) return;
            nextPlayerResolveTime = Time.time + 0.5f;

            // Referência obsoleta (player desativado) → limpar e re-resolver.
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

        private float FlatDistanceToPlayer()
        {
            return playerTarget != null
                ? ZakarCombatUtility.FlatDistance(transform.position, playerTarget.position)
                : Mathf.Infinity;
        }

        /// <summary>
        /// Locomoção no controller: Chasing corre (Walk + Walk_Faster a true — o clip
        /// Z_Walk_Faster_Velocity); todos os outros estados voltam ao Z_Idle.
        /// </summary>
        private void UpdateLocomotionAnimation()
        {
            if (animator == null) return;

            bool moving = state == ZakarState.Chasing;
            if (walkAnimOn != moving)
            {
                walkAnimOn = moving;
                animator.SetBool(walkBool, moving);
            }
            if (fasterAnimOn != moving)
            {
                fasterAnimOn = moving;
                animator.SetBool(walkFasterBool, moving);
            }
        }

        private void TryTrigger(string trigger)
        {
            if (animator == null || string.IsNullOrEmpty(trigger)) return;
            int hash = Animator.StringToHash(trigger);
            if (!animatorParameterHashes.Contains(hash)) return;
            animator.SetTrigger(hash);
        }
    }
}
