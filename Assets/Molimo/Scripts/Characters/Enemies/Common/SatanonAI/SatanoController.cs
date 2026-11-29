using UnityEngine;

namespace MolimoByLulucaGameDev
{
    /// <summary>
    /// IA inicial do Satanon — apenas dois estados: Idle e Walk (patrulha por waypoints).
    /// Movimento retrô em 8 direções no plano XZ via Rigidbody (velocidade direta, sem rampas),
    /// com orientação visual apenas em 4 direções cardeais (snap determinístico).
    /// Quando o Player entra no raio de deteção, para e olha para ele (também em cardeal).
    /// Sem combate, dano ou NavMesh. Estrutura preparada para novos estados.
    /// </summary>
    public class SatanoController : MonoBehaviour
    {
        public enum SatanoState { Idle, Walk }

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

        [Header("Movement Settings")]
        [Tooltip("Velocidade de patrulha (unidades por segundo).")]
        [SerializeField, Min(0.1f)] private float walkSpeed = 2.5f;
        [Tooltip("Limita a velocidade que o solver de física usa para separar colliders sobrepostos " +
                 "(evita 'saltos' ao colidir com outros objetos com física).")]
        [SerializeField, Min(0.1f)] private float maxDepenetrationVelocity = 2f;

        [Header("Player Look (Detection)")]
        [Tooltip("Se ativo, o Satanon para e olha para o Player enquanto ele estiver dentro deste raio " +
                 "(distância plana XZ). 0 = desativado. A retoma da patrulha usa 1.2× este raio " +
                 "para evitar oscilação no limite.")]
        [SerializeField, Min(0f)] private float lookAtPlayerRadius = 6f;
        [Tooltip("Tag usada para encontrar o Player (o Player do projeto usa tag e layer 'Player').")]
        [SerializeField] private string playerTag = "Player";

        [Header("Direction Snapping")]
        [Tooltip("Se ativo, num empate de eixo (45° exatos, ex.: NE) o facing mantém o cardeal atual " +
                 "para não oscilar entre dois cardeais. Se inativo, o empate prefere sempre o eixo X.")]
        [SerializeField] private bool preferCurrentFacingOnTie = true;

        [Header("Idle Settings")]
        [Tooltip("Duração da pausa em Idle depois de alcançar cada waypoint (s).")]
        [SerializeField, Min(0f)] private float idleDuration = 1.5f;

        [Header("Animator Settings")]
        [Tooltip("Parâmetro Bool do Animator que indica movimento (Walk/Idle).")]
        [SerializeField] private string movingParameterName = "Moving";
        [Tooltip("Parâmetro Float do Animator com a velocidade horizontal atual.")]
        [SerializeField] private string velocityParameterName = "Velocity";
        [Tooltip("Variação mínima de Velocity para reescrever o parâmetro (evita escritas redundantes por frame).")]
        [SerializeField, Min(0f)] private float velocityWriteEpsilon = 0.01f;

        [Header("Debug Settings")]
        [SerializeField] private bool enableDebugLogs = false;
        [Tooltip("Desenha os waypoints e as ligações da patrulha na Scene view (com o objeto selecionado).")]
        [SerializeField] private bool drawPatrolGizmos = true;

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

        private SatanoState state = SatanoState.Idle;
        private int patrolIndex = -1;
        private float idleTimer;
        private Vector3 moveDirection;
        private Vector3 facingDirection = Vector3.forward;
        private Transform player;
        private bool playerHold;

        private int movingHash;
        private int velocityHash;
        private bool hasMoving;
        private bool hasVelocity;
        private bool lastSentMoving;
        private float lastSentVelocity = -1f;

        public SatanoState CurrentState => state;
        public bool IsWalking => state == SatanoState.Walk;

        private void Awake()
        {
            if (body == null) body = GetComponent<Rigidbody>();
            if (animator == null) animator = GetComponentInChildren<Animator>();

            ConfigureBody();
            CacheAnimatorParameters();
        }

