using System;
using System.Collections.Generic;
using UnityEngine;

namespace MolimoByLulucaGameDev
{
    /// <summary>Modo de facing do Zakar — mesma semântica do Satanon.</summary>
    public enum ZakarFacingMode
    {
        Directions8,
        Directions6,
        Directions2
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

    /// <summary>
    /// Boss Controller do Zakar — RESET da campanha de refinamento passo a passo.
    /// Passo atual: LOCOMOÇÃO (Idle → Walk). O Zakar segue o Player mantendo uma
    /// distância média (para quando chega à faixa, recua se o Player aperta),
    /// pára sempre que o Player pára, e o facing usa a rotação retro 8/6/2
    /// (mesma semântica do Satanon e do Player). Dano/vida via IDamageable +
    /// IEnemyHealthUI — os ataques serão reconstruídos nos próximos passos.
    /// </summary>
    [DisallowMultipleComponent]
    [AddComponentMenu("Molimo/Boss/Zakar Boss Controller")]
    public class ZakarBossController : MonoBehaviour, IDamageable, IEnemyHealthUI
    {
        public enum ZakarState { Idle, Walk, Die }

        // ---------------------------------------------------------------
        // REFERÊNCIAS
        // ---------------------------------------------------------------

        [Header("=== referências ===")]
        [Tooltip("Rigidbody do Zakar (auto-resolvido se vazio). O movimento é 100% por aqui.")]
        [SerializeField] private Rigidbody body;
        [SerializeField] private Animator animator;
        [Tooltip("Tag do Player (usado só se a resolução por PlayerBrain falhar).")]
        [SerializeField] private string playerTag = "Player";

        [Header("=== facing (rotação retro 8/6/2, igual Satanon/Player) ===")]
        [Tooltip("Directions8 = todas as direções (Norte/Sul incluídos); " +
                 "Directions6 = Este, Oeste e diagonais (nunca olha para Norte/Sul); " +
                 "Directions2 = SUPER RETRO, só Este/Oeste. O movimento continua sempre em 8 direções.")]
        [SerializeField] private ZakarFacingMode facingMode = ZakarFacingMode.Directions6;
        [Tooltip("Velocidade de rotação (graus/segundo).")]
        [SerializeField] private float turnSpeed = 540f;

        [Header("=== seguimento do Player ===")]
        [Tooltip("ON: o Zakar segue o Player em TODOS os lados (360°). OFF: só avança/recua no eixo do facing (estilo retrô restrito).")]
        [SerializeField] private bool followPlayerAllSides = true;
        [Tooltip("Distância média que o Zakar mantém do Player (plano XZ).")]
        [SerializeField] private float desiredDistance = 3.5f;
        [Tooltip("Tolerância em torno da distância média — dentro desta faixa o Zakar fica parado.")]
        [SerializeField] private float distanceTolerance = 0.6f;
        [Tooltip("Velocidade de caminhada (bool Walk).")]
        [SerializeField] private float walkSpeed = 3.2f;
        [Tooltip("Velocidade quando está longe (bool Walk_Faster — clip Z_Walk_Faster_Velocity).")]
        [SerializeField] private float walkFasterSpeed = 6.5f;
        [Tooltip("Acima desta distância o Zakar corre (Walk_Faster) em vez de andar.")]
        [SerializeField] private float fasterDistance = 7f;

        [Header("=== ativação ===")]
        [Tooltip("Raio de ativação do boss (entra em combate).")]
        [SerializeField] private float detectionRadius = 14f;
        [Tooltip("Acima desta distância o Zakar deixa de seguir (fica em Idle até o Player voltar).")]
        [SerializeField] private float loseInterestRadius = 26f;

        [Header("=== Player parado → Zakar parado ===")]
        [Tooltip("O Zakar só anda quando o Player anda. Abaixo desta velocidade (m/s) o Player considera-se parado.")]
        [SerializeField] private float playerStopSpeed = 0.15f;
        [Tooltip("Suavização da velocidade medida do Player (segundos) — evita soluços com micro-ajustes de input.")]
        [SerializeField] private float playerSpeedSmoothing = 0.15f;

        [Header("=== vida ===")]
        [SerializeField] private float maxHealth = 600f;

