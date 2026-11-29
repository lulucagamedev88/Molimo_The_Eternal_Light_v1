using UnityEngine;

namespace MolimoByLulucaGameDev
{
    /// <summary>
    /// IA do Satanon — três estados: Idle, Walk (patrulha por waypoints) e Chase (perseguição).
    /// Movimento retrô em 8 direções no plano XZ via Rigidbody (velocidade direta, sem rampas),
    /// com orientação visual apenas em 4 direções cardeais (snap determinístico).
    /// Deteção por Raycast (com obstáculos) e proximidade por Raycast independente (stopDistance).
    /// Sem combate, dano ou NavMesh. Estrutura preparada para novos estados.
    /// </summary>
    public class SatanoController : MonoBehaviour
    {
        public enum SatanoState { Idle, Walk, Chase }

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

        [Header("Chase Settings")]
        [Tooltip("Transform do Player. Se vazio, é resolvido automaticamente pela tag abaixo.")]
        [SerializeField] private Transform playerTarget;
        [Tooltip("Layers que contêm o Player (usadas pelos Raycasts de deteção e proximidade).")]
        [SerializeField] private LayerMask playerLayerMask;
        [Tooltip("Tag usada para resolver o Player automaticamente quando o campo acima está vazio " +
                 "(o Player do projeto usa tag e layer 'Player').")]
        [SerializeField] private string playerTag = "Player";
        [Tooltip("Velocidade durante a perseguição — deve ser superior à de patrulha. " +
                 "Continua a usar a animação Walk (não existe animação Run).")]
        [SerializeField, Min(0.1f)] private float chaseSpeed = 4.5f;
        [Tooltip("Distância mínima ao Player durante a perseguição. Ao alcançá-la, o Satanon para " +
                 "e fica em Idle virado para o Player até este se afastar.")]
        [SerializeField, Min(0.1f)] private float stopDistance = 1.5f;

        [Header("Detection Raycast Settings")]
        [Tooltip("Offset da origem do Raycast de deteção a partir do pivot (ex.: (0, 1, 0) = altura dos olhos).")]
        [SerializeField] private Vector3 detectionOriginOffset = new Vector3(0f, 1f, 0f);
        [Tooltip("Alcance de deteção (unidades). O Player só pode ser detetado dentro deste raio.")]
        [SerializeField, Min(0.5f)] private float detectionRange = 12f;
        [Tooltip("Layers que bloqueiam a linha de visão (paredes, props). Não incluir aqui o chão " +
                 "nem a layer do Player.")]
        [SerializeField] private LayerMask obstacleLayerMask;
        [Tooltip("Desenha o Raycast de deteção: verde = Player detetado, vermelho = não detetado.")]
        [SerializeField] private bool debugDetectionRay = false;

        [Header("Proximity Raycast Settings")]
        [Tooltip("Offset da origem do Raycast de proximidade a partir do pivot (independente do de deteção).")]
        [SerializeField] private Vector3 proximityOriginOffset = new Vector3(0f, 0.9f, 0f);
        [Tooltip("Comprimento máximo do Raycast de proximidade (deve ser > stopDistance).")]
        [SerializeField, Min(0.1f)] private float proximityRaycastDistance = 3f;
        [Tooltip("Desenha o Raycast de proximidade (amarelo) enquanto verifica a distância de segurança.")]
        [SerializeField] private bool debugProximityRay = false;

        [Header("Direction Snapping")]
        [Tooltip("Se ativo, num empate de eixo (45° exatos, ex.: NE) o facing mantém o cardeal atual " +
                 "para não oscilar entre dois cardeais. Se inativo, o empate prefere sempre o eixo X.")]
        [SerializeField] private bool preferCurrentFacingOnTie = true;

        [Header("Idle Settings")]
        [Tooltip("Duração da pausa em Idle depois de alcançar cada waypoint (s).")]
        [SerializeField, Min(0f)] private float idleDuration = 1.5f;

        [Header("Animator Settings")]
        [Tooltip("Parâmetro Bool do Animator que indica movimento (Walk/Chase ativos, Idle parado).")]
        [SerializeField] private string movingParameterName = "Moving";
        [Tooltip("Parâmetro Float do Animator com a velocidade horizontal real do Rigidbody.")]
        [SerializeField] private string velocityParameterName = "Velocity";
        [Tooltip("Variação mínima de Velocity para reescrever o parâmetro (evita escritas redundantes por frame).")]
        [SerializeField, Min(0f)] private float velocityWriteEpsilon = 0.01f;

