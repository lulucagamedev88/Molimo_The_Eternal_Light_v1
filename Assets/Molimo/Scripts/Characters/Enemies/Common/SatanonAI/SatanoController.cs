using UnityEngine;

namespace MolimoByLulucaGameDev
{
    /// <summary>
    /// IA inicial do Satanon — apenas dois estados: Idle e Walk (patrulha por waypoints).
    /// Movimento retrô em 8 direções no plano XZ via Rigidbody, com aceleração/desaceleração
    /// configuráveis e orientação visual apenas em 4 direções cardeais (snap determinístico).
    /// Sem combate, deteção, dano ou NavMesh. Estrutura preparada para novos estados.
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
        [Tooltip("Aceleração ao entrar em Walk (unidades/s²).")]
        [SerializeField, Min(0.1f)] private float acceleration = 12f;
        [Tooltip("Desaceleração ao entrar em Idle (unidades/s²). Valores altos evitam derrapagem.")]
        [SerializeField, Min(0.1f)] private float deceleration = 20f;
        [Tooltip("Limita a velocidade que o solver de física usa para separar colliders sobrepostos " +
                 "(evita 'saltos' ao colidir com outros objetos com física).")]
        [SerializeField, Min(0.1f)] private float maxDepenetrationVelocity = 2f;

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
            if (state != SatanoState.Idle) return;

            idleTimer -= Time.deltaTime;
            if (idleTimer <= 0f && HasValidPatrol())
                AdvancePatrol();
        }

        private void FixedUpdate()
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

            UpdateAnimator();
        }

        // ---------------------------------------------------------------
        // ESTADOS
        // ---------------------------------------------------------------

        private void TickWalk()
        {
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

            Vector3 v = body.linearVelocity;
            Vector3 horizontal = new Vector3(v.x, 0f, v.z);
            horizontal = Vector3.MoveTowards(horizontal, desired, acceleration * Time.fixedDeltaTime);

            // Preserva a física vertical (gravidade) e corta impulsos ascendentes
            // de despenetração para o corpo não 'saltar' ao colidir.
            body.linearVelocity = new Vector3(horizontal.x, Mathf.Min(v.y, 0f), horizontal.z);
        }

        private void ApplyStopMovement()
        {
            if (body == null || body.isKinematic) return;

            Vector3 v = body.linearVelocity;
            Vector3 horizontal = new Vector3(v.x, 0f, v.z);

            if (horizontal.sqrMagnitude < 0.0001f) return;

            horizontal = Vector3.MoveTowards(horizontal, Vector3.zero, deceleration * Time.fixedDeltaTime);
            body.linearVelocity = new Vector3(horizontal.x, Mathf.Min(v.y, 0f), horizontal.z);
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

            bool moving = state == SatanoState.Walk;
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
            if (!drawPatrolGizmos || patrolPoints == null || patrolPoints.Length == 0) return;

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
    }
}