        private void Start()
        {
            if (HasValidPatrol())
            {
                patrolIndex = -1;
                AdvancePatrol();
            }
            else
            {
                if (enableDebugLogs)
                    Debug.LogWarning("[SatanoController] Sem waypoints válidos — Satanon fica em Idle.", this);
                EnterIdle();
            }
        }

        private void Update()
        {
            UpdatePlayerLook();

            if (state != SatanoState.Idle || playerHold) return;

            idleTimer -= Time.deltaTime;
            if (idleTimer <= 0f && HasValidPatrol())
                AdvancePatrol();
        }

        private void FixedUpdate()
        {
            if (playerHold)
            {
                ApplyStopMovement();
                FacePlayer();
            }
            else
            {
                switch (state)
                {
                    case SatanoState.Walk:
                        TickWalk();
                        break;
                    case SatanoState.Idle:
                        TickIdle();
                        break;
                }
            }

            UpdateAnimator();
        }

        // ---------------------------------------------------------------
        // ESTADOS
        // ---------------------------------------------------------------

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

            Vector3 toTarget = target.position - body.position;
            toTarget.y = 0f;

            if (toTarget.sqrMagnitude <= waypointStopDistance * waypointStopDistance)
            {
                EnterIdle();
                return;
            }

            moveDirection = SnapToEightDirections(toTarget);
            UpdateFacing(moveDirection);
            ApplyWalkMovement();
        }