        [Header("Debug Settings")]
        [SerializeField] private bool enableDebugLogs = false;
        [Tooltip("Desenha os waypoints, as ligações da patrulha e os raios de deteção/proximidade na Scene view.")]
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

        // Margem de histerese sobre stopDistance para retomar o Chase sem oscilar no limite.
        private const float ResumeChaseHysteresis = 1.15f;

        private SatanoState state = SatanoState.Idle;
        private int patrolIndex = -1;
        private float idleTimer;
        private Vector3 moveDirection;
        private Vector3 facingDirection = Vector3.forward;
        private Transform player;
        private Collider playerCollider;
        private bool chaseHoldActive;

        private int movingHash;
        private int velocityHash;
        private bool hasMoving;
        private bool hasVelocity;
        private bool lastSentMoving;
        private float lastSentVelocity = -1f;

        public SatanoState CurrentState => state;
        public bool IsWalking => state == SatanoState.Walk;
        public bool IsChasing => state == SatanoState.Chase;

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
            UpdatePlayerReference();
            UpdateDetection();

            if (state == SatanoState.Chase || chaseHoldActive) return;

            if (state == SatanoState.Idle)
            {
                idleTimer -= Time.deltaTime;
                if (idleTimer <= 0f && HasValidPatrol())
                    AdvancePatrol();
            }
        }

        private void FixedUpdate()
        {
            switch (state)
            {
                case SatanoState.Chase:
                    TickChase();
                    break;
                case SatanoState.Walk:
                    TickWalk();
                    break;
                case SatanoState.Idle:
                    if (chaseHoldActive)
                    {
                        ApplyStopMovement();
                        FacePlayer();
                    }
                    else
                    {
                        TickIdle();
                    }
                    break;
            }

            UpdateAnimator();
        }

        // ---------------------------------------------------------------
        // ESTADOS
        // ---------------------------------------------------------------

