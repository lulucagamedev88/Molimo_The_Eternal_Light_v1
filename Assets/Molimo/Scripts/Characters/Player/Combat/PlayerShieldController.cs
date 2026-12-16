using UnityEngine;

namespace MolimoByLulucaGameDev
{

    /// <summary>
    /// FONTE ÚNICA DE VERDADE do Block do Player.
    ///
    /// Todo o estado de bloqueio vive aqui: isBlocking, duração, trigger do Animator
    /// e facing durante o block. O PlayerCombat apenas encaminha o input e consulta
    /// IsBlocking — não tem lógica de block própria.
    ///
    /// Colocar no MESMO GameObject do ShieldFeedbackController (o objecto do escudo,
    /// que tem o Collider). As referências resolvidas automaticamente se ficarem vazias.
    ///
    /// COLLIDER DO ESCUDO: fica SEMPRE em Trigger (este componente força isTrigger=true
    /// no Awake e NUNCA o alterna). O escudo não bloqueia nada fisicamente — quando um
    /// golpe de inimigo toca o Player, a EnemyWeaponHitbox envia o dano ao PlayerHealth,
    /// que consulta IsBlocking (forwarding: PlayerCombat → este componente) e decide:
    ///
    /// Interação com golpes:
    /// - Ataques básicos: PlayerHealth NÃO desconta vida (aplica a redução
    ///   BlockDamageReduction sem knockdown) e o ShieldFeedbackController toca SFX/VFX.
    /// - Impactos fortes (EnemyHeavyAttack): o PlayerHealth deteta IsHeavyAttackActive
    ///   e aplica a redução + KNOCKDOWN mesmo em block.
    /// </summary>
    [DisallowMultipleComponent]
    public class PlayerShieldController : MonoBehaviour
    {
        [Header("References (vazio = resolvido automaticamente)")]
        [Tooltip("PlayerCombat — usado para cancelar ataque/dash ao iniciar o block e para o facing.")]
        [SerializeField] private PlayerCombat combat;

        [Tooltip("PlayerBrain — usado para travar o input de movimento durante o block.")]
        [SerializeField] private PlayerBrain brain;

        [Tooltip("Animator do Player — dispara o Trigger de block (IsBlock).")]
        [SerializeField] private Animator animator;

        [Tooltip("PlayerHaptics — feedback háptico no início do block.")]
        [SerializeField] private PlayerHaptics playerHaptics;

        [Tooltip("Collider do escudo. Fica SEMPRE em Trigger (isTrigger=true) — este componente " +
                 "força-o no Awake e nunca o alterna. O escudo não bloqueia fisicamente: o sinal " +
                 "de dano vai sempre ao PlayerHealth, que decide pelo estado de block.")]
        [SerializeField] private Collider shieldCollider;

        [Header("Block Settings")]
        [Tooltip("Duração do block (s). Passado este tempo o block termina sozinho.")]
        [SerializeField, Min(0.1f)] private float blockDuration = 0.5f;

        [Tooltip("Fração do dano REDUZIDA quando bloqueia. 0 = nada, 1 = imunidade total. " +
                 "Lida pelo PlayerHealth (ataques básicos E pesados).")]
        [Range(0f, 1f)]
        [SerializeField] private float blockDamageReduction = 0.7f;

        [Tooltip("Parâmetro Trigger do Animator disparado no início do block.")]
        [SerializeField] private string blockTriggerName = "IsBlock";

        [Header("Directional Block")]
        [Tooltip("Amplitude do arco frontal que o bloqueio consegue cobrir, centrado na direção do primeiro impacto.")]
        [SerializeField, Range(1f, 180f)] private float blockArcDegrees = 120f;

        // A direção é fixada pelo primeiro ataque recebido durante a janela de block.
        private bool hasLockedBlockDirection;
        private Vector3 lockedBlockDirection;

        [Header("Debug")]
        [SerializeField] private bool debugLogs = false;

        private bool hasShield;
        private bool isBlocking;
        private float blockTimer;
        private int blockTriggerHash;
        private bool hasBlockTriggerParameter;
        private bool animatorValidated;

        // ---------------------------------------------------------------
        // API (lida por PlayerCombat, PlayerHealth, ShieldFeedbackController)
        // ---------------------------------------------------------------

        public bool IsBlocking => isBlocking;
        public bool HasShield => hasShield;
        public float BlockDamageReduction => blockDamageReduction;

        /// <summary>Direção (horizontal) para onde o escudo está virado.</summary>
        public Vector3 BlockFacingDirection
        {
            get
            {
                if (isBlocking && hasLockedBlockDirection)
                    return lockedBlockDirection;

                Vector3 fwd = transform.forward;
                fwd.y = 0f;
                return fwd.sqrMagnitude > 0.0001f ? fwd.normalized : Vector3.forward;
            }
        }

        // ---------------------------------------------------------------
        // LIFECYCLE
        // ---------------------------------------------------------------

        private void Awake()
        {
            if (combat == null) combat = GetComponentInParent<PlayerCombat>();
            if (brain == null) brain = GetComponentInParent<PlayerBrain>();
            if (animator == null) animator = GetComponentInParent<Animator>();
            if (playerHaptics == null) playerHaptics = GetComponentInParent<PlayerHaptics>();
            if (shieldCollider == null) shieldCollider = GetComponent<Collider>();

            if (combat == null)
                Debug.LogWarning("[Shield] PlayerCombat não encontrado nos pais — o block não consegue cancelar ataques.", this);
            if (shieldCollider == null)
                Debug.LogWarning("[Shield] Sem Collider — o escudo não consegue reportar impactos " +
                                 "(SFX/VFX). Coloca este componente no objecto que tem o Collider do escudo.", this);

            // Collider do escudo SEMPRE em Trigger: nunca é sólido, nunca é alternado.
            // O bloqueio de dano é lógico (PlayerHealth + IsBlocking), não físico.
            if (shieldCollider != null)
                shieldCollider.isTrigger = true;
        }

