using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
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
        private KnockbackReceiver knockbackReceiver;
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

        [Header("=== engajamento (raio de deteção — Disengage Distance) ===")]
        [Tooltip("ON: o Zakar só entra em combate quando o Player entra neste raio. Uma vez ativado NUNCA desativa — fugir não resetta o combate (o raio inicial não é condição de fuga).")]
        [SerializeField] private bool useDisengageGate = true;
        [Tooltip("Raio (m) de deteção: o Player a entrar aqui ativa a perseguição permanente.")]
        [SerializeField, Min(1f)] private float disengageDistance = 15f;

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
        [Tooltip("LootDropper chamado na morte (vida/cura). Se vazio, é procurado em filhos; sem LootDropper não há drop.")]
        [SerializeField] private LootDropper lootDropper;

        [Header("XP")]
        [Tooltip("XP concedido diretamente ao Player quando o Zakar morre (sem loot de XP).")]
        [SerializeField, Min(0)] private int xpOnDeath = 100;

        private PlayerProgression _progressionCache;

        [Header("=== containers de hierarquia (VFX/SFX) ===")]
        [Tooltip("Pai de TODOS os VFX que o Zakar gera (dissolve de morte, sangue, círculos de invocação). Vazio = procura 'VFXEnemiesContainer' na cena. Mantém a Hierarquia limpa e os efeitos vivem até ao fim mesmo que o Zakar morra.")]
        [SerializeField] private Transform vfxEnemiesContainer;
        [Tooltip("Container do pool de SFX do Zakar. Vazio = procura 'SFXEnemiesContainer' na cena. Os sons passam a tocar de fontes pooled 3D na posição do boss. Fallback: AudioSource próprio do boss.")]
        [SerializeField] private Transform sfxEnemiesContainer;

        [Header("=== sons (padrão Satanon: SoundData + AudioSource 3D) ===")]
        [Tooltip("AudioSource do Zakar. Se vazio, é adicionado automaticamente (3D, playOnAwake off).")]
        [SerializeField] private AudioSource audioSource;
        [Tooltip("Impacto do golpe no CORPO do Zakar — tocado em cada TakeDamage.")]
        [SerializeField] private SoundData[] hitImpactSounds = new SoundData[0];
        [Tooltip("VOZ de dor do Zakar — tocada em cada TakeDamage, junto do impacto.")]
        [SerializeField] private SoundData[] hurtVoiceSounds = new SoundData[0];
        [Tooltip("VOZ do COMANDO aos capangas — tocada no momento em que ordena o ataque.")]
        [SerializeField] private SoundData[] commandVoiceSounds = new SoundData[0];
        [Tooltip("SOM do KICK — swoosh do pé no arranque do Kick de punição. (O SWOOSH da ESPADA vive agora na ZakarWeaponHitBox, na própria espada.)")]
        [SerializeField] private SoundData[] kickAttackSounds = new SoundData[0];
        [Tooltip("DASH ATTACK (TwinRush) — tocado no momento em que a investida arranca.")]
        [SerializeField] private SoundData[] twinRushSounds = new SoundData[0];
        [Tooltip("INVOCAR CLONES (CloneSiege) — tocado no gesto de cerco, antes dos clones surgirem.")]
        [SerializeField] private SoundData[] summonSounds = new SoundData[0];
        [Tooltip("RUGIDO do Enrage — tocado quando o Zakar enfurece (5 hits).")]
        [SerializeField] private SoundData[] enrageSounds = new SoundData[0];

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
        [SerializeField]
        private List<ZakarAttackSetup> attacks = new List<ZakarAttackSetup>
        {
            new ZakarAttackSetup { enabled = true,  triggerName = "Attack_01", cooldown = 2.5f, range = 3.2f },
            new ZakarAttackSetup { enabled = true,  triggerName = "Attack_02", cooldown = 2.5f, range = 3.2f },
            new ZakarAttackSetup { enabled = true,  triggerName = "Attack_03",  cooldown = 4f,   range = 3.6f },
            new ZakarAttackSetup { enabled = true,  triggerName = "Combo_02",  cooldown = 4f,   range = 3.6f },
            new ZakarAttackSetup { enabled = false, triggerName = "Combo_All", cooldown = 6f,   range = 3.6f },
        };
        [Tooltip("Alcance mínimo: mais perto do que isto não tenta golpe. Usado como DEFAULT; cada golpe pode ter o seu próprio minRange.")]
        [SerializeField, Min(0f)] private float attackMinRange = 0.9f;

        [Header("=== spacing (zonas de distância) ===")]
        [Tooltip("Limite (m) da ZONA CURTA: Player colada ao corpo. Aqui os swings horizontais NÃO conectam visualmente (a lâmina passa por cima dela) — só entram golpes com allowInCloseZone (overhead/varredura baixa/stomp) ou o Kick de punição.")]
        [SerializeField, Min(0.5f)] private float zoneCurtaMax = 2.2f;
        [Tooltip("Limite (m) da ZONA MÉDIA: a zona de ouro do duelo — meio e ponta da lâmina tocam a Player. Attack_01 e Combo_All vivem aqui. Acima disto é Zona Longa (só fechar/burrow, nunca swing fora de alcance).")]
        [SerializeField, Min(1f)] private float zoneMediaMax = 5f;
        [Tooltip("Segurança: encerra o ataque se o Animation Event AttackEnd não chegar.")]
        [SerializeField, Min(0.5f)] private float attackEndFallback = 3f;

        [Header("=== step forward — ataques e combos ===")]
        [Tooltip("Distância curta que o Zakar avança quando o Animation Event StepForward é disparado nos ataques normais, combos e Kick.")]
        [SerializeField, Min(0f)] private float swordStepDistance = 0.55f;
        [Tooltip("Duração do avanço frontal. O movimento é executado pela física e respeita colisões.")]
        [SerializeField, Min(0.01f)] private float swordStepDuration = 0.22f;

        // Direção dos ataques: antes e durante os ataques o corpo encara o Player com
        // o MESMO facing retro da locomoção (8/6/2 direções), ao turnSpeed do modo —
        // sem campo de velocidade extra (attackFaceSpeed removido).

        [Header("=== ataques fortes — telegraphs (passo 6) ===")]
        [Tooltip("ON: mostra telegraphs (linhas no chão) antes dos ataques fortes. Requer o ZakarTelegraphDirector com um indicadorPrefab.")]
        [SerializeField] private bool enableStrongAttacks = true;
        [Tooltip("ZakarTelegraphDirector (pool de indicadores). Se vazio, é procurado no mesmo GameObject.")]
        [SerializeField] private ZakarTelegraphDirector telegraphs;
        [Header("=== ataque forte: TwinRush (investida com espada) ===")]
        [Tooltip("ON: investida em linha reta com a espada aberta, sem indicador visual prévio.")]
        [SerializeField] private bool enableTwinRush = true;
        [Tooltip("Cooldown do TwinRush em segundos.")]
        [SerializeField, Min(0.1f)] private float twinRushCooldown = 8f;
        [Tooltip("Alcance mínimo para arrancar a investida.")]
        [SerializeField, Min(0.5f)] private float twinRushMinRange = 3.5f;
        [Tooltip("Alcance máximo para arrancar a investida. O Dash ajusta a duração para cobrir a distância, até ao limite definido abaixo.")]
        [SerializeField, Min(1f)] private float twinRushMaxRange = 18f;
        // (o comprimento da linha telegrafada = velocidade × duração da investida)
        [Tooltip("Velocidade da investida (m/s).")]
        [SerializeField, Min(1f)] private float twinRushSpeed = 24f;
        [Tooltip("Duração base da investida (s), usada para alvos próximos.")]
        [SerializeField, Min(0.1f)] private float twinRushDuration = 0.4f;
        [Tooltip("Duração máxima do Dash quando o Player está longe. A linha de telegraph e a velocidade são ajustadas para cobrir a distância.")]
        [SerializeField, Min(0.1f)] private float twinRushMaxDuration = 0.75f;
        [Tooltip("Nome do Trigger no Animator da investida (estado Z_Dash).")]
        [SerializeField] private string twinRushTriggerName = "TwinRush";

        [Header("=== ataque forte: CloneSiege (cerco de clones) ===")]
        [Tooltip("ON: cerco cíclico de clones ao redor do Player (cada clone olha TOTALMENTE para o Player, telegrafa e golpeia).")]
        [SerializeField] private bool enableCloneSiege = true;
        [Tooltip("ZakarCloneSiege (pool de clones). Se vazio, é procurado no mesmo GameObject.")]
        [SerializeField] private ZakarCloneSiege cloneSiege;
        [Tooltip("Cooldown entre cercos em segundos.")]
        [SerializeField, Min(1f)] private float siegeCooldown = 18f;
        [Tooltip("ON: o cerco de clones acontece UMA VEZA por encontro (fase final). OFF: repete por cooldown dentro da fase final.")] 
        [SerializeField] private bool cloneSiegeOncePerEncounter = true;
        // A disponibilidade do cerco passou a ser decidida pelas FASES (allowCloneSiege).
        [Tooltip("Nome do Trigger no Animator do gesto de cerco (estado Z_CloneSiege; usa o motion do Z_Command até teres clip próprio).")]
        [SerializeField] private string siegeTriggerName = "CloneSiege";

        [Header("=== CloneSiege — afundamento no chão (invocação nova) ===")]
        [Tooltip("ZakarSummonAnchor: objeto vazio que segue o Player e GRAVA a posição no momento da invocação. " +
                 "Os clones emergem do chão nos slots gerados a partir daqui. Vazio = criado automaticamente.")]
        [SerializeField] private ZakarSummonAnchor summonAnchor;
        [Tooltip("Duração (s) do lerp de afundamento no chão. O Zakar entra na terra enquanto o círculo cresce.")]
        [SerializeField, Min(0.1f)] private float siegeSinkDuration = 0.8f;
        [Tooltip("Profundidade (m) abaixo do chão durante o afundamento.")]
        [SerializeField, Min(0.1f)] private float siegeSinkDepth = 1.8f;
        [Tooltip("Duração (s) do regresso à superfície depois de o cerco acabar.")]
        [SerializeField, Min(0.1f)] private float siegeResurfaceDuration = 0.6f;
        [Tooltip("Prefab do CÍRCULO NEGRO de invocação: nasce nos pés do Zakar e cresce até ao diâmetro do círculo " +
                 "de clones (2 × ringRadius). Vazio = sem círculo (o afundamento mantém-se).")]
        [SerializeField] private GameObject summonCircleVfx;
        [Tooltip("Diâmetro do prefab do círculo com escala 1 — calibra o crescimento até ao tamanho final.")]
        [SerializeField, Min(0.01f)] private float summonCirclePrefabDiameter = 1f;
        [Tooltip("Tempo (s) de crescimento do círculo. O Zakar afunda dentro deste tempo e os clones " +
                 "emergem do chão quando a escala do círculo termina.")]
        [SerializeField, Min(0.1f)] private float summonCircleGrowTime = 1.1f;
        [Tooltip("Tempo (s) que o círculo leva a ENCOLHER até desaparecer no fim do cerco " +
                 "(de escala máxima para zero — nunca some instantaneamente).")]
        [SerializeField, Min(0.01f)] private float summonCircleShrinkTime = 0.4f;
        [Tooltip("Elevação (m) do círculo acima dos pés — evita z-fighting com o chão.")]
        [SerializeField, Min(0f)] private float summonCircleGroundOffset = 0.02f;

        [Header("=== reposicionamento subterrâneo (longe de mais / fora de câmara) ===")]
        [Tooltip("ON: quando está longe de mais do Player ou fora do enquadramento da câmara, o Zakar afunda-se com círculo mágico, viaja por baixo da terra e EMERGE à frente do Player (na direção do movimento ou do facing dele) — nunca um teleport pop.")]
        [SerializeField] private bool enableRepositioning = true;
        [Tooltip("Distância (m) do Player acima da qual o Zakar se re posiciona por baixo da terra.")]
        [SerializeField, Min(4f)] private float repositionDistance = 18f;
        [Tooltip("Cooldown (s) entre reposicionamentos — evita repetição.")]
        [SerializeField, Min(1f)] private float repositionCooldown = 12f;
        [Tooltip("Profundidade (m) de viagem por baixo do chão.")]
        [SerializeField, Min(0.5f)] private float repositionSinkDepth = 2f;
        [Tooltip("Velocidade (m/s) da viagem por baixo da terra.")]
        [SerializeField, Min(1f)] private float repositionTravelSpeed = 10f;
        [Tooltip("Distância (m) à frente do Player onde o Zakar emerge.")]
        [SerializeField, Min(1f)] private float repositionEmergeDistance = 4.5f;
        [Tooltip("Distância mínima (m) do Player — o Zakar nunca emerge em cima dele.")]
        [SerializeField, Min(0.5f)] private float repositionMinPlayerClearance = 2f;
        [Tooltip("Diâmetro (m) do círculo mágico de afundamento/emergência (usa o Summon Circle Vfx).")]
        [SerializeField, Min(0.5f)] private float repositionCircleDiameter = 2.5f;
        [Tooltip("Tempo (s) de crescimento do círculo na emergência.")]
        [SerializeField, Min(0.1f)] private float repositionCircleGrowTime = 0.5f;
        [Tooltip("Segundos (s) de build-up mágico sobre o ponto de emergência antes do Zakar subir.")]
        [SerializeField, Min(0f)] private float repositionEmergeChargeTime = 0.08f;
        [Tooltip("Duração rápida da descida subterrânea (s), exclusiva do reposicionamento.")]
        [SerializeField, Min(0.05f)] private float repositionSinkDuration = 0.22f;
        [Tooltip("Duração rápida da subida à superfície (s), exclusiva do reposicionamento.")]
        [SerializeField, Min(0.05f)] private float repositionResurfaceDuration = 0.28f;
        [Tooltip("ON: também se reposiciona quando está fora do enquadramento da câmara.")]
        [SerializeField] private bool enableCameraFramingCheck = true;
        [Tooltip("Margem (0..1) fora dos bordos do ecrã que conta como fora de câmara.")]
        [SerializeField, Range(0f, 0.5f)] private float cameraFrameMargin = 0.1f;
        [Tooltip("Camadas consideradas chão para assentar o Y da emergência.")]
        [SerializeField] private LayerMask repositionGroundMask = ~0;
        [Tooltip("Camadas que bloqueiam o ponto de emergência (obstáculos).")]
        [SerializeField] private LayerMask repositionObstacleMask = ~0;

        [Header("=== enrage (Combo_All) + Kick de punição ===")]
        [Tooltip("ON: o Zakar ENFURECE depois de receber 'Hits To Enrage' golpes válidos do Player (com anti-duplicação de hitbox). Enquanto não estiver enfurecido, o Combo_All fica BLOQUEADO.")]
        [SerializeField] private bool enableEnrage = true;
        [Tooltip("Golpes válidos do Player necessários para ativar o Enrage.")]
        [SerializeField, Min(1f)] private int hitsToEnrage = 5;
        [Tooltip("Janela (s) em que múltiplos callbacks da mesma hitbox contam como UM golpe (anti-duplicação).")]
        [SerializeField, Min(0f)] private float enrageHitDebounce = 0.3f;
        [Tooltip("ON: uma COMBO concluída do Player (cadeia de combos completa) também conta para o Enrage.")]
        [SerializeField] private bool countCompletedComboAsHits = true;
        [Tooltip("Quantos golpes uma combo concluída do Player vale para o Enrage.")]
        [SerializeField, Min(0f)] private int comboCompletionHits = 2;
        [Tooltip("Multiplicador de dano da hitbox da espada durante o Combo_All (o dano base fica na EnemyWeaponHitbox).")]
        [SerializeField, Min(0.1f)] private float comboAllDamageMultiplier = 2.5f;
        [Tooltip("Multiplicador de cooldowns quando enfurecido (menor = mais agressivo).")]
        [SerializeField, Min(0.2f)] private float enrageCooldownMultiplier = 0.85f;
        [Tooltip("Trigger do Animator do gesto de Enrage (opcional; vazio = sem gesto).")] 
        [SerializeField] private string enrageTriggerName = "";
        [Tooltip("ON: Kick de punição quando o Player pressiona a curta distância depois de vários golpes.")]
        [SerializeField] private bool enableKickCounter = true;
        [Tooltip("Nome do Trigger no Animator do Kick (estado + eventos KickEnable/KickDisable já existem).")] 
        [SerializeField] private string kickTriggerName = "Kick";
        [Tooltip("Alcance (m) do Kick — só dispara com o Player MUITO perto.")]
        [SerializeField, Min(0.5f)] private float kickRange = 2.4f;
        [Tooltip("Cooldown (s) do Kick.")]
        [SerializeField, Min(0.5f)] private float kickCooldown = 6f;
        [Tooltip("Golpes do Player dentro da janela que ativam o Kick (pressão acumulada).")]
        [SerializeField, Min(1f)] private int kickPressureHits = 3;
        [Tooltip("Janela (s) em que os golpes do Player contam como pressão.")]
        [SerializeField, Min(0.5f)] private float kickPressureWindow = 5f;
        [Tooltip("Multiplicador de dano da hitbox do pé durante o Kick.")]
        [SerializeField, Min(0.1f)] private float kickDamageMultiplier = 1.5f;

        [Header("=== fases do boss (escalada de dificuldade) ===")]
        [Tooltip("Fases por fração de vida. Fase 1 = início; cada fase seguinte entra quando a vida desce abaixo de 'Enter Below Health'. " +
                 "Cada fase define cooldowns, velocidade, ritmo entre ataques e que ataques fortes estão disponíveis.")]
        [SerializeField]
        private List<ZakarPhaseSetup> phases = new List<ZakarPhaseSetup>
        {
            new ZakarPhaseSetup { enterBelowHealth = 1.00f, cooldownMultiplier = 1.00f, speedMultiplier = 1.00f, attackGap = 1.3f, allowTwinRush = false, allowCloneSiege = false },
            new ZakarPhaseSetup { enterBelowHealth = 0.66f, cooldownMultiplier = 0.85f, speedMultiplier = 1.10f, attackGap = 0.9f, allowTwinRush = true,  allowCloneSiege = false },
            new ZakarPhaseSetup { enterBelowHealth = 0.33f, cooldownMultiplier = 0.70f, speedMultiplier = 1.20f, attackGap = 0.6f, allowTwinRush = true,  allowCloneSiege = true  },
        };
        [Tooltip("Duração da transição de fase (s): o boss pára, ruge (gesto + voz + shake) e fica INVULNERÁVEL. Nunca interrompe um golpe a meio — espera o fim do ataque.")]
        [SerializeField, Min(0f)] private float phaseTransitionDuration = 1.8f;
        [Tooltip("Trigger do Animator do rugido de fase. Vazio = usa o Trigger do comando (Command).")]
        [SerializeField] private string phaseTransitionTriggerName = "";
        [Tooltip("Impulso de câmara no rugido de fase.")]
        [SerializeField, Min(0f)] private float phaseTransitionShake = 1.5f;

        [Header("=== ritmo de combate (recuperação / punição) ===")]
        [Tooltip("Mesmo padrão dos bosses clássicos: o boss recebe dano durante os ataques (com hyper-armor, sem flinch). " +
                 "ON = comportamento antigo (invulnerável enquanto ataca).")]
        [SerializeField] private bool invulnerableWhileAttacking = false;
        [Tooltip("Recuperação (parado, virado para o Player) depois de um golpe normal.")]
        [SerializeField, Min(0f)] private float normalAttackRecovery = 0.4f;
        [Tooltip("Recuperação depois do TwinRush — janela de PUNIÇÃO (dano aumentado).")]
        [SerializeField, Min(0f)] private float twinRushRecovery = 1.3f;
        [Tooltip("Recuperação depois do CloneSiege — janela de PUNIÇÃO longa (o boss está exausto).")]
        [SerializeField, Min(0f)] private float siegeRecovery = 2.2f;
        [Tooltip("Recuperação quando o ataque é quebrado por um Clash de espadas — janela de PUNIÇÃO.")]
        [SerializeField, Min(0f)] private float clashRecovery = 1.2f;
        [Tooltip("Multiplicador de dano que o boss sofre durante uma janela de punição.")]
        [SerializeField, Min(1f)] private float punishDamageMultiplier = 1.5f;
        [Tooltip("Máximo de vezes seguidas que o MESMO golpe normal pode ser escolhido (anti-repetição).")]
        [SerializeField, Range(1, 4)] private int maxConsecutiveRepeats = 1;

        [Header("=== poise / stagger (sem stun-lock) ===")]
        [Tooltip("Poise máximo como fração da vida máxima. Um valor maior torna o boss mais resistente a stagger.")]
        [SerializeField, Range(0.01f, 0.5f)] private float poiseFractionOfHealth = 0.1f;
        [Tooltip("Multiplicador do dano recebido aplicado ao poise. Mantém os golpes e combos do Player a causar dano de vida, mas reduz o recuo/stagger de um boss pesado.")]
        [SerializeField, Range(0.05f, 1f)] private float playerHitPoiseMultiplier = 0.25f;
        [Tooltip("Segundos sem levar dano até o poise começar a recuperar.")]
        [SerializeField, Min(0f)] private float poiseRegenDelay = 2.5f;
        [Tooltip("Tempo (s) para recuperar o poise todo depois do delay.")]
        [SerializeField, Min(0.1f)] private float poiseFullRegenTime = 4f;
        [Tooltip("Duração do stagger quando o poise parte: o boss pára e fica em janela de punição.")]
        [SerializeField, Min(0.1f)] private float staggerDuration = 0.9f;
        [Tooltip("Imunidade a novo stagger depois de um (evita stun-lock).")]
        [SerializeField, Min(0f)] private float staggerImmunityTime = 5f;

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
        // Hyper-armor explícita do Kick: protege a animação mesmo se outro callback alterar attacking.
        private int currentAttackIndex = -1;
        // Step Forward é iniciado por Animation Event apenas nos golpes normais de espada.
        // Nunca partilha o canal de movimento do TwinRush/DashAttack.
        private bool swordStepActive;
        private Vector3 swordStepDirection;
        private float swordStepEndTime;
        // Afundamento (burrow): Zakar entra na terra na invocação dos clones.
        private bool burrowed;
        private Vector3 siegeBurrowOrigin;
        private Collider[] burrowColliders;
        private Renderer[] burrowRenderers;
        private bool[] burrowRendererEnabled;
        private ShadowCastingMode[] burrowShadowModes;
        private GameObject summonCircleInstance;
        private float attackEndTime;
        private float[] attackLastUseTime = new float[0];

        // Ataques fortes (passo 6): telegraph + TwinRush + CloneSiege.
        private Coroutine telegraphRoutine;
        private Coroutine siegeRoutine;
        private Coroutine repositionRoutine;
        private bool dashActive;
        private Vector3 dashAim;
        private float dashEndTime;
        private float nextDashGhostTime;
        private float twinRushLastUse = -999f;
        private float lastSiegeTime = -999f;
        private bool siegePlayerFrozen; // guard: o Zakar é o dono do bloqueio do Player durante a invocação do cerco
        private bool deathVfxPlayed;
        private int[] attackHashes = new int[0];
        private int twinRushHash;
        private int siegeHash;

        // Engajamento / reposicionamento / enrage / kick.
        private bool combatActivated;
        private bool repositioning;
        private bool cloneSiegePerformed;
        private float lastRepositionTime = -999f;
        private bool isEnraged;
        private int playerHitsOnZakar;
        private float lastCountedHitTime;
        private readonly List<float> recentHitTimes = new List<float>();
        private float kickLastUseTime = -999f;
        private bool kickAttackActive;
        private int kickTriggerHash;
        private int enrageTriggerHash;
        private int comboAllIndex = -1;
        private PlayerCombat playerCombat;

        // Fases / ritmo / poise.
        private int currentPhase;                 // índice 0-based
        private int pendingPhase;
        private float phaseTransitionUntil;
        private float recoveryUntil;
        private float punishUntil;
        private float staggerUntil;
        private float staggerImmuneUntil;
        private float nextActionTime;
        private float poise;
        private float maxPoise;
        private float poiseRegenAt;
        private int lastNormalAttackIndex = -1;
        private int lastNormalRepeatCount;
        private int[] readyBuffer = new int[0];
        private static readonly ZakarPhaseSetup FallbackPhase = new ZakarPhaseSetup();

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
            if (knockbackReceiver == null) knockbackReceiver = GetComponent<KnockbackReceiver>();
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
                kickTriggerHash = Animator.StringToHash(kickTriggerName);
                enrageTriggerHash = string.IsNullOrEmpty(enrageTriggerName)
                    ? -1
                    : Animator.StringToHash(enrageTriggerName);

                // Índice do Combo_All na lista (para o gate de Enrage e o multiplicador de dano).
                for (int i = 0; i < attacks.Count; i++)
                {
                    if (attacks[i] != null && attacks[i].triggerName == "Combo_All")
                    {
                        comboAllIndex = i;
                        break;
                    }
                }
            }

            attackRelay = GetComponent<ZakarAnimationEventRelay>();
            if (attackRelay == null) attackRelay = GetComponentInChildren<ZakarAnimationEventRelay>();

            if (heavyAttack == null) heavyAttack = GetComponent<EnemyHeavyAttack>();
            if (heavyAttack != null)
            {
                heavyAttack.AddHeavyAttackName("DashAttack");
                heavyAttack.AddHeavyAttackName(kickTriggerName); // Kick = golpe pesado: knockdown + knockback do Player
            }

            if (telegraphs == null) telegraphs = GetComponent<ZakarTelegraphDirector>();
            if (cloneSiege == null) cloneSiege = GetComponent<ZakarCloneSiege>();

            EnsureSummonAnchor();

            if (impulseSource == null) impulseSource = GetComponent<CinemachineImpulseSource>();

            currentHealth = maxHealth;
            maxPoise = Mathf.Max(1f, maxHealth * poiseFractionOfHealth);
            poise = maxPoise;
            readyBuffer = new int[attacks != null ? attacks.Count : 0];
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

        // ---------------------------------------------------------------
        // CONTAINERS DE HIERARQUIA (VFXEnemiesContainer / SFXEnemiesContainer)
        // Todo o VFX/SFX que o Zakar gera é depositado nos containers que já
        // existem na Hierarquia — a cena fica limpa e nenhum efeito morre com
        // o boss (o Dissolve/som da morte sobrevivem à destruição dele).
        // ---------------------------------------------------------------

        private void EnsureVfxEnemiesContainer()
        {
            if (vfxEnemiesContainer != null) return;
            GameObject found = GameObject.Find("VFXEnemiesContainer");
            if (found != null) vfxEnemiesContainer = found.transform;
        }

        private SFXPool EnsureSfxEnemiesPool()
        {
            if (sfxEnemiesContainer == null)
            {
                GameObject found = GameObject.Find("SFXEnemiesContainer");
                if (found != null) sfxEnemiesContainer = found.transform;
            }
            if (sfxEnemiesContainer == null) return null;
            return SFXPool.GetOrCreate(sfxEnemiesContainer);
        }

        /// <summary>Instancia um VFX do Zakar e deposita-o no VFXEnemiesContainer.
        /// worldPositionStays=true: preserva posição/rotação/escala mundiais do spawn.</summary>
        private GameObject SpawnZakarVfx(GameObject prefab, Vector3 position, Quaternion rotation)
        {
            if (prefab == null) return null;

            GameObject instance = Instantiate(prefab, position, rotation);
            EnsureVfxEnemiesContainer();
            if (vfxEnemiesContainer != null)
                instance.transform.SetParent(vfxEnemiesContainer, true);
            return instance;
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

            RegeneratePoise(Time.fixedDeltaTime);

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

            // Fallback do fim de ataque corre MESMO durante o stun do knockback:
            // sem isto, uma sequência de hits do Player (stuns encadeados de ~0.25s)
            // saltava sempre o branch 'attacking' e o EndAttack nunca corria — janela
            // de dano aberta com o boss parado, sem executar ataques.
            if (attacking && !dashActive && Time.time >= attackEndTime)
                EndAttack();

            // O KnockbackReceiver controla a velocidade durante o recuo. Sem esta guarda,
            // o controlador sobrescreve o impulso com StopMotion/ApplyMotion no mesmo FixedUpdate.
            // A investida mantém prioridade absoluta e não pode ser interrompida por hits do Player.
            if (!dashActive && knockbackReceiver != null && knockbackReceiver.IsStunned)
            {
                CancelSwordStepForward();
                isWalking = false;
                UpdateWalkAnimation(false);
                UpdateVelocityParameter();
                return;
            }

            // Ataque em curso: termina por evento AttackEnd, pelo fallback de
            // segurança ou pelo fim da investida/cerco. O corpo SEMPRE encara o
            // Player (360°) — os ataques ficam direcionados ao alvo.
            if (attacking)
            {
                isWalking = false;
                UpdateWalkAnimation(isWalking);

                if (dashActive)
                {
                    // DashAttack tem prioridade absoluta: cancela qualquer avanço normal.
                    CancelSwordStepForward();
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
                else if (swordStepActive)
                {
                    ApplySwordStepForwardMotion();
                    FacePlayer();
                }
                else
                {
                    // Ataque normal sem Step Forward / cerco: corpo parado e virado ao Player.
                    StopMotion();
                    FacePlayer();
                }

                UpdateVelocityParameter();
                if (Time.time >= attackEndTime) EndAttack();
                return;
            }

            // GATE DE ENGAJAMENTO: só persegue/ataca depois de o Player entrar no raio
            // de deteção. Uma vez ativado NUNCA desativa — o raio inicial não é condição de fuga.
            if (useDisengageGate && !combatActivated)
            {
                if (ZakarCombatUtility.FlatDistance(transform.position, playerTarget.position) <= disengageDistance)
                    combatActivated = true;
                else
                {
                    StopMotion();
                    isWalking = false;
                    UpdateWalkAnimation(false);
                    FacePlayer();
                    UpdateVelocityParameter();
                    return;
                }
            }

            // Transição de fase: só começa com o boss livre (nunca corta um golpe a meio).
            if (pendingPhase > currentPhase) BeginPhaseTransition();

            // Transição / stagger / recuperação: parado, virado para o Player, sem novo ataque.
            float nowHold = Time.time;
            if (nowHold < phaseTransitionUntil || nowHold < staggerUntil || nowHold < recoveryUntil)
            {
                motionEngaged = false;
                moveStartTimer = 0f;
                moveStopTimer = 0f;
                StopMotion();
                isWalking = false;
                UpdateWalkAnimation(false);
                FacePlayer();
                UpdateVelocityParameter();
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

                float speed = (distance > fasterDistance ? walkFasterSpeed : walkSpeed) * CurrentPhaseSetup.speedMultiplier;
                ApplyMotion(smoothedDir, speed);
                isWalking = true;
            }
            else
            {
                StopMotion();
                isWalking = false;
            }

            FacePlayer();

            // Prioridade 1: REPOSICIONAMENTO — longe de mais ou fora de câmara.
            if (!attacking && TryStartRepositioning(distance)) return;

            // Prioridade 2: KICK de punição — pressão de curta distância.
            if (TryStartKick(distance)) return;

            // Prioridade 3/4: golpes normais (Attack_01...; Combo_All só enfurecido) e fortes.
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

            // Combo do Player: uma cadeia concluída também conta para o Enrage.
            if (playerCombat == null && playerBrain != null)
            {
                playerCombat = playerBrain.GetCombatState();
                if (playerCombat != null) playerCombat.ComboChainFinished += HandleComboChainFinished;
            }
        }

        private void OnDisable()
        {
            // Limpeza idempotente: desativar o boss durante um ataque, burrow ou
            // CloneSiege nunca pode deixar hitboxes abertas, clones ativos ou o corpo enterrado.
            if (playerCombat != null)
            {
                playerCombat.ComboChainFinished -= HandleComboChainFinished;
                playerCombat = null;
            }

            StopAllCoroutines();
            telegraphRoutine = null;
            siegeRoutine = null;
            repositionRoutine = null;

            if (cloneSiege != null) cloneSiege.ReturnAll();
            SetSiegePlayerFrozen(false); // rede extra: desativar o boss liberta o Player
            AbortBurrow();
            if (summonAnchor != null) summonAnchor.Release();
            DestroySummonCircle();

            if (attackRelay != null) attackRelay.ForceCloseAll();
            if (heavyAttack != null) heavyAttack.ClearAttackName();

            if (body != null && !body.isKinematic)
                body.linearVelocity = Vector3.zero;

            attacking = false;
            dashActive = false;
            repositioning = false;
            isWalking = false;
            UpdateWalkAnimation(false);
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

        /// <summary>O Player pode empurrar o Zakar apenas fora da investida e de estados subterrâneos.</summary>
        public bool CanReceivePlayerKnockback => !isDead && !dashActive && !burrowed;

        /// <summary>Recebe dano do EnemyWeaponHitbox (e de futuras fontes).
        /// Atingido → Trigger Hurt; vida a zero → Trigger Death + fade da barra.
        /// O knockback é ignorado: é um Boss.</summary>
        public void TakeDamage(float amount, float knockbackDistance = -1f)
        {
            if (isDead || amount <= 0f) return;

            float now = Time.time;

            // Invulnerável só na transição de fase (e, opcionalmente, a atacar — modo antigo).
            if (now < phaseTransitionUntil) return;
            if (invulnerableWhileAttacking && attacking) return;

            // Janela de punição (depois de golpes fortes / stagger / clash): dano aumentado.
            if (now < punishUntil) amount *= punishDamageMultiplier;

            currentHealth = Mathf.Max(0f, currentHealth - amount);
            OnHealthChanged?.Invoke(currentHealth, maxHealth);
            PlayHitSounds();
            PlayBloodHitVFX();

            // Não aplicar impulso de câmara em cada hit enquanto o Zakar executa
            // um ataque. O hit continua a causar dano, mas não interrompe visualmente
            // a leitura/execução do Kick ou de outro golpe.
            if (!attacking && !kickAttackActive)
                GenerateImpulse();

            // Golpe válido do Player recebido: alimenta o Enrage e a pressão do Kick
            // (com anti-duplicação: múltiplos callbacks da mesma hitbox = UM golpe).
            RegisterPlayerHit(now);

            if (currentHealth <= 0f)
            {
                Die();
                return;
            }

            EvaluatePhase();

            // Hyper-armor: durante qualquer ataque, e explicitamente durante o Kick,
            // o dano entra mas não há flinch nem perda de poise.
            if (attacking || kickAttackActive) return;
            ApplyPoiseDamage(amount * playerHitPoiseMultiplier, now);
        }

        // ---------------------------------------------------------------
        // FASES / POISE / RECUPERAÇÃO (ritmo de boss)
        // ---------------------------------------------------------------

        public event Action<int> OnPhaseChanged;

        /// <summary>Fase atual (1-based).</summary>
        public int CurrentPhaseNumber => currentPhase + 1;
        /// <summary>true durante recuperação/stagger de golpe forte (dano aumentado).</summary>
        public bool IsInPunishWindow => Time.time < punishUntil;

        private ZakarPhaseSetup CurrentPhaseSetup
        {
            get
            {
                if (phases == null || phases.Count == 0) return FallbackPhase;
                ZakarPhaseSetup cfg = phases[Mathf.Clamp(currentPhase, 0, phases.Count - 1)];
                return cfg ?? FallbackPhase;
            }
        }

        /// <summary>Marca a fase mais alta cuja fração de vida já foi atingida.</summary>
        private void EvaluatePhase()
        {
            if (phases == null || phases.Count < 2) return;

            float fraction = maxHealth > 0f ? currentHealth / maxHealth : 0f;
            int reached = currentPhase;
            for (int i = currentPhase + 1; i < phases.Count; i++)
            {
                if (phases[i] != null && fraction <= phases[i].enterBelowHealth) reached = i;
            }
            if (reached > pendingPhase) pendingPhase = reached;
        }

        private void BeginPhaseTransition()
        {
            currentPhase = pendingPhase;
            float now = Time.time;
            phaseTransitionUntil = now + phaseTransitionDuration;
            recoveryUntil = 0f;
            staggerUntil = 0f;
            punishUntil = 0f;
            poise = maxPoise;
            nextActionTime = phaseTransitionUntil + CurrentPhaseSetup.attackGap;

            StopMotion();
            isWalking = false;
            UpdateWalkAnimation(false);

            int hash = string.IsNullOrEmpty(phaseTransitionTriggerName)
                ? commandTriggerHash
                : Animator.StringToHash(phaseTransitionTriggerName);
            SetAnimatorTrigger(hash);
            PlayRandomSound(commandVoiceSounds);
            GenerateImpulse(phaseTransitionShake);

            OnPhaseChanged?.Invoke(currentPhase + 1);
        }

        private void ApplyPoiseDamage(float amount, float now)
        {
            if (now < staggerUntil || (now < recoveryUntil && now < punishUntil)) return;

            poise -= amount;
            poiseRegenAt = now + poiseRegenDelay;

            if (poise > 0f || now < staggerImmuneUntil) return;

            // Poise partido: stagger curto + janela de punição, depois imunidade (anti stun-lock).
            poise = maxPoise;
            staggerUntil = now + staggerDuration;
            staggerImmuneUntil = staggerUntil + staggerImmunityTime;
            punishUntil = Mathf.Max(punishUntil, staggerUntil);
            nextActionTime = Mathf.Max(nextActionTime, staggerUntil + CurrentPhaseSetup.attackGap);

            motionEngaged = false;
            moveStartTimer = 0f;
            moveStopTimer = 0f;
            StopMotion();
            SetAnimatorTrigger(hurtTriggerHash);
        }

        private void RegeneratePoise(float dt)
        {
            if (poise >= maxPoise || Time.time < poiseRegenAt) return;
            poise = Mathf.Min(maxPoise, poise + maxPoise / poiseFullRegenTime * dt);
        }

        /// <summary>Boss exausto depois de um golpe: fica parado e, se 'punish', leva dano extra.
        /// O próximo ataque só pode começar depois da recuperação + o intervalo da fase.</summary>
        private void BeginRecovery(float duration, bool punish)
        {
            if (isDead) return;
            float now = Time.time;
            recoveryUntil = Mathf.Max(recoveryUntil, now + duration);
            if (punish) punishUntil = Mathf.Max(punishUntil, now + duration);
            nextActionTime = Mathf.Max(nextActionTime, recoveryUntil + CurrentPhaseSetup.attackGap);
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

            GameObject vfxInstance = SpawnZakarVfx(vfxDied, spawnPosition, spawnRotation);
            if (vfxInstance == null) return;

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

            GameObject vfxInstance = SpawnZakarVfx(bloodHitVfx, spawnPosition, spawnRotation);
            if (vfxInstance == null) return;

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
            // XP direto por abate (sem loot) — uma única vez na morte.
            AwardKillXp();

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

        // XP direto por abate (sem orbe/Loot): resolve o PlayerProgression com fallback
        // seguro (pai → cena) e soma o XP. Chamado uma única vez na morte.
        private void AwardKillXp()
        {
            if (xpOnDeath <= 0) return;

            if (_progressionCache == null)
                _progressionCache = GetComponentInParent<PlayerProgression>()
                    ?? FindFirstObjectByType<PlayerProgression>(FindObjectsInactive.Include);

            if (_progressionCache != null)
                _progressionCache.AddXp(xpOnDeath);
            else
                Debug.LogWarning($"{name}: PlayerProgression não encontrado — XP do abate não aplicado.", this);
        }

        private void SetAnimatorTrigger(int triggerHash)
        {
            if (animator == null || !animatorParameterHashes.Contains(triggerHash)) return;
            animator.SetTrigger(triggerHash);
        }

        // ---------------------------------------------------------------
        // ATAQUES (passo 4): Attack_01 / Combo_All (espada) e Kick (esfera)
        // ---------------------------------------------------------------

        /// <summary>Zona de spacing atual (design de combate): Curta = Player colada
        /// (só Kick/golpes allowInCloseZone); Média = duelo de espada; Longa = fechar.
        /// Distância em plano XZ, igual à usada pelo seletor de ataques.</summary>
        private ZakarSpacingZone GetSpacingZone(float distance)
        {
            if (distance <= zoneCurtaMax) return ZakarSpacingZone.Curta;
            if (distance <= zoneMediaMax) return ZakarSpacingZone.Media;
            return ZakarSpacingZone.Longa;
        }

        /// <summary>Escolhe um ataque pronto (no alcance e fora de cooldown) e dispara-o.
        /// As janelas de dano abrem/fecham por Animation Events no ZakarAnimationEventRelay.</summary>
        private void TryStartAttack(float distance)
        {
            if (!enableAttacks || isDead || attacking) return;
            if (attacks == null || attacks.Count == 0) return;

            float now = Time.time;
            if (now < nextActionTime) return;

            ZakarPhaseSetup phase = CurrentPhaseSetup;
            int phaseNumber = currentPhase + 1;
            float cooldownScale = phase.cooldownMultiplier * (isEnraged ? enrageCooldownMultiplier : 1f);
            if (readyBuffer.Length < attacks.Count) readyBuffer = new int[attacks.Count];

            // Zona de spacing atual: na Zona Curta só entram golpes com allowInCloseZone
            // (golpes verticais/ataques de corpo que conectam com a Player colada) — os
            // swings horizontais ao nível do peito passam por cima dela e ficam injustos.
            ZakarSpacingZone zone = GetSpacingZone(distance);

            int n = 0;
            for (int i = 0; i < attacks.Count; i++)
            {
                ZakarAttackSetup a = attacks[i];
                if (a == null || !a.enabled) continue;
                if (a.minPhase > phaseNumber) continue;
                // Combo_All: SÓ disponível no estado Enraged (ver §3B do design).
                if (i == comboAllIndex && enableEnrage && !isEnraged) continue;
                // Alcance: cada golpe tem o seu minRange próprio; -1 usa o global attackMinRange.
                float minRange = a.minRange >= 0f ? a.minRange : attackMinRange;
                if (distance < minRange || distance > a.range) continue;
                // Zona Curta: proibido swing normal — só golpes feitos para conectar colada.
                if (zone == ZakarSpacingZone.Curta && !a.allowInCloseZone) continue;
                if (now < attackLastUseTime[i] + a.cooldown * cooldownScale) continue;
                readyBuffer[n++] = i;
            }
            if (n == 0) return;

            // Anti-repetição: se o último golpe já foi repetido o máximo, tira-o das opções
            // (a menos que seja o único disponível).
            if (n > 1 && lastNormalAttackIndex >= 0 && lastNormalRepeatCount >= maxConsecutiveRepeats)
            {
                for (int i = 0; i < n; i++)
                {
                    if (readyBuffer[i] != lastNormalAttackIndex) continue;
                    readyBuffer[i] = readyBuffer[n - 1];
                    n--;
                    break;
                }
            }

            // Escolha por peso.
            float total = 0f;
            for (int i = 0; i < n; i++) total += Mathf.Max(0.01f, attacks[readyBuffer[i]].weight);
            float roll = UnityEngine.Random.value * total;
            int pick = readyBuffer[n - 1];
            for (int i = 0; i < n; i++)
            {
                roll -= Mathf.Max(0.01f, attacks[readyBuffer[i]].weight);
                if (roll <= 0f) { pick = readyBuffer[i]; break; }
            }

            if (pick == lastNormalAttackIndex) lastNormalRepeatCount++;
            else { lastNormalAttackIndex = pick; lastNormalRepeatCount = 1; }

            attacking = true;
            attackEndTime = now + attackEndFallback;
            currentAttackIndex = pick;
            CancelSwordStepForward();

            StopMotion();
            isWalking = false;
            FacePlayer(); // golpe nasce já virado para o Player (facing retro, turnSpeed)
            // Dano por golpe: o Combo_All (enfurecido) bate muito mais forte — o dano base
            // fica na EnemyWeaponHitbox da espada; aqui aplica-se só o multiplicador.
            // Publica o nome do golpe antes de abrir a hitbox: permite distinguir
            // ataques simples (sem recuo) de combos (recuo forte).
            if (heavyAttack != null) heavyAttack.SetAttackName(attacks[pick].triggerName);
            if (attackRelay != null)
                attackRelay.SetSwordDamageMultiplier(pick == comboAllIndex ? comboAllDamageMultiplier : 1f);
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
            if (now < nextActionTime) return;

            ZakarPhaseSetup phase = CurrentPhaseSetup;
            float cooldownScale = phase.cooldownMultiplier * (isEnraged ? enrageCooldownMultiplier : 1f);

            // CloneSiege: disponível na fase final; por omissão UMA VEZA por encontro.
            if (enableCloneSiege && phase.allowCloneSiege && cloneSiege != null &&
                !(cloneSiegeOncePerEncounter && cloneSiegePerformed) &&
                now >= lastSiegeTime + siegeCooldown * cooldownScale)
            {
                cloneSiegePerformed = true;
                BeginSiege(now);
                return;
            }

            if (!enableTwinRush || !phase.allowTwinRush) return;
            bool rushReady = distance >= twinRushMinRange && distance <= twinRushMaxRange &&
                             now >= twinRushLastUse + twinRushCooldown * cooldownScale;
            if (!rushReady) return;

            twinRushLastUse = now;
            attacking = true;
            float dashDuration = CalculateTwinRushDuration(distance);
            attackEndTime = now + dashDuration + 1.5f;
            telegraphRoutine = StartCoroutine(TwinRushRoutine(dashDuration));
        }

        private float CalculateTwinRushDuration(float distance)
        {
            float speed = Mathf.Max(1f, twinRushSpeed);
            float requiredDuration = Mathf.Max(0f, distance) / speed;
            return Mathf.Clamp(requiredDuration, twinRushDuration, Mathf.Max(twinRushDuration, twinRushMaxDuration));
        }

        /// <summary>Trigger TwinRush → investida direta com a espada aberta, sem indicador prévio.</summary>
        private IEnumerator TwinRushRoutine(float dashDuration)
        {
            Vector3 origin = transform.position;
            Vector3 aim = ZakarCombatUtility.Flat(playerTarget.position - origin);
            if (aim.sqrMagnitude < 0.01f) aim = ZakarCombatUtility.Flat(transform.forward);
            dashAim = aim.normalized;

            // TwinRush sem indicador visual nem pausa de telegraph:
            // o Zakar arranca diretamente para o Dash.
            if (isDead) yield break;

            SetAnimatorTrigger(twinRushHash);

            CancelSwordStepForward(); // o TwinRush nunca herda nem acumula o Step Forward
            dashActive = true;
            if (heavyAttack != null) heavyAttack.SetAttackName("DashAttack");
            dashEndTime = Time.time + dashDuration;
            nextDashGhostTime = 0f; // o primeiro ghost spawna já no próximo passo de física
            PlayRandomSound(twinRushSounds); // som do dash attack
            if (attackRelay != null) attackRelay.HitEnable(); // espada aberta durante a investida

            while (Time.time < dashEndTime && !isDead)
                yield return null;

            dashActive = false;
            if (attackRelay != null) attackRelay.HitDisable();
            BeginRecovery(twinRushRecovery, true); // exausto depois da investida: punição
            EndAttack();
        }

        /// <summary>
        /// Bloqueia/liberta o movimento do Player durante a INVOCAÇÃO do cerco.
        /// Usa a trava owner-scoped do PlayerBrain: o Zakar é o dono do bloqueio e o
        /// PlayerBrain liberta-o sozinho se o boss for desativado/destruído a meio.
        /// </summary>
        private void SetSiegePlayerFrozen(bool frozen)
        {
            if (frozen == siegePlayerFrozen) return;

            PlayerBrain brain = playerBrain;
            if (brain == null && playerTarget != null)
                brain = playerTarget.GetComponentInParent<PlayerBrain>();
            if (brain == null)
                brain = FindAnyObjectByType<PlayerBrain>();

            // Sem PlayerBrain não há a quem bloquear: mantém o guard em false para o
            // fail-safe do EndAttack nunca tentar libertar um bloqueio inexistente.
            if (brain == null) return;

            if (playerBrain == null) playerBrain = brain;
            siegePlayerFrozen = frozen;
            brain.SetMovementFrozen(frozen, this);
        }

        /// <summary>Callback do ZakarCloneSiege: os clones estão em posição — fim da invocação.</summary>
        private void ReleaseSiegePlayerFreeze()
        {
            SetSiegePlayerFrozen(false);
        }

        /// <summary>
        /// Sequência nova do cerco (sem recuo): o Zakar encara o Player, o CÍRCULO NEGRO
        /// nasce nos pés dele e cresce até ao tamanho do círculo de clones; DURANTE o
        /// crescimento ele afunda-se no chão em lerp; quando a escala do círculo termina,
        /// os clones EMERGEM do chão nos slots gravados pela âncora. O Zakar ressurge
        /// quando o cerco acaba (janela de punição).
        /// </summary>
        private void BeginSiege(float now)
        {
            lastSiegeTime = now;
            attacking = true;
            attackEndTime = now + 60f; // segurança; o fim real é o fim do cerco
            StopMotion();
            isWalking = false;
            UpdateWalkAnimation(false);

            // BLOQUEIO DO PLAYER NA INVOCAÇÃO: do gesto de invocação até os clones
            // estarem em posição, o Player não pode mover-se. Assim que os clones
            // começam as investidas, ele volta a ter controlo (cada investida volta a
            // bloqueá-lo por sua conta, owner-scoped, dentro do ZakarCloneSiege).
            // A âncora grava a posição do Player NESTE instante: é o centro imutável
            // dos slots — o círculo nunca mais se desloca nem se distorce.
            if (summonAnchor != null)
            {
                summonAnchor.Freeze();
            }
            SetSiegePlayerFrozen(true);

            // Gesto + som de invocação ainda à superfície.
            SetAnimatorTrigger(siegeHash);
            PlayRandomSound(summonSounds);

            siegeRoutine = StartCoroutine(SiegeRoutine());
        }

        private IEnumerator SiegeRoutine()
        {
            // Encara o Player com facing DIRECTO (sem o filtro Directions6/2 da
            // locomoção, que pode recusar direções verticais e prender a rotina).
            float turnDeadline = Time.time + 1.5f;
            while (!isDead && playerTarget != null && !burrowed)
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

            // Pequena pausa para o gesto de invocação ler no Animator.
            yield return new WaitForSeconds(0.35f);

            if (isDead || playerTarget == null || cloneSiege == null)
            {
                siegeRoutine = null;
                EndAttack();
                yield break;
            }

            // Círculo negro nos pés + afundamento em lerp, EM PARALELO: o Zakar entra
            // na terra enquanto o círculo se estende até ao tamanho da invocação.
            summonCircleInstance = SpawnSummonCircle();
            Coroutine circleRoutine = summonCircleInstance != null
                ? StartCoroutine(GrowSummonCircle(summonCircleInstance))
                : null;
            Coroutine sinkRoutine = StartCoroutine(SinkUnderground());

            yield return sinkRoutine;

            // A escala do círculo dita o momento dos clones: só emergem quando
            // o círculo terminou de crescer.
            float circleEndTime = Time.time + Mathf.Max(0f, summonCircleGrowTime - siegeSinkDuration);
            while (Time.time < circleEndTime && !isDead)
                yield return null;

            if (circleRoutine != null)
            {
                yield return circleRoutine;
            }

            if (isDead || playerTarget == null || cloneSiege == null)
            {
                siegeRoutine = null;
                EndAttack();
                yield break;
            }

            // Clones: emergem do chão nos slots da âncora e correm o ciclo de golpes.
            Vector3 summonCenter = summonAnchor != null
                ? summonAnchor.FrozenPosition
                : playerTarget.position;

            // O callback liberta o bloqueio da invocação assim que os clones estão em posição.
            yield return StartCoroutine(cloneSiege.RunSiege(playerTarget, telegraphs, summonCenter, ReleaseSiegePlayerFreeze));

            // Cerco concluído: o Zakar ressurge exausto (janela de punição).
            yield return StartCoroutine(Resurface());

            if (summonAnchor != null) summonAnchor.Release();

            siegeRoutine = null;
            if (!isDead)
            {
                BeginRecovery(siegeRecovery, true);
                EndAttack();
            }
        }

        // ---------------------------------------------------------------
        // CERCO — CÍRCULO NEGRO + AFUNDAMENTO (burrow)
        // ---------------------------------------------------------------

        private GameObject SpawnSummonCircle()
        {
            if (summonCircleVfx == null) return null;

            // Nasce nos PÉS DO PLAYER: usa a posição gravada pela âncora (o mesmo centro
            // dos slots dos clones) — o círculo e os clones partilham sempre o mesmo ponto.
            Vector3 position = summonAnchor != null
                ? summonAnchor.FrozenPosition
                : (playerTarget != null ? playerTarget.position : transform.position);
            position.y += summonCircleGroundOffset;

            // Respeita o Transform ORIGINAL do prefab (rotação/escala, ex.: quad deitado X = -90).
            // Só a Position é controlada aqui: ancorada no centro da invocação (+ offset do chão).
            return SpawnZakarVfx(summonCircleVfx, position, summonCircleVfx.transform.rotation);
        }

        /// <summary>Cresce o círculo negro dos pés até ao diâmetro do círculo de clones.</summary>
        private IEnumerator GrowSummonCircle(GameObject circle)
        {
            float ringRadius = cloneSiege != null ? cloneSiege.RingRadius : 3.2f;
            yield return GrowCircleTo(circle, ringRadius * 2f, summonCircleGrowTime);
        }

        private void DestroySummonCircle()
        {
            if (summonCircleInstance == null) return;
            Destroy(summonCircleInstance);
            summonCircleInstance = null;
        }

        /// <summary>Fim NORMAL do cerco: o círculo ENCOLHE de escala máxima até zero
        /// (summonCircleShrinkTime) e só depois é destruído — nunca some instantaneamente.</summary>
        private void ShrinkSummonCircle()
        {
            GameObject circle = summonCircleInstance;
            summonCircleInstance = null;
            StartCoroutine(ShrinkCircle(circle, summonCircleShrinkTime));
        }

        /// <summary>Afunda o Zakar em lerp até abaixo do chão: corpo kinemático e colliders
        /// desligados para a física do solo não o empurrar de volta.</summary>
        private IEnumerator SinkUnderground()
        {
            EnterBurrow();

            Vector3 start = transform.position;
            Vector3 end = start + Vector3.down * siegeSinkDepth;
            float elapsed = 0f;

            while (elapsed < siegeSinkDuration)
            {
                elapsed += Time.deltaTime;
                transform.position = Vector3.Lerp(start, end, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / siegeSinkDuration)));
                yield return new WaitForFixedUpdate();
            }

            transform.position = end;
        }

        /// <summary>Sobe de volta ao ponto exato onde afundou e repõe a física.</summary>
        private IEnumerator Resurface()
        {
            if (!burrowed) yield break;

            Vector3 start = transform.position;
            Vector3 end = siegeBurrowOrigin;
            float elapsed = 0f;

            while (elapsed < siegeResurfaceDuration)
            {
                elapsed += Time.deltaTime;
                transform.position = Vector3.Lerp(start, end, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / siegeResurfaceDuration)));
                yield return new WaitForFixedUpdate();
            }

            transform.position = end;
            ExitBurrow();

            // Fim normal do cerco: o círculo encolhe suavemente (VFX de fecho).
            ShrinkSummonCircle();
        }

        private void EnterBurrow()
        {
            if (burrowed) return;
            burrowed = true;
            siegeBurrowOrigin = transform.position;

            if (burrowColliders == null)
                burrowColliders = GetComponentsInChildren<Collider>(true);
            for (int i = 0; i < burrowColliders.Length; i++)
                if (burrowColliders[i] != null) burrowColliders[i].enabled = false;

            // Esconde todo o modelo de forma imediata. Desativar os Renderers também
            // elimina a sombra projetada, que continuava visível mesmo com o corpo enterrado.
            if (burrowRenderers == null)
                burrowRenderers = GetComponentsInChildren<Renderer>(true);
            burrowRendererEnabled = new bool[burrowRenderers.Length];
            burrowShadowModes = new ShadowCastingMode[burrowRenderers.Length];
            for (int i = 0; i < burrowRenderers.Length; i++)
            {
                Renderer visual = burrowRenderers[i];
                if (visual == null) continue;
                burrowRendererEnabled[i] = visual.enabled;
                burrowShadowModes[i] = visual.shadowCastingMode;
                visual.shadowCastingMode = ShadowCastingMode.Off;
                visual.enabled = false;
            }

            if (body != null)
            {
                // Zera o momentum ANTES de ficar kinemático: um corpo kinemático não aceita linearVelocity.
                if (!body.isKinematic) body.linearVelocity = Vector3.zero;
                body.isKinematic = true;
            }
        }

        private void ExitBurrow()
        {
            if (!burrowed) return;
            burrowed = false;

            if (body != null)
            {
                body.isKinematic = false;
                body.linearVelocity = Vector3.zero;
            }

            if (burrowColliders != null)
            {
                for (int i = 0; i < burrowColliders.Length; i++)
                    if (burrowColliders[i] != null) burrowColliders[i].enabled = true;
            }

            // Restaura exatamente o estado visual anterior, incluindo renderers que já
            // estavam desligados e as configurações originais de sombras.
            if (burrowRenderers != null)
            {
                for (int i = 0; i < burrowRenderers.Length; i++)
                {
                    Renderer visual = burrowRenderers[i];
                    if (visual == null) continue;
                    visual.shadowCastingMode = burrowShadowModes != null && i < burrowShadowModes.Length
                        ? burrowShadowModes[i] : ShadowCastingMode.On;
                    visual.enabled = burrowRendererEnabled != null && i < burrowRendererEnabled.Length
                        ? burrowRendererEnabled[i] : true;
                }
            }
        }

        /// <summary>Segurança: morte, Clash ou timeout a meio do afundamento/cerco repõem
        /// o Zakar à superfície de imediato — nunca fica enterrado nem sem colliders.</summary>
        private void AbortBurrow()
        {
            if (!burrowed) return;
            transform.position = siegeBurrowOrigin;
            ExitBurrow();
            DestroySummonCircle();
            if (summonAnchor != null) summonAnchor.Release();
        }

        /// <summary>Cria a âncora de invocação se não existir na cena (objeto vazio na raiz).</summary>
        private void EnsureSummonAnchor()
        {
            if (summonAnchor != null) return;

            summonAnchor = FindAnyObjectByType<ZakarSummonAnchor>();
            if (summonAnchor != null) return;

            GameObject anchorObject = new GameObject("ZakarSummonAnchor");
            summonAnchor = anchorObject.AddComponent<ZakarSummonAnchor>();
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
            CancelSwordStepForward();
            kickAttackActive = false;
            if (currentAttackIndex >= 0 && currentAttackIndex < attackLastUseTime.Length)
                attackLastUseTime[currentAttackIndex] = Time.time;
            currentAttackIndex = -1;
            AbortBurrow(); // morte/Clash/timeout a meio do cerco: repõe o Zakar à superfície
            if (heavyAttack != null) heavyAttack.ClearAttackName();

            // Fail-safe: qualquer fim de ataque (normal, interrompido ou por timeout)
            // fecha TODAS as hitboxes antes de o boss regressar a Idle/Recovery.
            // Impede dano residual quando um Animation Event HitDisable/KickDisable falha.
            if (attackRelay != null)
            {
                attackRelay.ForceCloseAll();
                attackRelay.SetSwordDamageMultiplier(1f);
                attackRelay.SetKickDamageMultiplier(1f);
            }

            // Reposicionamento interrompido (morte/Clash/timeout): nunca fica a meio.
            if (repositionRoutine != null)
            {
                StopCoroutine(repositionRoutine);
                repositionRoutine = null;
            }
            repositioning = false;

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
            // Fail-safe do cerco: morte, Clash ou timeout a meio da invocação nunca
            // deixam o Player bloqueado — liberta sempre (no-op se já estiver livre).
            SetSiegePlayerFrozen(false);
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
            BeginRecovery(clashRecovery, true); // o Clash abre o boss: janela de punição
        }

        /// <summary>
        /// Animation Event dos clips de ataque: executa um avanço por cada golpe marcado,
        /// usando Sword Step Distance e Sword Step Duration configurados no Inspector.
        /// Dash, CloneSiege e outros ataques sem evento próprio não usam este movimento.
        /// </summary>
        public void NotifySwordStepForward()
        {
            bool isNormalAttack = currentAttackIndex >= 0;
            if (isDead || !attacking || dashActive ||
                (!isNormalAttack && !kickAttackActive) ||
                swordStepDistance <= 0f)
                return;

            Vector3 direction = playerTarget != null
                ? ZakarCombatUtility.Flat(playerTarget.position - transform.position)
                : ZakarCombatUtility.Flat(transform.forward);

            if (direction.sqrMagnitude < 0.0001f)
                direction = ZakarCombatUtility.Flat(transform.forward);
            if (direction.sqrMagnitude < 0.0001f) return;

            swordStepDirection = direction.normalized;
            swordStepEndTime = Time.time + Mathf.Max(0.01f, swordStepDuration);
            swordStepActive = true;
        }

        private void ApplySwordStepForwardMotion()
        {
            if (!swordStepActive || dashActive || !attacking || Time.time >= swordStepEndTime)
            {
                CancelSwordStepForward();
                StopMotion();
                return;
            }

            float speed = swordStepDistance / Mathf.Max(0.01f, swordStepDuration);
            if (body != null && !body.isKinematic)
            {
                body.linearVelocity = new Vector3(
                    swordStepDirection.x * speed,
                    Mathf.Min(body.linearVelocity.y, 0f),
                    swordStepDirection.z * speed);
            }
            else
            {
                Vector3 step = swordStepDirection * (speed * Time.fixedDeltaTime);
                if (body != null) body.MovePosition(body.position + step);
                else transform.position += step;
            }
        }

        private void CancelSwordStepForward()
        {
            swordStepActive = false;
            swordStepEndTime = 0f;
        }

        /// <summary>Chamado pelo ZakarAnimationEventRelay (Animation Event AttackEnd):
        /// devolve a locomoção ao Zakar no fim exato do clip.</summary>
        public void NotifyAttackAnimationEnded()
        {
            // TwinRush, CloneSiege e Reposicionamento têm ciclo próprio; um Animation
            // Event genérico não pode terminar a investida nem libertar o cerco antes dos clones.
            if (dashActive || siegeRoutine != null || repositioning) return;
            if (!attacking) return;
            EndAttack();
            BeginRecovery(normalAttackRecovery, false); // respiro curto entre golpes
        }

        // ---------------------------------------------------------------
        // ENRAGE (Combo_All) + KICK DE PUNIÇÃO
        // ---------------------------------------------------------------

        /// <summary>Regista um golpe válido recebido do Player (anti-duplicação por debounce):
        /// alimenta a contagem do Enrage e a pressão de curta distância do Kick.</summary>
        private void RegisterPlayerHit(float now)
        {
            if (now - lastCountedHitTime < enrageHitDebounce) return;
            lastCountedHitTime = now;

            recentHitTimes.Add(now);
            if (recentHitTimes.Count > 32) recentHitTimes.RemoveAt(0);

            if (!enableEnrage || isEnraged) return;
            playerHitsOnZakar++;
            if (playerHitsOnZakar >= hitsToEnrage) BeginEnrage(now);
        }

        /// <summary>Combo concluída do Player (cadeia terminou em Combo2+): também conta
        /// para o Enrage — o sistema de combos do Player é que faz o tracking.</summary>
        private void HandleComboChainFinished()
        {
            if (!enableEnrage || isEnraged || !countCompletedComboAsHits) return;
            playerHitsOnZakar += Mathf.Max(0, comboCompletionHits);
            if (playerHitsOnZakar >= hitsToEnrage) BeginEnrage(Time.time);
        }

        private void BeginEnrage(float now)
        {
            isEnraged = true;
            playerHitsOnZakar = 0;

            SetAnimatorTrigger(enrageTriggerHash);
            PlayRandomSound(enrageSounds);
            GenerateImpulse(phaseTransitionShake);

            // Enrage liberta o Combo_All de imediato (se o boss estiver livre).
            if (!attacking) nextActionTime = Mathf.Min(nextActionTime, now + 0.2f);
        }

        /// <summary>Kick de punição: resposta DEFENSIVA quando o Player pressiona a
        /// curta distância depois de vários golpes. Prioridade sobre os golpes normais;
        /// nunca corre em simultâneo com o Combo_All (o flag 'attacking' tranca).</summary>
        private bool TryStartKick(float distance)
        {
            if (!enableKickCounter || !enableAttacks || isDead || attacking || burrowed || repositioning) return false;
            if (Time.time < nextActionTime) return false;
            if (distance > kickRange) return false;

            float now = Time.time;
            float cooldownScale = CurrentPhaseSetup.cooldownMultiplier * (isEnraged ? enrageCooldownMultiplier : 1f);
            if (now < kickLastUseTime + kickCooldown * cooldownScale) return false;
            if (!IsKickPressureReady()) return false;

            kickLastUseTime = now;
            recentHitTimes.Clear(); // a punição consome a pressão acumulada

            attacking = true;
            kickAttackActive = true;
            attackEndTime = now + attackEndFallback;

            StopMotion();
            isWalking = false;
            UpdateWalkAnimation(false);
            FacePlayer();

            if (attackRelay != null) attackRelay.SetKickDamageMultiplier(kickDamageMultiplier);
            if (heavyAttack != null)
                heavyAttack.SetAttackName(kickTriggerName, allowClash: false); // Kick pesado, mas não é confronto de espadas
            SetAnimatorTrigger(kickTriggerHash);
            PlayRandomSound(kickAttackSounds);
            return true;
        }

        private bool IsKickPressureReady()
        {
            float cutoff = Time.time - kickPressureWindow;
            recentHitTimes.RemoveAll(t => t < cutoff);
            return recentHitTimes.Count >= kickPressureHits;
        }

        // ---------------------------------------------------------------
        // REPOSICIONAMENTO SUBTERRÂNEO (longe de mais / fora de câmara)
        // ---------------------------------------------------------------

        /// <summary>Dispara o desaparecimento mágico: afunda-se com círculo, viaja por
        /// baixo da terra e EMERGE à frente do Player. Nunca em cima do Player, nunca
        /// dentro de obstáculos, nunca em repetição (cooldown).</summary>
        private bool TryStartRepositioning(float distance)
        {
            if (!enableRepositioning || isDead || attacking || burrowed || repositioning) return false;
            if (Time.time < lastRepositionTime + repositionCooldown) return false;
            if (Time.time < staggerUntil || Time.time < phaseTransitionUntil) return false;

            bool tooFar = distance > repositionDistance;
            bool offFrame = enableCameraFramingCheck && IsOutsideCameraFrame();
            if (!tooFar && !offFrame) return false;

            Vector3 emergePoint;
            if (!TryFindEmergePoint(out emergePoint)) return false;

            lastRepositionTime = Time.time;
            repositioning = true;
            attacking = true;
            attackEndTime = Time.time + 15f; // segurança; o fim real é o fim da rotina
            repositionRoutine = StartCoroutine(RepositionRoutine(emergePoint));
            return true;
        }

        private IEnumerator RepositionRoutine(Vector3 emergePoint)
        {
            // 1) Afundamento mágico: círculo no ponto atual (nasce cheio e ENCOLHE)
            //    enquanto o corpo entra na terra — igual ao cerco, sem VFX não fica pop.
            EnterBurrow();
            GameObject sinkCircle = SpawnCircleAt(transform.position + Vector3.up * summonCircleGroundOffset,
                                                  repositionCircleDiameter, animateGrow: false);

            Vector3 undergroundFrom = siegeBurrowOrigin + Vector3.down * repositionSinkDepth;
            yield return LerpBodyTo(undergroundFrom, repositionSinkDuration);
            if (sinkCircle != null) Destroy(sinkCircle);

            if (isDead || playerTarget == null)
            {
                repositioning = false;
                EndAttack();
                yield break;
            }

            // 2) Viagem por baixo da terra até à frente do Player.
            float groundY = emergePoint.y;
            Vector3 undergroundTo = new Vector3(emergePoint.x, groundY - repositionSinkDepth, emergePoint.z);
            float travelDuration = Mathf.Max(0.3f,
                Vector3.Distance(undergroundFrom, undergroundTo) / repositionTravelSpeed);
            yield return LerpBodyTo(undergroundTo, travelDuration);

            if (isDead)
            {
                repositioning = false;
                EndAttack();
                yield break;
            }

            // 3) Build-up mágico no ponto de emergência: círculo CRESCE do zero;
            //    o Zakar só sobe quando a escala termina (nada de pop).
            GameObject emergeCircle = SpawnCircleAt(new Vector3(emergePoint.x, groundY + summonCircleGroundOffset, emergePoint.z),
                                                    repositionCircleDiameter, animateGrow: true);
            if (repositionEmergeChargeTime > 0f)
                yield return new WaitForSeconds(repositionEmergeChargeTime);

            // 4) Emergência: sobe em lerp até ao chão e repõe a física.
            yield return LerpBodyTo(new Vector3(emergePoint.x, groundY, emergePoint.z), repositionResurfaceDuration);
            ExitBurrow();
            if (emergeCircle != null) StartCoroutine(ShrinkCircle(emergeCircle, summonCircleShrinkTime));

            // 5) Virado para o Player e persegue de imediato (sem espera longa).
            if (playerTarget != null)
            {
                Vector3 face = ZakarCombatUtility.Flat(playerTarget.position - transform.position);
                if (face.sqrMagnitude > 0.001f)
                    FaceDirection(face.normalized);
            }

            repositioning = false;
            if (!isDead) BeginRecovery(0.35f, false);
            EndAttack();
        }

        /// <summary>Direção "à frente do Player": primeiro o MOVIMENTO real dele; parado,
        /// usa o FACING. Candidatos em leque até um ponto válido (livre, navegável,
        /// com clearance do Player); fallback = ponto médio Zakar-Player.</summary>
        private bool TryFindEmergePoint(out Vector3 point)
        {
            point = transform.position;
            if (playerTarget == null) return false;

            Vector3 dir = Vector3.zero;
            if (playerBrain != null && playerBrain.PlayerRigidbody != null)
            {
                Vector3 velocity = playerBrain.PlayerRigidbody.linearVelocity;
                velocity.y = 0f;
                if (velocity.sqrMagnitude > 0.25f) dir = velocity.normalized;
            }
            if (dir.sqrMagnitude < 0.01f)
                dir = ZakarCombatUtility.Flat(playerTarget.forward);
            if (dir.sqrMagnitude < 0.01f)
                dir = ZakarCombatUtility.Flat(transform.position - playerTarget.position);

            for (int i = 0; i < EmergeCandidateAngles.Length; i++)
            {
                Vector3 candidateDir = Quaternion.Euler(0f, EmergeCandidateAngles[i], 0f) * dir;
                Vector3 candidate = playerTarget.position + candidateDir * repositionEmergeDistance;
                if (!IsValidEmergePoint(candidate)) continue;
                point = candidate;
                return true;
            }

            Vector3 mid = (transform.position + playerTarget.position) * 0.5f;
            if (IsValidEmergePoint(mid))
            {
                point = mid;
                return true;
            }
            return false;
        }

        private static readonly float[] EmergeCandidateAngles = { 0f, 30f, -30f, 60f, -60f, 90f, -90f };

        private bool IsValidEmergePoint(Vector3 candidate)
        {
            float groundY = ProbeGroundYAt(candidate);
            if (float.IsNegativeInfinity(groundY)) return false;
            candidate.y = groundY;

            // Nunca em cima do Player.
            if (playerTarget != null &&
                ZakarCombatUtility.FlatDistance(candidate, playerTarget.position) < repositionMinPlayerClearance)
                return false;

            // Sem obstáculos no tronco (câmara/colisão segura).
            if (Physics.CheckSphere(candidate + Vector3.up * 1f, 0.9f,
                    repositionObstacleMask, QueryTriggerInteraction.Ignore))
                return false;

            return true;
        }

        /// <summary>Y do chão por raycast (mesma técnica da âncora de invocação):
        /// ignora o Zakar e o Player e fica com a superfície mais alta abaixo.</summary>
        private float ProbeGroundYAt(Vector3 at)
        {
            RaycastHit[] hits = Physics.RaycastAll(at + Vector3.up * 3f, Vector3.down, 15f,
                                                   repositionGroundMask, QueryTriggerInteraction.Ignore);

            float best = float.NegativeInfinity;
            for (int i = 0; i < hits.Length; i++)
            {
                Collider hitCollider = hits[i].collider;
                if (hitCollider == null) continue;
                if (hitCollider.transform.IsChildOf(transform)) continue;
                if (playerTarget != null && hitCollider.transform.IsChildOf(playerTarget)) continue;
                if (hits[i].point.y > best) best = hits[i].point.y;
            }
            return best;
        }

        private bool IsOutsideCameraFrame()
        {
            Camera cam = Camera.main;
            if (cam == null) return false;

            Vector3 viewport = cam.WorldToViewportPoint(transform.position + Vector3.up * 1f);
            return viewport.z < 0f ||
                   viewport.x < -cameraFrameMargin || viewport.x > 1f + cameraFrameMargin ||
                   viewport.y < -cameraFrameMargin || viewport.y > 1f + cameraFrameMargin;
        }

        // ---------------------------------------------------------------
        // HELPERS DE VFX/LOCOMOÇÃO PARTILHADOS (cerco + reposicionamento)
        // ---------------------------------------------------------------

        /// <summary>Círculo mágico (Summon Circle Vfx) num ponto: animateGrow=true cresce
        /// do zero (emergência); false nasce cheio e encolhe (afundamento).</summary>
        private GameObject SpawnCircleAt(Vector3 position, float targetDiameter, bool animateGrow)
        {
            if (summonCircleVfx == null) return null;

            GameObject circle = SpawnZakarVfx(summonCircleVfx, position, summonCircleVfx.transform.rotation);
            if (circle == null) return null;
            if (animateGrow)
                StartCoroutine(GrowCircleTo(circle, targetDiameter, repositionCircleGrowTime));
            else
                StartCoroutine(ShrinkCircle(circle, summonCircleShrinkTime));
            return circle;
        }

        private IEnumerator GrowCircleTo(GameObject circle, float targetDiameter, float duration)
        {
            if (circle == null) yield break;

            float finalScale = targetDiameter / Mathf.Max(0.01f, summonCirclePrefabDiameter);
            Vector3 finalLocalScale = new Vector3(finalScale, finalScale, finalScale);

            circle.transform.localScale = Vector3.zero;

            float elapsed = 0f;
            while (circle != null && elapsed < duration)
            {
                elapsed += Time.deltaTime;
                circle.transform.localScale = finalLocalScale * Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / duration));
                yield return null;
            }

            if (circle != null) circle.transform.localScale = finalLocalScale;
        }

        private IEnumerator ShrinkCircle(GameObject circle, float duration)
        {
            if (circle == null) yield break;

            Vector3 startScale = circle.transform.localScale;
            float elapsed = 0f;
            while (circle != null && elapsed < duration)
            {
                elapsed += Time.deltaTime;
                circle.transform.localScale = startScale * (1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / duration)));
                yield return null;
            }

            if (circle != null) Destroy(circle);
        }

        /// <summary>Lerp suave do corpo até um alvo (afundamento, viagem subterrânea e emergência).</summary>
        private IEnumerator LerpBodyTo(Vector3 target, float duration)
        {
            Vector3 start = transform.position;
            float elapsed = 0f;

            while (elapsed < duration && !isDead)
            {
                elapsed += Time.deltaTime;
                transform.position = Vector3.Lerp(start, target, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / duration)));
                yield return new WaitForFixedUpdate();
            }

            if (!isDead) transform.position = target;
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

        /// <summary>Animation Event: passo sincronizado com o contacto do pé em Z_Walk.</summary>
        public void PlayFootstepSound(SoundData sound) => PlayOne(sound);

        // NOTA: o SFX e o VFX da ESPADA vivem agora na ZakarWeaponHitBox (na própria
        // espada). O ZakarAnimationEventRelay encaminha os Animation Events
        // (PlaySwooshSound / PlaySoundOneShot / PlaySwordSlashVFX / StopSwordSlashVFX)
        // para lá — o corpo do Zakar deixa de ter qualquer controlo sobre eles.

        private void PlayOne(SoundData selectedSound)
        {
            if (selectedSound == null || selectedSound.clip == null) return;

            // SFX do Zakar são depositados no SFXEnemiesContainer (pool 3D dos
            // inimigos) e tocam na posição do boss: a Hierarquia fica limpa e o
            // som da morte sobrevive à destruição do AudioSource dele.
            SFXPool pool = EnsureSfxEnemiesPool();
            if (pool != null)
            {
                pool.Play(selectedSound, transform.position);
                return;
            }

            // Fallback: sem SFXEnemiesContainer na cena, usa o AudioSource próprio.
            if (audioSource == null) return;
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

        /// <summary>Alias para o Animation Event do clip Z_Dash (GenerateImpulseWithForce, Float):
        /// o método não existia e o evento ficava órfão (warning + sem shake no dash).</summary>
        public void GenerateImpulseWithForce(float strength) => GenerateImpulse(strength);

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

            // Zonas de spacing (design de combate: Curta = Kick/golpes de perto;
            // Média = duelo com espada; Longa = fechar/burrow).
            Gizmos.color = new Color(1f, 0.15f, 0.15f, 0.55f);
            Gizmos.DrawWireSphere(transform.position, zoneCurtaMax);
            Gizmos.color = new Color(0.2f, 0.9f, 1f, 0.55f);
            Gizmos.DrawWireSphere(transform.position, zoneMediaMax);

            Gizmos.color = new Color(0.2f, 1f, 0.4f, 0.5f);
            Gizmos.DrawWireSphere(transform.position, disengageDistance);

            Gizmos.color = new Color(1f, 0.2f, 1f, 0.35f);
            Gizmos.DrawWireSphere(transform.position, repositionDistance);

            Gizmos.color = new Color(1f, 0.6f, 0.1f, 0.5f);
            Gizmos.DrawWireSphere(transform.position, kickRange);
        }
    }

    /// <summary>Zonas de spacing do design de combate (ver GUIA_SETUP_ZAKAR.txt).
    /// Curta: Player colada — só Kick/golpes com allowInCloseZone. Média: duelo de espada.
    /// Longa: fechar distância, nunca swing fora de alcance.</summary>
    public enum ZakarSpacingZone { Curta, Media, Longa }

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
        [Tooltip("Alcance mínimo PRÓPRIO (m). -1 = usa o global 'Attack Min Range' do controlador.")]
        [Min(-1f)] public float minRange = -1f;
        [Tooltip("ON: este golpe pode sair na ZONA CURTA (Player colada). Só marcar em golpes que conectam de perto: overhead descendente até ao chão, varredura baixa, stomp/onda de choque. Swings horizontais ao nível do peito ficam desmarcados — passam por cima da Player.")]
        public bool allowInCloseZone = false;
        [Tooltip("Peso na escolha aleatória (maior = sai mais vezes).")]
        [Min(0f)] public float weight = 1f;
        [Tooltip("Fase mínima em que este golpe entra no repertório (1 = desde o início).")]
        [Range(1, 3)] public int minPhase = 1;
    }

    /// <summary>Configuração de uma fase do boss (lista 'Phases' no Inspector).</summary>
    [Serializable]
    public class ZakarPhaseSetup
    {
        [Tooltip("A fase entra quando a fração de vida desce abaixo deste valor (1 = início do combate).")]
        [Range(0f, 1f)] public float enterBelowHealth = 1f;
        [Tooltip("Multiplica TODOS os cooldowns (menor = mais agressivo).")]
        [Min(0.2f)] public float cooldownMultiplier = 1f;
        [Tooltip("Multiplica a velocidade de locomoção.")]
        [Min(0.5f)] public float speedMultiplier = 1f;
        [Tooltip("Intervalo mínimo (s) entre o fim de um ataque e o início do seguinte — o 'respiro' do Player.")]
        [Min(0f)] public float attackGap = 1f;
        [Tooltip("TwinRush disponível nesta fase.")]
        public bool allowTwinRush = true;
        [Tooltip("CloneSiege disponível nesta fase.")]
        public bool allowCloneSiege = true;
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