        [Header("=== animator (ligado ao Zakar_Anim_Controller) ===")]
        [SerializeField] private string walkBool = "Walk";
        [Tooltip("Bool opcional: só é escrito se existir no controller (a versão nova usa o float Velocity).")]
        [SerializeField] private string walkFasterBool = "Walk_Faster";
        [Tooltip("Float: velocidade horizontal real do Zakar em m/s (mesma semântica do Satanon —
clip Z_Walk_Faster_Velocity e blend por Velocity).")]
        [SerializeField] private string velocityParameterName = "Velocity";
        [Tooltip("Variação mínima de Velocity para reescrever o parâmetro.")]
        [SerializeField, Min(0f)] private float velocityWriteEpsilon = 0.01f;
        [SerializeField] private string hurtTrigger = "Hurt";
        [SerializeField] private string deathTrigger = "Death";

        // ---------------------------------------------------------------
        // ESTADO INTERNO
        // ---------------------------------------------------------------

        private ZakarState state = ZakarState.Idle;
        private bool isDead;
        private float currentHealth;

        private Transform playerTarget;
        private PlayerBrain playerBrain;
        private float nextPlayerResolveTime;

        private Vector3 lastPlayerPosition;
        private bool hasLastPlayerPosition;
        private float smoothedPlayerSpeed;

        private readonly HashSet<int> animatorParameterHashes = new HashSet<int>();
        private int velocityHash;
        private float lastSentVelocity;
        private bool walkAnimOn;
        private bool fasterAnimOn;
        private bool engaged;

        // ---------------------------------------------------------------
        // API pública (UI / debug — mesmo padrão de SatanoController)
        // ---------------------------------------------------------------

        public ZakarState CurrentState => state;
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

            // Rodopio: sem isto, colisões giram o corpo do boss.
            if (body != null) body.freezeRotation = true;

            // Índice dos parâmetros reais do controller — TryTrigger ignora os que não existem.
            if (animator != null)
            {
                AnimatorControllerParameter[] parameters = animator.parameters;
                for (int i = 0; i < parameters.Length; i++)
                    animatorParameterHashes.Add(parameters[i].nameHash);
                velocityHash = Animator.StringToHash(velocityParameterName);
            }

            currentHealth = maxHealth;
        }

        private void Update()
        {
            if (isDead) return;

            ResolvePlayerThrottled();
            if (!HasPlayer())
            {
                state = ZakarState.Idle;
                StopMotion();
                UpdateLocomotionAnimation(false, false);
                UpdateVelocityParameter();
                return;
            }

            TrackPlayerSpeed();
            float distance = FlatDistanceToPlayer();
            bool playerMoving = smoothedPlayerSpeed > playerStopSpeed;

            if (!engaged && distance <= detectionRadius)
                Engage();

            Vector3 moveDir = Vector3.zero;
            float speed = 0f;

            if (engaged && playerMoving && distance <= loseInterestRadius)
            {
                // Segue o Player em todos os lados, respeitando a distância média:
                // longe → aproxima; perto demais → recua; dentro da faixa → parado.
                Vector3 toPlayer = ZakarCombatUtility.Flat(playerTarget.position - transform.position).normalized;

                if (distance > desiredDistance + distanceTolerance)
                    moveDir = toPlayer;
                else if (distance < desiredDistance - distanceTolerance)
                    moveDir = -toPlayer;

                if (moveDir.sqrMagnitude > 0.0001f && !followPlayerAllSides)
                    moveDir = ConstrainToFacingAxis(moveDir);

                if (moveDir.sqrMagnitude > 0.0001f)
                {
                    speed = distance > fasterDistance ? walkFasterSpeed : walkSpeed;
                    state = ZakarState.Walk;
                }
            }

            if (moveDir.sqrMagnitude < 0.0001f)
            {
                // Player parou, distância respeitada ou fora de interesse → Zakar para.
                state = ZakarState.Idle;
                StopMotion();
            }
            else
            {
                ApplyMotion(moveDir, speed);
            }

            FacePlayer();
            UpdateLocomotionAnimation(state == ZakarState.Walk, state == ZakarState.Walk && distance > fasterDistance);
            UpdateVelocityParameter();
        }

        private void Engage()
        {
            engaged = true;
            state = ZakarState.Idle;
            OnEngage?.Invoke();
        }

        // ---------------------------------------------------------------
        // MOVIMENTO / FACING
        // ---------------------------------------------------------------

        private void ApplyMotion(Vector3 direction, float speed)
        {
            Vector3 velocity = direction.normalized * speed;
            if (body != null)
                body.linearVelocity = new Vector3(velocity.x, body.linearVelocity.y, velocity.z);
            else
                transform.position += velocity * Time.deltaTime;
        }