        private void Start()
        {
            ValidateAnimatorParameters();
        }

        private void OnDisable()
        {
            // Segurança: nunca ficar em block com o componente desligado.
            CancelBlock();
            if (brain != null) brain.ReleaseMovementInputLock(this);
        }

        private void Update()
        {
            if (!isBlocking) return;

            // Morreu a meio do block: termina de imediato.
            if (brain != null && !brain.IsAlive)
            {
                CancelBlock();
                return;
            }

            // Duração: o block termina sozinho.
            blockTimer -= Time.deltaTime;
            if (blockTimer <= 0f)
                EndBlock();
        }

        private void ValidateAnimatorParameters()
        {
            if (animatorValidated) return;
            if (animator == null) return;

            blockTriggerHash = Animator.StringToHash(blockTriggerName);
            hasBlockTriggerParameter = false;
            foreach (AnimatorControllerParameter parameter in animator.parameters)
            {
                if (parameter.nameHash == blockTriggerHash)
                {
                    hasBlockTriggerParameter = true;
                    break;
                }
            }

            if (!hasBlockTriggerParameter)
                Debug.LogWarning($"[Shield] Parameter '{blockTriggerName}' não existe no Animator — sem animação de block.", this);

            animatorValidated = true;
        }

        // ---------------------------------------------------------------
        // INPUT (encaminhado pelo PlayerCombat, que é dono do InputActions)
        // ---------------------------------------------------------------

        /// <summary>
        /// Chamado pelo PlayerCombat quando o input de Block é pressionado.
        /// Todos os gates vivem aqui — o PlayerCombat não decide nada de block.
        /// </summary>
        public void HandleBlockInput()
        {
            if (isBlocking) return;
            if (!hasShield) return;
            if (combat == null || !combat.CanStartBlock) return;

            // O block substitui o ataque em curso (comportamento original).
            combat.CancelAttack();

            StartBlock();
        }

        // ---------------------------------------------------------------
        // EQUIPAMENTO
        // ---------------------------------------------------------------

        /// <summary>Chamado pelo PlayerCombat (SetHasShield) quando o escudo é equipado/retirado.</summary>
        public void SetHasShield(bool equipped)
        {
            hasShield = equipped;
            if (!hasShield)
                CancelBlock();
            if (brain != null) brain.ReleaseMovementInputLock(this);
        }

        // ---------------------------------------------------------------
        // BLOCK
        // ---------------------------------------------------------------

        private void StartBlock()
        {
            ValidateAnimatorParameters();

            // A direção não é escolhida pelo inimigo mais próximo. O primeiro ataque
            // recebido durante esta janela determina para onde o escudo se orienta.
            hasLockedBlockDirection = false;
            lockedBlockDirection = Vector3.zero;

            isBlocking = true;
            blockTimer = blockDuration;

            // Movimento do player travado durante o block (comportamento original).
            if (brain != null)
                brain.AcquireMovementInputLock(this);

            if (playerHaptics != null)
                playerHaptics.PlayBlockStart();

            // NOTA: o Collider do escudo NÃO é alternado — fica sempre em Trigger.
            // O bloqueio é lógico (PlayerHealth consulta IsBlocking), não físico.

            if (animator != null && hasBlockTriggerParameter)
                animator.SetTrigger(blockTriggerHash);

            if (debugLogs)
                Debug.Log("[Shield] Block INICIADO — bloqueio lógico ativo (Collider continua em Trigger).", this);
        }

        /// <summary>
        /// Fixa a defesa na direção do primeiro atacante e valida o arco frontal
        /// para os impactos seguintes durante a mesma janela de bloqueio.
        /// </summary>
        public bool CanBlockAttackFrom(Transform attacker)
        {
            if (!isBlocking) return false;
            if (attacker == null) return true;

            Vector3 playerPosition = combat != null ? combat.transform.position : transform.root.position;
            Vector3 toAttacker = attacker.position - playerPosition;
            toAttacker.y = 0f;
            if (toAttacker.sqrMagnitude <= 0.001f) return true;
            toAttacker.Normalize();

            if (!hasLockedBlockDirection)
            {
                lockedBlockDirection = toAttacker;
                hasLockedBlockDirection = true;
                if (combat != null) combat.FaceDirection(lockedBlockDirection);
                return true;
            }

            float minimumDot = Mathf.Cos(blockArcDegrees * 0.5f * Mathf.Deg2Rad);
            return Vector3.Dot(lockedBlockDirection, toAttacker) >= minimumDot;
        }

        private void EndBlock()
        {
            isBlocking = false;
            blockTimer = 0f;
            hasLockedBlockDirection = false;
            lockedBlockDirection = Vector3.zero;

            if (brain != null)
                brain.ReleaseMovementInputLock(this);

            if (debugLogs)
                Debug.Log("[Shield] Block TERMINADO.", this);
        }

        /// <summary>Cancela o block (morte, escudo retirado, combat desativado, Disable).</summary>
        public void CancelBlock()
        {
            if (isBlocking)
                EndBlock();
        }

        private void OnDrawGizmosSelected()
        {
            if (!isBlocking) return;

            Gizmos.color = Color.cyan;
            Vector3 origin = transform.position + Vector3.up * 1.5f;
            Gizmos.DrawRay(origin, BlockFacingDirection * 2f);
        }
    }
}