        private void TickChase()
        {
            if (body == null || player == null)
            {
                AbandonChase();
                return;
            }

            Vector3 toPlayer = player.position - body.position;
            toPlayer.y = 0f;

            moveDirection = SnapToEightDirections(toPlayer);
            UpdateFacing(moveDirection);

            // Raycast de proximidade: para mais cedo se o raio atingir o Player
            // dentro da distância de segurança (a distância plana é a rede de segurança).
            if (toPlayer.sqrMagnitude <= stopDistance * stopDistance || IsPlayerRayTooClose())
            {
                EnterChaseHold();
                return;
            }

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

            Vector3 toTarget = target.position - body.position;
            toTarget.y = 0f;

            if (toTarget.sqrMagnitude <= waypointStopDistance * waypointStopDistance)
            {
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
        }

        private void EnterChase()
        {
            chaseHoldActive = false;
            state = SatanoState.Chase;

            if (enableDebugLogs)
                Debug.Log("[SatanoController] Chase — Player detetado.", this);
        }

        private void EnterChaseHold()
        {
            state = SatanoState.Idle;
            chaseHoldActive = true;
            moveDirection = Vector3.zero;

            if (enableDebugLogs)
                Debug.Log($"[SatanoController] Distância mínima ({stopDistance:F2}) — Idle virado para o Player.", this);
        }

        private void AbandonChase()
        {
            chaseHoldActive = false;
            EnterWalk();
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
        // DETEÇÃO (Raycast 1) E PROXIMIDADE (Raycast 2)
        // ---------------------------------------------------------------

        private void UpdatePlayerReference()
        {
            if (playerTarget != null)
            {
                SetPlayer(playerTarget);
                return;
            }

            if (player != null) return;

            GameObject candidate = GameObject.FindGameObjectWithTag(playerTag);
            if (candidate != null) SetPlayer(candidate.transform);
        }

        private void SetPlayer(Transform target)
        {
            if (player == target) return;

            player = target;
            playerCollider = target != null ? target.GetComponentInChildren<Collider>() : null;
        }

        private void UpdateDetection()
        {
            bool detected = DetectPlayer();

            if (!detected)
            {
                if (state == SatanoState.Chase || chaseHoldActive)
                {
                    if (enableDebugLogs)
                        Debug.Log("[SatanoController] Deteção perdida — regressar à patrulha.", this);
                    AbandonChase();
                }
                return;
            }

            if (state == SatanoState.Chase || chaseHoldActive)
            {
                if (chaseHoldActive && FlatDistance(player.position) > stopDistance * ResumeChaseHysteresis)
                    EnterChase();
                return;
            }

            EnterChase();
        }

        private bool DetectPlayer()
        {
            if (player == null) return false;

            Vector3 origin = transform.position + detectionOriginOffset;
            Vector3 toPlayer = GetPlayerAimPoint() - origin;
            float distance = toPlayer.magnitude;

            if (distance > detectionRange || distance < 0.0001f)
            {
                DrawDetectionRay(origin, toPlayer.normalized, detectionRange, false);
                return false;
            }

            Vector3 direction = toPlayer / distance;
            LayerMask mask = playerLayerMask | obstacleLayerMask;

            bool detected = Physics.Raycast(origin, direction, out RaycastHit hit, detectionRange, mask,
                                            QueryTriggerInteraction.Ignore) &&
                            IsInLayerMask(hit.collider.gameObject.layer, playerLayerMask);

            DrawDetectionRay(origin, direction, detected ? hit.distance : detectionRange, detected);
            return detected;
        }

        private bool IsPlayerRayTooClose()
        {
            if (player == null) return false;

            Vector3 origin = transform.position + proximityOriginOffset;
            Vector3 toPlayer = GetPlayerAimPoint() - origin;
            float distance = toPlayer.magnitude;
            if (distance < 0.0001f) return false;

            Vector3 direction = toPlayer / distance;
            float rayLength = Mathf.Min(proximityRaycastDistance, distance);

            bool tooClose = Physics.Raycast(origin, direction, out RaycastHit hit, rayLength,
                                            playerLayerMask | obstacleLayerMask,
                                            QueryTriggerInteraction.Ignore) &&
                            hit.distance <= stopDistance &&
                            IsInLayerMask(hit.collider.gameObject.layer, playerLayerMask);

            DrawProximityRay(origin, direction, rayLength, tooClose);
            return tooClose;
        }

        private Vector3 GetPlayerAimPoint()
        {
            if (playerCollider != null) return playerCollider.bounds.center;
            return player.position + Vector3.up * 0.5f;
        }

        private void DrawDetectionRay(Vector3 origin, Vector3 direction, float length, bool detected)
        {
            if (!debugDetectionRay) return;
            Debug.DrawRay(origin, direction.normalized * length, detected ? Color.green : Color.red);
        }

        private void DrawProximityRay(Vector3 origin, Vector3 direction, float length, bool tooClose)
        {
            if (!debugProximityRay) return;
            Debug.DrawRay(origin, direction.normalized * length, tooClose ? Color.red : Color.yellow);
        }

        private float FlatDistance(Vector3 position)
        {
            Vector3 offset = position - transform.position;
            offset.y = 0f;
            return offset.magnitude;
        }

        private static bool IsInLayerMask(int layer, LayerMask mask)
        {
            return (mask.value & (1 << layer)) != 0;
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

        private void ApplyMovementAtSpeed(float speed)
        {
            if (body == null) return;

            Vector3 desired = moveDirection * speed;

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
        // PLAYER LOOK (parado por proximidade — mantém o facing no Player)
        // ---------------------------------------------------------------

        private void FacePlayer()
        {
            if (body == null || player == null) return;

            Vector3 toPlayer = player.position - body.position;
            toPlayer.y = 0f;
            if (toPlayer.sqrMagnitude < 0.0001f) return;

            UpdateFacing(toPlayer);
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

            bool moving = state == SatanoState.Walk || state == SatanoState.Chase;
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

            if (detectionRange > 0f)
                DrawFlatCircle(transform.position, detectionRange, new Color(1f, 0.5f, 0f, 0.8f));

            if (stopDistance > 0f)
                DrawFlatCircle(transform.position, stopDistance, new Color(1f, 0.2f, 0.2f, 0.8f));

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