        private void StopMotion()
        {
            if (body != null)
                body.linearVelocity = new Vector3(0f, body.linearVelocity.y, 0f);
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

            if (body != null && !body.isKinematic)
                body.MoveRotation(Quaternion.RotateTowards(transform.rotation, target, turnSpeed * Time.deltaTime));
            else
                transform.rotation = Quaternion.RotateTowards(transform.rotation, target, turnSpeed * Time.deltaTime);
        }

        // ---------------------------------------------------------------
        // VELOCIDADE DO PLAYER (para quando ele para)
        // ---------------------------------------------------------------

        private void TrackPlayerSpeed()
        {
            if (playerTarget == null) return;

            if (!hasLastPlayerPosition)
            {
                lastPlayerPosition = playerTarget.position;
                hasLastPlayerPosition = true;
                return;
            }

            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            float instant = ZakarCombatUtility.FlatDistance(playerTarget.position, lastPlayerPosition) / dt;
            smoothedPlayerSpeed = Mathf.Lerp(smoothedPlayerSpeed, instant,
                1f - Mathf.Exp(-dt / Mathf.Max(0.01f, playerSpeedSmoothing)));

            lastPlayerPosition = playerTarget.position;
        }

        // ---------------------------------------------------------------
        // DANO / MORTE (IDamageable + IEnemyHealthUI)
        // ---------------------------------------------------------------

        public void TakeDamage(float amount, float knockbackDistance = -1f)
        {
            if (isDead || amount <= 0f) return;

            currentHealth = Mathf.Max(0f, currentHealth - amount);
            OnHealthChanged?.Invoke(currentHealth, maxHealth);
            TryTrigger(hurtTrigger);

            if (currentHealth <= 0f)
                Die();
        }

        private void Die()
        {
            isDead = true;
            state = ZakarState.Die;

            if (body != null)
            {
                body.linearVelocity = Vector3.zero;
                body.isKinematic = true;
            }

            // Congela a locomoção ao morrer — sem isto o clip Z_Walk continua no Animator.
            walkAnimOn = false;
            fasterAnimOn = false;
            if (animator != null)
            {
                animator.SetBool(walkBool, false);
                animator.SetBool(walkFasterBool, false);
                if (animatorParameterHashes.Contains(velocityHash))
                    animator.SetFloat(velocityHash, 0f);
                lastSentVelocity = 0f;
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

            if (playerTarget != null && hasLastPlayerPosition &&
                ZakarCombatUtility.FlatDistance(lastPlayerPosition, playerTarget.position) > 50f)
            {
                // Teletransporte do player → reiniciar a medição de velocidade.
                hasLastPlayerPosition = false;
                smoothedPlayerSpeed = 0f;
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

        // ---------------------------------------------------------------
        // ANIMATOR
        // ---------------------------------------------------------------

        /// <summary>
        /// Locomoção no controller: Walk liga o bool Walk; longe liga também
        /// Walk_Faster (clip Z_Walk_Faster_Velocity); parado volta ao Z_Idle.
        /// </summary>
        private void UpdateLocomotionAnimation(bool moving, bool faster)
        {
            if (animator == null) return;

            int walkHash = Animator.StringToHash(walkBool);
            if (animatorParameterHashes.Contains(walkHash) && walkAnimOn != moving)
            {
                walkAnimOn = moving;
                animator.SetBool(walkHash, moving);
            }

            // Bools opcionais: só escritos se existirem no controller.
            int fasterHash = Animator.StringToHash(walkFasterBool);
            if (animatorParameterHashes.Contains(fasterHash) && fasterAnimOn != faster)
            {
                fasterAnimOn = faster;
                animator.SetBool(fasterHash, faster);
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

        private void TryTrigger(string trigger)
        {
            if (animator == null || string.IsNullOrEmpty(trigger)) return;
            int hash = Animator.StringToHash(trigger);
            if (!animatorParameterHashes.Contains(hash)) return;
            animator.SetTrigger(hash);
        }

        // ---------------------------------------------------------------
        // GIZMOS (tuning no editor)
        // ---------------------------------------------------------------

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(1f, 0.9f, 0.2f, 0.8f);
            Gizmos.DrawWireSphere(transform.position, detectionRadius);

            Gizmos.color = new Color(0.3f, 0.8f, 1f, 0.5f);
            Gizmos.DrawWireSphere(transform.position, desiredDistance);
            Gizmos.DrawWireSphere(transform.position, desiredDistance - distanceTolerance);
            Gizmos.DrawWireSphere(transform.position, desiredDistance + distanceTolerance);

            Gizmos.color = new Color(1f, 0.3f, 0.3f, 0.4f);
            Gizmos.DrawWireSphere(transform.position, loseInterestRadius);
        }
    }
}