        private void TickIdle()
        {
            ApplyStopMovement();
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
                Debug.Log($"[SatanoController] Idle ({idleDuration:F2}s) — facing mantido.", this);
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

        private void ApplyWalkMovement()
        {
            if (body == null) return;

            Vector3 desired = moveDirection * walkSpeed;

            if (body.isKinematic)
            {
                body.MovePosition(body.position + desired * Time.fixedDeltaTime);
                return;
            }

            // Movimento retrô: velocidade direta, sem rampas de aceleração.
            // Preserva a física vertical (gravidade) e corta impulsos ascendentes
            // de despenetração para o corpo não 'saltar' ao colidir.
            Vector3 v = body.linearVelocity;
            body.linearVelocity = new Vector3(desired.x, Mathf.Min(v.y, 0f), desired.z);
        }

        private void ApplyStopMovement()
        {
            if (body == null || body.isKinematic) return;

            Vector3 v = body.linearVelocity;
            if (Mathf.Abs(v.x) < 0.0001f && Mathf.Abs(v.z) < 0.0001f) return;

            // Paragem imediata no plano XZ — sem derrapagem.
            body.linearVelocity = new Vector3(0f, Mathf.Min(v.y, 0f), 0f);
        }

        private void ConfigureBody()
        {
            if (body == null) return;

            // A rotação é controlada por este script (snap de 90°); a física fica com o resto.
            body.constraints = RigidbodyConstraints.FreezeRotation;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            body.maxDepenetrationVelocity = maxDepenetrationVelocity;
        }

        // ---------------------------------------------------------------
        // SNAP DE DIREÇÕES (8 movimento / 4 facing)
        // ---------------------------------------------------------------

        private static Vector3 SnapToEightDirections(Vector3 direction)
        {
            float angle = Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg;
            int index = Mathf.RoundToInt(angle / 45f);
            index = ((index % 8) + 8) % 8;
            return EightDirections[index];
        }

        private Vector3 SnapToCardinal(Vector3 direction)
        {
            float absX = Mathf.Abs(direction.x);
            float absZ = Mathf.Abs(direction.z);

            bool preferX;
            if (absX > absZ) preferX = true;
            else if (absZ > absX) preferX = false;
            else preferX = preferCurrentFacingOnTie ? IsFacingOnXAxis() : true;

            return preferX
                ? new Vector3(Mathf.Sign(direction.x), 0f, 0f)
                : new Vector3(0f, 0f, Mathf.Sign(direction.z));
        }

        private bool IsFacingOnXAxis() => Mathf.Abs(facingDirection.x) > 0.5f;

        private void UpdateFacing(Vector3 direction)
        {
            if (direction.sqrMagnitude < 0.0001f) return;

            facingDirection = SnapToCardinal(direction);

            if (body != null)
                body.MoveRotation(Quaternion.LookRotation(facingDirection, Vector3.up));
        }

        // ---------------------------------------------------------------
        // PLAYER LOOK (parar e olhar para o Player)
        // ---------------------------------------------------------------

        private void UpdatePlayerLook()
        {
            if (lookAtPlayerRadius <= 0f)
            {
                SetPlayerHold(false);
                return;
            }

            ResolvePlayer();
            if (player == null)
            {
                SetPlayerHold(false);
                return;
            }

            float distance = FlatDistance(player.position);
            bool inRange = playerHold
                ? distance <= lookAtPlayerRadius * 1.2f
                : distance <= lookAtPlayerRadius;

            SetPlayerHold(inRange);
        }

        private void SetPlayerHold(bool value)
        {
            if (playerHold == value) return;

            playerHold = value;

            if (enableDebugLogs)
                Debug.Log(value
                    ? "[SatanoController] Player detetado — parar e olhar."
                    : "[SatanoController] Player saiu do raio — retomar comportamento.", this);
        }

        private void ResolvePlayer()
        {
            if (player != null) return;

            GameObject candidate = GameObject.FindGameObjectWithTag(playerTag);
            if (candidate != null) player = candidate.transform;
        }

        private void FacePlayer()
        {
            if (body == null || player == null) return;

            Vector3 toPlayer = player.position - body.position;
            toPlayer.y = 0f;
            if (toPlayer.sqrMagnitude < 0.0001f) return;

            UpdateFacing(toPlayer);
        }

        private float FlatDistance(Vector3 position)
        {
            Vector3 offset = position - transform.position;
            offset.y = 0f;
            return offset.magnitude;
        }

        // ---------------------------------------------------------------
        // ANIMATOR (Moving / Velocity)
        // ---------------------------------------------------------------

        private void CacheAnimatorParameters()
        {
            hasMoving = hasVelocity = false;

            movingHash = Animator.StringToHash(movingParameterName);
            velocityHash = Animator.StringToHash(velocityParameterName);

            if (animator == null || animator.runtimeAnimatorController == null)
            {
                if (animator != null)
                    Debug.LogWarning($"[{nameof(SatanoController)}] O Animator de '{name}' não tem controller atribuído.", this);
                return;
            }

            AnimatorControllerParameter[] parameters = animator.parameters;
            for (int i = 0; i < parameters.Length; i++)
            {
                AnimatorControllerParameter parameter = parameters[i];
                if (parameter.nameHash == movingHash && parameter.type == AnimatorControllerParameterType.Bool)
                    hasMoving = true;
                else if (parameter.nameHash == velocityHash && parameter.type == AnimatorControllerParameterType.Float)
                    hasVelocity = true;
            }

            if (!hasMoving || !hasVelocity)
                Debug.LogWarning($"[{nameof(SatanoController)}] Animator sem os parâmetros " +
                                 $"'{movingParameterName}' (Bool) e/ou '{velocityParameterName}' (Float).", this);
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

            bool moving = state == SatanoState.Walk && !playerHold;
            if (hasMoving && moving != lastSentMoving)
            {
                animator.SetBool(movingHash, moving);
                lastSentMoving = moving;
            }
        }

        // ---------------------------------------------------------------
        // GIZMOS (Scene view)
        // ---------------------------------------------------------------

        private void OnDrawGizmosSelected()
        {
            if (!drawPatrolGizmos) return;

            if (lookAtPlayerRadius > 0f)
                DrawFlatCircle(transform.position, lookAtPlayerRadius, new Color(1f, 0.5f, 0f, 0.8f));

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

            if (hasPrevious && (first != previous))
            {
                Gizmos.color = new Color(0f, 1f, 1f, 0.35f);
                Gizmos.DrawLine(previous, first);
            }
        }

        private void DrawFlatCircle(Vector3 center, float radius, Color color)
        {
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
