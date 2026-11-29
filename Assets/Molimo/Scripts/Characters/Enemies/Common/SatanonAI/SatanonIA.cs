using System;
using UnityEngine;

namespace MolimoByLulucaGameDev
{
    /// <summary>
    /// Inteligência artificial base do inimigo humanoide Satanon (jogo top-down, movimento no plano XZ).
    /// Máquina de estados: Idle, Detection, Chase, Attack, Damage e Death.
    /// O movimento é feito por Rigidbody (sem NavMesh).
    /// Controla o Animator exclusivamente através dos parâmetros:
    /// Moving (Bool), Animation Speed (Float), Velocity (Float), Jumping (Int),
    /// Action (Int), Trigger Number (Int) e Trigger (Trigger).
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Rigidbody))]
    public class SatanonIA : MonoBehaviour
    {
        // ---------------------------------------------------------------
        // TIPOS
        // ---------------------------------------------------------------

        public enum AIState
        {
            Idle,
            Detection,
            Chase,
            Attack,
            Damage,
            Death
        }

        /// <summary>
        /// Descreve o que enviar ao Animator ao entrar num estado.
        /// Os valores específicos de cada animação do Satanon são definidos no Inspector.
        /// </summary>
        [Serializable]
        public class AnimatorCue
        {
            [Tooltip("Valor enviado ao parâmetro Action (Int). Use -1 para não alterar.")]
            public int action = -1;

            [Tooltip("Valor enviado ao parâmetro Trigger Number (Int). Use -1 para não alterar.")]
            public int triggerNumber = -1;

            [Tooltip("Se ativo, dispara o parâmetro Trigger depois de definir os valores acima.")]
            public bool fireTrigger;

            public AnimatorCue() { }

            public AnimatorCue(int action, int triggerNumber, bool fireTrigger)
            {
                this.action = action;
                this.triggerNumber = triggerNumber;
                this.fireTrigger = fireTrigger;
            }
        }

        // ---------------------------------------------------------------
        // REFERÊNCIAS
        // ---------------------------------------------------------------

        [Header("Referências")]
        [Tooltip("Animator do modelo do Satanon. Se vazio, procura nos filhos.")]
        [SerializeField] private Animator animator;

        [Tooltip("Rigidbody usado para o movimento. Se vazio, usa o do próprio GameObject.")]
        [SerializeField] private Rigidbody body;

        [Tooltip("Hitbox da arma (opcional). Se vazio, só o evento AttackHit é emitido e nenhum dano é aplicado.")]
        [SerializeField] private EnemyWeaponHitbox weaponHitbox;

        [Tooltip("Alvo a perseguir (Player). Se vazio, tenta encontrar pela tag abaixo.")]
        [SerializeField] private Transform target;

        [Tooltip("Tag usada para encontrar o alvo quando a referência acima está vazia.")]
        [SerializeField] private string fallbackTargetTag = "Player";

        // ---------------------------------------------------------------
        // DETEÇÃO
        // ---------------------------------------------------------------

        [Header("Deteção")]
        [Tooltip("Distância (plano XZ) a partir da qual o Satanon deteta o alvo.")]
        [Min(0f)][SerializeField] private float detectionRange = 12f;

        [Tooltip("Distância a partir da qual o Satanon desiste da perseguição e volta ao Idle.")]
        [Min(0f)][SerializeField] private float loseTargetRange = 18f;

        [Tooltip("Ângulo total do campo de visão. 360 = vê em todas as direções.")]
        [Range(1f, 360f)][SerializeField] private float fieldOfView = 360f;

        [Tooltip("Se ativo, obstáculos da máscara abaixo bloqueiam a deteção.")]
        [SerializeField] private bool requireLineOfSight = true;

        [Tooltip("Camadas que bloqueiam a visão (paredes, cenário). Vazio = nada bloqueia.")]
        [SerializeField] private LayerMask obstacleMask;

        [Tooltip("Altura dos olhos do Satanon, usada como origem do raio de visão.")]
        [Min(0f)][SerializeField] private float eyeHeight = 1.6f;

        [Tooltip("Altura do ponto do alvo que o raio de visão tenta atingir.")]
        [Min(0f)][SerializeField] private float targetHeight = 1f;

        [Tooltip("Intervalo, em segundos, entre verificações de deteção no estado Idle.")]
        [Min(0.02f)][SerializeField] private float senseInterval = 0.15f;

        [Tooltip("Tempo de reação ao detetar o alvo, antes de iniciar a perseguição.")]
        [Min(0f)][SerializeField] private float detectionDuration = 0.6f;

        // ---------------------------------------------------------------
        // MOVIMENTO
        // ---------------------------------------------------------------

        [Header("Movimento")]
        [Tooltip("Velocidade de perseguição (unidades por segundo).")]
        [Min(0f)][SerializeField] private float chaseSpeed = 3.5f;

        [Tooltip("Aceleração e travagem (unidades por segundo ao quadrado). Valores altos = resposta mais instantânea.")]
        [Min(0.1f)][SerializeField] private float acceleration = 30f;

        [Tooltip("Velocidade de rotação em graus por segundo.")]
        [Min(0f)][SerializeField] private float turnSpeed = 540f;

        [Tooltip("Limita a velocidade que o solver de física usa para separar colliders sobrepostos. " +
                 "Evita que o corpo 'salte' quando colide com outros objetos com física.")]
        [Min(0.1f)][SerializeField] private float maxDepenetrationVelocity = 2f;

        // ---------------------------------------------------------------
        // ATAQUE
        // ---------------------------------------------------------------

        [Header("Ataque")]
        [Tooltip("Distância (plano XZ) a partir da qual o Satanon pode atacar.")]
        [Min(0f)][SerializeField] private float attackRange = 2f;

        [Tooltip("Duração total do estado Attack. Deve corresponder à duração da animação de ataque.")]
        [Min(0.05f)][SerializeField] private float attackDuration = 1.2f;

        [Tooltip("Instante (desde o início do ataque) em que a janela de dano abre e o evento AttackHit é emitido.")]
        [Min(0f)][SerializeField] private float attackHitDelay = 0.5f;

        [Tooltip("Duração da janela de dano da hitbox, a partir de attackHitDelay.")]
        [Min(0.02f)][SerializeField] private float hitWindowDuration = 0.25f;

        [Tooltip("Tempo de espera entre o fim de um ataque e o início do seguinte.")]
        [Min(0f)][SerializeField] private float attackCooldown = 1.5f;

        // ---------------------------------------------------------------
        // VIDA E DANO
        // ---------------------------------------------------------------

        [Header("Vida e Dano")]
        [Tooltip("Vida máxima do Satanon.")]
        [Min(1f)][SerializeField] private float maxHealth = 100f;

        [Tooltip("Duração do estado Damage (reação ao dano).")]
        [Min(0f)][SerializeField] private float damageStaggerDuration = 0.5f;

        [Tooltip("Tempo mínimo entre duas reações ao dano. Dano recebido neste intervalo reduz a vida mas não reinicia a reação.")]
        [Min(0f)][SerializeField] private float damageReactionCooldown = 0.4f;

        // ---------------------------------------------------------------
        // ANIMATOR
        // ---------------------------------------------------------------

        [Header("Animator — Parâmetros")]
        [Tooltip("Valor enviado ao parâmetro Animation Speed (Float).")]
        [Min(0f)][SerializeField] private float animationSpeed = 1f;

        [Tooltip("Suavização do parâmetro Velocity, em segundos.")]
        [Min(0f)][SerializeField] private float velocityDampTime = 0.1f;

        [Tooltip("Velocidade mínima (unidades por segundo) para Moving ficar verdadeiro.")]
        [Min(0f)][SerializeField] private float movingThreshold = 0.1f;

        [Tooltip("Se ativo, Velocity vai de 0 a 1 (velocidade atual / velocidade de perseguição). Se inativo, envia a velocidade real em unidades por segundo.")]
        [SerializeField] private bool normalizeVelocity;

        [Header("Diagnóstico")]
        [Tooltip("Se ativo, escreve no Console as transições de estado, os valores enviados ao Animator e a distância ao alvo durante a perseguição.")]
        [SerializeField] private bool debugLogs;

        [Header("Animator — Cues por estado")]
        [SerializeField] private AnimatorCue idleCue = new AnimatorCue(0, -1, false);
        [SerializeField] private AnimatorCue detectionCue = new AnimatorCue(-1, -1, true);
        [SerializeField] private AnimatorCue chaseCue = new AnimatorCue(0, -1, false);
        [SerializeField] private AnimatorCue attackCue = new AnimatorCue(-1, -1, true);
        [SerializeField] private AnimatorCue damageCue = new AnimatorCue(-1, -1, true);
        [SerializeField] private AnimatorCue deathCue = new AnimatorCue(-1, -1, true);

        // ---------------------------------------------------------------
        // EVENTOS PÚBLICOS
        // ---------------------------------------------------------------

        /// <summary>Emitido no instante de impacto do ataque (ver attackHitDelay). O parâmetro é o alvo.</summary>
        public event Action<Transform> AttackHit;

        /// <summary>Emitido uma única vez quando o Satanon morre.</summary>
        public event Action Died;

        // ---------------------------------------------------------------
        // PROPRIEDADES PÚBLICAS
        // ---------------------------------------------------------------

        public AIState CurrentState => _state;
        public bool IsDead => _state == AIState.Death;
        public float CurrentHealth => _currentHealth;
        public float MaxHealth => maxHealth;

        // ---------------------------------------------------------------
        // CONSTANTES E HASHES
        // ---------------------------------------------------------------

        // O Satanon pára de andar a esta fração do alcance de ataque, para não ficar a tremer no limite.
        private const float StopDistanceFactor = 0.9f;

        private static readonly int MovingHash = Animator.StringToHash("Moving");
        private static readonly int AnimationSpeedHash = Animator.StringToHash("Animation Speed");
        private static readonly int VelocityHash = Animator.StringToHash("Velocity");
        private static readonly int JumpingHash = Animator.StringToHash("Jumping");
        private static readonly int ActionHash = Animator.StringToHash("Action");
        private static readonly int TriggerNumberHash = Animator.StringToHash("Trigger Number");
        private static readonly int TriggerHash = Animator.StringToHash("Trigger");

        // ---------------------------------------------------------------
        // ESTADO INTERNO
        // ---------------------------------------------------------------

        private AIState _state = AIState.Idle;
        private float _stateEnterTime;
        private float _currentHealth;

        private float _nextSenseTime;
        private float _nextAttackTime;
        private float _nextTargetSearchTime;
        private float _lastDamageReactionTime = -999f;
        private bool _attackHitRaised;
        private bool _tagWarningLogged;
        private float _nextDebugTime;

        // Intenção de movimento definida nos ticks (Update) e aplicada no FixedUpdate.
        private Vector3 _moveDirection;
        private Vector3 _lookDirection;

        // Cache do Animator (evita escritas repetidas e erros de parâmetros em falta)
        private bool _hasMoving, _hasAnimationSpeed, _hasVelocity, _hasJumping, _hasAction, _hasTriggerNumber, _hasTrigger;
        private bool? _movingCached;
        private int _jumpingCached = int.MinValue;
        private int _actionCached = int.MinValue;
        private int _triggerNumberCached = int.MinValue;
        private float _velocityWritten = float.NaN;
        private float _smoothedVelocity;
        private float _velocitySmoothRef;

        private bool HasTarget => target != null;

        // ---------------------------------------------------------------
        // CICLO DE VIDA
        // ---------------------------------------------------------------

        private void Reset()
        {
            animator = GetComponentInChildren<Animator>();
            body = GetComponent<Rigidbody>();
        }

        private void Awake()
        {
            if (body == null) body = GetComponent<Rigidbody>();
            if (animator == null) animator = GetComponentInChildren<Animator>();

            if (animator == null)
                Debug.LogWarning($"[{nameof(SatanonIA)}] Animator não encontrado em '{name}'. As animações não serão controladas.", this);

            _currentHealth = maxHealth;

            ConfigureBody();
            CacheAnimatorParameters();
            SetAnimationSpeed(animationSpeed);
            SetJumping(0);
        }

        private void Start()
        {
            TryResolveTarget();
            ChangeState(AIState.Idle);
        }

        private void Update()
        {
            if (_state == AIState.Death) return;

            switch (_state)
            {
                case AIState.Idle: TickIdle(); break;
                case AIState.Detection: TickDetection(); break;
                case AIState.Chase: TickChase(); break;
                case AIState.Attack: TickAttack(); break;
                case AIState.Damage: TickDamage(); break;
            }

            UpdateLocomotionAnimation();
        }

        private void FixedUpdate()
        {
            if (_state == AIState.Death) return;

            ApplyMovement();
            ApplyRotation();
        }

        private void OnValidate()
        {
            loseTargetRange = Mathf.Max(loseTargetRange, detectionRange);
            attackHitDelay = Mathf.Min(attackHitDelay, attackDuration);
            hitWindowDuration = Mathf.Min(hitWindowDuration, Mathf.Max(0.02f, attackDuration - attackHitDelay));
        }

        // ---------------------------------------------------------------
        // CONFIGURAÇÃO
        // ---------------------------------------------------------------

        private void ConfigureBody()
        {
            if (body == null) return;

            // Só roda em torno do eixo Y; a rotação é controlada por este script.
            body.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            body.maxDepenetrationVelocity = maxDepenetrationVelocity;
        }

        private void CacheAnimatorParameters()
        {
            _hasMoving = _hasAnimationSpeed = _hasVelocity = _hasJumping = false;
            _hasAction = _hasTriggerNumber = _hasTrigger = false;

            if (animator == null || animator.runtimeAnimatorController == null)
            {
                if (animator != null)
                    Debug.LogWarning($"[{nameof(SatanonIA)}] O Animator de '{name}' não tem Animator Controller atribuído.", this);
                return;
            }

            AnimatorControllerParameter[] parameters = animator.parameters;

            _hasMoving = HasParameter(parameters, MovingHash, AnimatorControllerParameterType.Bool, "Moving");
            _hasAnimationSpeed = HasParameter(parameters, AnimationSpeedHash, AnimatorControllerParameterType.Float, "Animation Speed");
            _hasVelocity = HasParameter(parameters, VelocityHash, AnimatorControllerParameterType.Float, "Velocity");
            _hasJumping = HasParameter(parameters, JumpingHash, AnimatorControllerParameterType.Int, "Jumping");
            _hasAction = HasParameter(parameters, ActionHash, AnimatorControllerParameterType.Int, "Action");
            _hasTriggerNumber = HasParameter(parameters, TriggerNumberHash, AnimatorControllerParameterType.Int, "Trigger Number");
            _hasTrigger = HasParameter(parameters, TriggerHash, AnimatorControllerParameterType.Trigger, "Trigger");
        }

        private bool HasParameter(AnimatorControllerParameter[] parameters, int hash, AnimatorControllerParameterType type, string parameterName)
        {
            for (int i = 0; i < parameters.Length; i++)
            {
                if (parameters[i].nameHash == hash && parameters[i].type == type)
                    return true;
            }

            Debug.LogWarning($"[{nameof(SatanonIA)}] Parâmetro '{parameterName}' ({type}) não existe no Animator de '{name}'.", this);
            return false;
        }

        // ---------------------------------------------------------------
        // MÁQUINA DE ESTADOS — TRANSIÇÕES
        // ---------------------------------------------------------------

        private void ChangeState(AIState next)
        {
            // Qualquer transição fecha a janela de dano (ex.: ataque interrompido por dano ou morte).
            CloseHitWindow();

            _state = next;
            _stateEnterTime = Time.time;

            if (debugLogs) Debug.Log($"[{nameof(SatanonIA)}] '{name}' → {next}", this);

            // Evita que um Trigger pendente do estado anterior dispare no novo estado.
            if (_hasTrigger) animator.ResetTrigger(TriggerHash);

            switch (next)
            {
                case AIState.Idle: EnterIdle(); break;
                case AIState.Detection: EnterDetection(); break;
                case AIState.Chase: EnterChase(); break;
                case AIState.Attack: EnterAttack(); break;
                case AIState.Damage: EnterDamage(); break;
                case AIState.Death: EnterDeath(); break;
            }
        }

        private void EnterIdle()
        {
            HaltMotion();
            ApplyCue(idleCue);
        }

        private void EnterDetection()
        {
            HaltMotion();
            ApplyCue(detectionCue);
        }

        private void EnterChase()
        {
            ApplyCue(chaseCue);
        }

        private void EnterAttack()
        {
            HaltMotion();
            _attackHitRaised = false;
            ApplyCue(attackCue);
        }

        private void EnterDamage()
        {
            HaltMotion();
            _lastDamageReactionTime = Time.time;
            ApplyCue(damageCue);
        }

        private void EnterDeath()
        {
            HaltMotion();

            if (body != null)
            {
                // Pára no plano XZ e impede que o corpo seja empurrado; a gravidade continua a atuar.
                Vector3 v = body.linearVelocity;
                body.linearVelocity = new Vector3(0f, Mathf.Min(v.y, 0f), 0f);
                body.constraints = RigidbodyConstraints.FreezePositionX
                                 | RigidbodyConstraints.FreezePositionZ
                                 | RigidbodyConstraints.FreezeRotation;
            }

            SetMoving(false);
            _smoothedVelocity = 0f;
            _velocitySmoothRef = 0f;
            WriteVelocity(0f);
            ApplyCue(deathCue);

            Died?.Invoke();
        }

        // ---------------------------------------------------------------
        // MÁQUINA DE ESTADOS — TICKS
        // ---------------------------------------------------------------

        private void TickIdle()
        {
            if (Time.time < _nextSenseTime) return;
            _nextSenseTime = Time.time + senseInterval;

            if (!TryResolveTarget()) return;

            if (CanDetectTarget())
                ChangeState(AIState.Detection);
        }

        private void TickDetection()
        {
            if (!HasTarget)
            {
                ChangeState(AIState.Idle);
                return;
            }

            _lookDirection = FlatDirectionToTarget();

            if (Time.time - _stateEnterTime >= detectionDuration)
                ChangeState(AIState.Chase);
        }

        private void TickChase()
        {
            if (!HasTarget)
            {
                ChangeState(AIState.Idle);
                return;
            }

            float sqrDistance = SqrDistanceFlat(transform.position, target.position);

            if (debugLogs && Time.time >= _nextDebugTime)
            {
                _nextDebugTime = Time.time + 0.5f;
                Debug.Log($"[{nameof(SatanonIA)}] Chase: distância {Mathf.Sqrt(sqrDistance):F2} | attackRange {attackRange:F2} | cooldown restante {Mathf.Max(0f, _nextAttackTime - Time.time):F2}s", this);
            }

            if (sqrDistance > loseTargetRange * loseTargetRange)
            {
                ChangeState(AIState.Idle);
                return;
            }

            Vector3 direction = FlatDirectionToTarget();
            float stopDistance = attackRange * StopDistanceFactor;

            _lookDirection = direction;
            _moveDirection = sqrDistance > stopDistance * stopDistance ? direction : Vector3.zero;

            if (sqrDistance <= attackRange * attackRange && Time.time >= _nextAttackTime)
                ChangeState(AIState.Attack);
        }

        private void TickAttack()
        {
            float elapsed = Time.time - _stateEnterTime;

            if (!_attackHitRaised)
            {
                _lookDirection = FlatDirectionToTarget();

                if (elapsed >= attackHitDelay)
                {
                    _attackHitRaised = true;
                    _lookDirection = Vector3.zero;

                    if (debugLogs)
                        Debug.Log($"[{nameof(SatanonIA)}] Janela de dano aberta (hitbox atribuída: {weaponHitbox != null})", this);

                    if (weaponHitbox != null) weaponHitbox.BeginSwing();
                    AttackHit?.Invoke(target);
                }
            }
            else if (elapsed >= attackHitDelay + hitWindowDuration)
            {
                CloseHitWindow();
            }

            if (elapsed >= attackDuration)
            {
                _nextAttackTime = Time.time + attackCooldown;
                ChangeState(AIState.Chase);
            }
        }

        private void CloseHitWindow()
        {
            if (weaponHitbox != null) weaponHitbox.EndSwing();
        }

        private void TickDamage()
        {
            if (Time.time - _stateEnterTime < damageStaggerDuration) return;

            // Ao ser atingido, o Satanon passa a perseguir o alvo (o Chase volta ao Idle se estiver demasiado longe).
            ChangeState(HasTarget ? AIState.Chase : AIState.Idle);
        }

        // ---------------------------------------------------------------
        // API PÚBLICA
        // ---------------------------------------------------------------

        /// <summary>Aplica dano ao Satanon. Mata-o se a vida chegar a zero.</summary>
        public void TakeDamage(float amount)
        {
            if (IsDead || amount <= 0f) return;

            _currentHealth = Mathf.Max(0f, _currentHealth - amount);

            if (_currentHealth <= 0f)
            {
                Kill();
                return;
            }

            if (Time.time - _lastDamageReactionTime >= damageReactionCooldown)
                ChangeState(AIState.Damage);
        }

        /// <summary>Mata o Satanon imediatamente.</summary>
        public void Kill()
        {
            if (IsDead) return;

            _currentHealth = 0f;
            ChangeState(AIState.Death);
        }

        /// <summary>Define o alvo a perseguir em tempo de execução.</summary>
        public void SetTarget(Transform newTarget)
        {
            target = newTarget;
        }

        /// <summary>Controla o parâmetro Jumping. O Satanon não salta por si; fica disponível para uso futuro.</summary>
        public void SetJumping(int value)
        {
            if (!_hasJumping || _jumpingCached == value) return;

            _jumpingCached = value;
            animator.SetInteger(JumpingHash, value);
        }

        /// <summary>Controla o parâmetro Animation Speed.</summary>
        public void SetAnimationSpeed(float value)
        {
            animationSpeed = Mathf.Max(0f, value);

            if (_hasAnimationSpeed)
                animator.SetFloat(AnimationSpeedHash, animationSpeed);
        }

        // ---------------------------------------------------------------
        // DETEÇÃO E ALVO
        // ---------------------------------------------------------------

        private bool TryResolveTarget()
        {
            if (target != null) return true;
            if (string.IsNullOrEmpty(fallbackTargetTag)) return false;
            if (Time.time < _nextTargetSearchTime) return false;

            _nextTargetSearchTime = Time.time + 1f;

            try
            {
                GameObject found = GameObject.FindGameObjectWithTag(fallbackTargetTag);
                if (found != null) target = found.transform;
            }
            catch (UnityException)
            {
                if (!_tagWarningLogged)
                {
                    _tagWarningLogged = true;
                    Debug.LogWarning($"[{nameof(SatanonIA)}] A tag '{fallbackTargetTag}' não existe. Atribua o alvo no Inspector.", this);
                }
            }

            return target != null;
        }

        private bool CanDetectTarget()
        {
            if (!HasTarget) return false;

            Vector3 toTarget = target.position - transform.position;
            toTarget.y = 0f;

            float sqrDistance = toTarget.sqrMagnitude;
            if (sqrDistance > detectionRange * detectionRange) return false;

            if (fieldOfView < 359.9f && sqrDistance > 0.0001f)
            {
                float angle = Vector3.Angle(transform.forward, toTarget);
                if (angle > fieldOfView * 0.5f) return false;
            }

            return !requireLineOfSight || HasLineOfSight();
        }

        private bool HasLineOfSight()
        {
            Vector3 origin = transform.position + Vector3.up * eyeHeight;
            Vector3 destination = target.position + Vector3.up * targetHeight;
            Vector3 direction = destination - origin;
            float distance = direction.magnitude;

            if (distance <= 0.001f) return true;

            return !Physics.Raycast(origin, direction / distance, distance, obstacleMask, QueryTriggerInteraction.Ignore);
        }

        private Vector3 FlatDirectionToTarget()
        {
            if (!HasTarget) return Vector3.zero;

            Vector3 direction = target.position - transform.position;
            direction.y = 0f;

            return direction.sqrMagnitude > 0.0001f ? direction.normalized : Vector3.zero;
        }

        private static float SqrDistanceFlat(Vector3 a, Vector3 b)
        {
            float dx = a.x - b.x;
            float dz = a.z - b.z;
            return dx * dx + dz * dz;
        }

        // ---------------------------------------------------------------
        // MOVIMENTO (Rigidbody)
        // ---------------------------------------------------------------

        private void HaltMotion()
        {
            _moveDirection = Vector3.zero;
            _lookDirection = Vector3.zero;
        }

        private void ApplyMovement()
        {
            if (body == null) return;

            Vector3 current = body.linearVelocity;
            Vector3 horizontal = new Vector3(current.x, 0f, current.z);
            Vector3 desired = _moveDirection * chaseSpeed;

            horizontal = Vector3.MoveTowards(horizontal, desired, acceleration * Time.fixedDeltaTime);

            // Mantém a componente vertical (gravidade) intacta; corta impulsos ascendentes
            // de despenetração para o corpo não 'saltar' ao colidir com outros objetos.
            body.linearVelocity = new Vector3(horizontal.x, Mathf.Min(current.y, 0f), horizontal.z);
        }

        private void ApplyRotation()
        {
            if (body == null || _lookDirection.sqrMagnitude < 0.0001f) return;

            Quaternion look = Quaternion.LookRotation(_lookDirection);
            body.MoveRotation(Quaternion.RotateTowards(body.rotation, look, turnSpeed * Time.fixedDeltaTime));
        }

        // ---------------------------------------------------------------
        // ANIMATOR
        // ---------------------------------------------------------------

        private void UpdateLocomotionAnimation()
        {
            float speed = 0f;

            if (body != null)
            {
                Vector3 v = body.linearVelocity;
                speed = Mathf.Sqrt(v.x * v.x + v.z * v.z);
            }

            SetMoving(speed > movingThreshold);

            float desiredVelocity = normalizeVelocity && chaseSpeed > 0.001f ? speed / chaseSpeed : speed;
            _smoothedVelocity = Mathf.SmoothDamp(_smoothedVelocity, desiredVelocity, ref _velocitySmoothRef, velocityDampTime);

            if (desiredVelocity <= 0.0001f && _smoothedVelocity < 0.01f)
                _smoothedVelocity = 0f;

            WriteVelocity(_smoothedVelocity);
        }

        private void ApplyCue(AnimatorCue cue)
        {
            if (animator == null || cue == null) return;

            if (debugLogs)
                Debug.Log($"[{nameof(SatanonIA)}] Cue ({_state}): Action={cue.action}, Trigger Number={cue.triggerNumber}, Trigger={cue.fireTrigger} (-1 = não alterado)", this);

            if (cue.action >= 0) SetAction(cue.action);
            if (cue.triggerNumber >= 0) SetTriggerNumber(cue.triggerNumber);
            if (cue.fireTrigger && _hasTrigger) animator.SetTrigger(TriggerHash);
        }

        private void SetMoving(bool value)
        {
            if (!_hasMoving || _movingCached == value) return;

            _movingCached = value;
            animator.SetBool(MovingHash, value);
        }

        private void SetAction(int value)
        {
            if (!_hasAction || _actionCached == value) return;

            _actionCached = value;
            animator.SetInteger(ActionHash, value);
        }

        private void SetTriggerNumber(int value)
        {
            if (!_hasTriggerNumber || _triggerNumberCached == value) return;

            _triggerNumberCached = value;
            animator.SetInteger(TriggerNumberHash, value);
        }

        private void WriteVelocity(float value)
        {
            if (!_hasVelocity || Mathf.Abs(value - _velocityWritten) < 0.001f) return;

            _velocityWritten = value;
            animator.SetFloat(VelocityHash, value);
        }

        // ---------------------------------------------------------------
        // GIZMOS
        // ---------------------------------------------------------------

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(transform.position, detectionRange);

            Gizmos.color = Color.gray;
            Gizmos.DrawWireSphere(transform.position, loseTargetRange);

            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(transform.position, attackRange);
        }
    }
} 