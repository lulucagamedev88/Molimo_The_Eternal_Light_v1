using System;
using System.Collections.Generic;
using UnityEngine;

namespace MolimoByLulucaGameDev
{
    /// <summary>
    /// CLASH — colisão SIMULTÂNEA de espadas entre o Player e um enemy.
    ///
    /// Colocar num OBJECTO VAZIO na cena (ex.: "SwordClash_Manager"). Este objecto não
    /// precisa de Collider: o Unity não entrega callbacks de trigger a quem não tem
    /// Collider, por isso o manager adiciona automaticamente um SwordClashRelay leve aos
    /// Colliders trigger de TODAS as armas registadas (WeaponHitBox do Player +
    /// EnemyWeaponHitbox de cada enemy) — incluindo enemies que apareçam depois
    /// (re-scan periódico).
    ///
    /// Quando uma espada toca na outra com as DUAS janelas de ataque activas
    /// (ambos a meio do golpe), dispara o CLASH:
    ///   1) SOM de Clash (SoundData[], Element + para variar) no ponto de impacto;
    ///   2) RECUE ligeiro em ambos (IKnockbackReceiver quando existe — ex.: enemies;
    ///      push direto no Rigidbody como fallback — ex.: Player);
    ///   3) REVERSE lento das animações de ataque de ambos (animator.speed negativo
    ///     durante Rewind Duration — dá peso ao impacto das espadas).
    ///
    /// Requisitos: as layers das duas armas têm de colidir na Physics Matrix
    /// (Weapon × EnemySword já colidem neste projeto) e pelo menos um dos dois
    /// objetos precisa de Rigidbody (o Player e os enemies já têm).
    /// </summary>
    [DisallowMultipleComponent]
    public class SwordClashController : MonoBehaviour
    {
        // ---------------------------------------------------------------
        // CONFIGURAÇÃO
        // ---------------------------------------------------------------

        [Header("Som do Clash (Element +)")]
        [Tooltip("Variações de som do Clash. Uma é escolhida ao acaso em cada impacto.")]
        [SerializeField] private SoundData[] clashSounds;

        [Tooltip("Container dos SFX. Vazio = cria 'SwordClash_SFX' sob este objecto.")]
        [SerializeField] private Transform sfxContainer;

        [Header("Recuo (Knockback)")]
        [Tooltip("Distância do recuo quando o lado tem KnockbackReceiver (ex.: enemies).")]
        [SerializeField, Min(0f)] private float clashKnockbackDistance = 0.8f;

        [Tooltip("Velocidade do push direto no Rigidbody quando o lado NÃO tem KnockbackReceiver (ex.: Player).")]
        [SerializeField, Min(0f)] private float directPushSpeed = 2.5f;

        [Tooltip("Duração do push direto (segundos). Aplicado em cada frame de física, só no plano XZ.")]
        [SerializeField, Min(0f)] private float directPushDuration = 0.12f;

        [Header("Reverse Animation")]
        [Tooltip("Duração do reverse lento das animações de ataque (segundos).")]
        [SerializeField, Min(0f)] private float rewindDuration = 0.35f;

        [Tooltip("Velocidade do reverse (0.5 = metade da velocidade normal — lento, dá peso ao impacto).")]
        [SerializeField, Range(0.05f, 1f)] private float rewindSpeed = 0.5f;

        [Header("Regras do Clash")]
        [Tooltip("Só faz Clash se as DUAS janelas de ataque estiverem activas (golpes simultâneos).")]
        [SerializeField] private bool requireBothAttacking = true;

        [Tooltip("Intervalo mínimo entre Clashes (segundos). Evita disparar em todas as frames de sobreposição.")]
        [SerializeField, Min(0f)] private float clashCooldown = 0.5f;

        [Header("Registo de Armas")]
        [Tooltip("Intervalo do re-scan da cena para apanhar novos enemies (segundos). 0 = só no Start.")]
        [SerializeField, Min(0f)] private float rescanInterval = 2f;

        [Header("Debug")]
        [SerializeField] private bool debugLogs = false;

        // ---------------------------------------------------------------
        // EVENTOS
        // ---------------------------------------------------------------

        /// <summary>Emitido em cada Clash. Parâmetro: ponto de impacto aproximado.</summary>
        public event Action<Vector3> Clashed;

        // ---------------------------------------------------------------
        // ESTADO INTERNO
        // ---------------------------------------------------------------

        private SFXPool _sfxPool;
        private float _lastClashTime = -Mathf.Infinity;
        private float _nextRescanTime;

        // Reverse lento das animações (re-assert em Update para não ser sobrescrito
        // pelos controllers, e restauro no fim da janela).
        private struct AnimRewind
        {
            public Animator animator;
            public float endTime;
        }

        private readonly List<AnimRewind> _rewinds = new List<AnimRewind>();

        // Push direto no Rigidbody para lados sem KnockbackReceiver (ex.: Player).
        private struct DirectPush
        {
            public Rigidbody body;
            public Vector3 direction;
            public float speed;
            public float endTime;
        }

        private readonly List<DirectPush> _pushes = new List<DirectPush>();

        // ---------------------------------------------------------------
        // CICLO DE VIDA
        // ---------------------------------------------------------------

        private void Start()
        {
            BindAllWeapons();
            _nextRescanTime = rescanInterval > 0f ? Time.time + rescanInterval : float.PositiveInfinity;
        }

        private void Update()
        {
            if (rescanInterval > 0f && Time.time >= _nextRescanTime)
            {
                BindAllWeapons();
                _nextRescanTime = Time.time + rescanInterval;
            }

            ProcessRewinds();
        }

        private void FixedUpdate()
        {
            ProcessDirectPushes();
        }

        // ---------------------------------------------------------------
        // REGISTO DAS ARMAS (relays automáticos)
        // ---------------------------------------------------------------

        /// <summary>Re-escaneia a cena e liga relays a todas as armas ainda não registadas.</summary>
        public void BindAllWeapons()
        {
            int bound = 0;

            WeaponHitBox[] playerWeapons =
                FindObjectsByType<WeaponHitBox>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            for (int i = 0; i < playerWeapons.Length; i++)
                bound += BindWeapon(playerWeapons[i], SwordClashRelay.ClashSide.Player);

            EnemyWeaponHitbox[] enemyWeapons =
                FindObjectsByType<EnemyWeaponHitbox>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            for (int i = 0; i < enemyWeapons.Length; i++)
                bound += BindWeapon(enemyWeapons[i], SwordClashRelay.ClashSide.Enemy);

            if (debugLogs && bound > 0)
                Debug.Log($"[{nameof(SwordClashController)}] {bound} colliders de armas registados para o Clash.", this);
        }

        private int BindWeapon(Component weapon, SwordClashRelay.ClashSide side)
        {
            if (weapon == null) return 0;

            Collider[] colliders = weapon.GetComponentsInChildren<Collider>();
            int bound = 0;

            for (int i = 0; i < colliders.Length; i++)
            {
                Collider c = colliders[i];
                if (c == null || !c.isTrigger) continue;

                SwordClashRelay relay = c.GetComponent<SwordClashRelay>();
                if (relay == null)
                    relay = c.gameObject.AddComponent<SwordClashRelay>();

                relay.Bind(this, side);
                bound++;
            }

            return bound;
        }

        // ---------------------------------------------------------------
        // DETECÇÃO DO CLASH
        // ---------------------------------------------------------------

        /// <summary>Chamado pelos SwordClashRelay quando um collider de arma toca noutro collider.</summary>
        public void ReportWeaponContact(GameObject selfWeapon, SwordClashRelay.ClashSide selfSide, Collider other)
        {
            if (other == null) return;
            if (Time.time - _lastClashTime < clashCooldown) return;

            // Determinar o lado do OUTRO collider (pode não ter relay — ex.: corpo).
            SwordClashRelay.ClashSide otherSide;
            if (other.GetComponentInParent<WeaponHitBox>() != null)
                otherSide = SwordClashRelay.ClashSide.Player;
            else if (other.GetComponentInParent<EnemyWeaponHitbox>() != null)
                otherSide = SwordClashRelay.ClashSide.Enemy;
            else
                return; // tocou noutro objecto qualquer (escudo, parede, corpo) — não é Clash de espadas.

            if (otherSide == selfSide) return;

            GameObject playerWeaponGo = selfSide == SwordClashRelay.ClashSide.Player ? selfWeapon : other.gameObject;
            GameObject enemyWeaponGo = selfSide == SwordClashRelay.ClashSide.Enemy ? selfWeapon : other.gameObject;

            WeaponHitBox playerHit = playerWeaponGo.GetComponentInParent<WeaponHitBox>();
            EnemyWeaponHitbox enemyHit = enemyWeaponGo.GetComponentInParent<EnemyWeaponHitbox>();
            if (playerHit == null || enemyHit == null) return;

            // Clash = os DOIS a meio do golpe (janelas de ataque activas em simultâneo).
            if (requireBothAttacking && !(playerHit.IsHitWindowActive && enemyHit.IsActive))
            {
                if (debugLogs)
                    Debug.Log($"[{nameof(SwordClashController)}] Contacto espada↔espada mas não é simultâneo " +
                              $"(PlayerActive={playerHit.IsHitWindowActive}, EnemyActive={enemyHit.IsActive}).", this);
                return;
            }

            Collider selfCollider = selfWeapon.GetComponent<Collider>();
            Vector3 clashPoint = selfCollider != null
                ? (selfCollider.bounds.center + other.bounds.center) * 0.5f
                : (playerWeaponGo.transform.position + enemyWeaponGo.transform.position) * 0.5f;

            TriggerClash(playerHit, enemyHit, clashPoint);
        }

        // ---------------------------------------------------------------
        // EFEITOS DO CLASH
        // ---------------------------------------------------------------

        private void TriggerClash(WeaponHitBox playerHit, EnemyWeaponHitbox enemyHit, Vector3 clashPoint)
        {
            _lastClashTime = Time.time;

            // 1) SOM do Clash (Element + para variar).
            PlayClashSound(clashPoint);

            // 2) RECUE ligeiro em ambos (cada um é empurrado para longe do outro).
            //    Direção calculada entre os CORPOS (raiz de cada personagem), não as espadas.
            Vector3 playerPos = playerHit.transform.root.position;
            Vector3 enemyPos = enemyHit.transform.root.position;

            Vector3 awayFromEnemy = FlatDirection(enemyPos, playerPos);
            Vector3 awayFromPlayer = -awayFromEnemy;

            ApplyRecoil(playerHit.transform.root, awayFromEnemy);
            ApplyRecoil(enemyHit.transform.root, awayFromPlayer);

            // 3) REVERSE lento das animações de ataque de ambos.
            StartRewind(playerHit.GetComponentInParent<Animator>());
            StartRewind(enemyHit.GetComponentInParent<Animator>());

            if (debugLogs)
                Debug.Log($"[{nameof(SwordClashController)}] CLASH em {clashPoint}!", this);

            Clashed?.Invoke(clashPoint);
        }

        private void ApplyRecoil(Transform characterRoot, Vector3 direction)
        {
            if (characterRoot == null || direction == Vector3.zero) return;

            // Preferência: KnockbackReceiver existente (enemies — integra com o physics lock).
            IKnockbackReceiver receiver = characterRoot.GetComponentInParent<IKnockbackReceiver>();
            if (receiver != null)
            {
                receiver.ApplyKnockback(direction, clashKnockbackDistance, 0f);
                return;
            }

            // Fallback: push direto no Rigidbody (ex.: Player), só no plano XZ
            // (não toca no Y — padrão anti-hopping).
            Rigidbody body = characterRoot.GetComponent<Rigidbody>();
            if (body == null) body = characterRoot.GetComponentInChildren<Rigidbody>();
            if (body == null) return;

            _pushes.Add(new DirectPush
            {
                body = body,
                direction = direction,
                speed = directPushSpeed,
                endTime = Time.time + directPushDuration
            });
        }

        private void StartRewind(Animator animator)
        {
            if (animator == null || rewindDuration <= 0f) return;

            // Já em reverse? Só prolonga a janela.
            for (int i = 0; i < _rewinds.Count; i++)
            {
                if (_rewinds[i].animator == animator)
                {
                    AnimRewind updated = _rewinds[i];
                    updated.endTime = Time.time + rewindDuration;
                    _rewinds[i] = updated;
                    return;
                }
            }

            _rewinds.Add(new AnimRewind
            {
                animator = animator,
                endTime = Time.time + rewindDuration
            });

            animator.speed = -rewindSpeed;
        }

        private void ProcessRewinds()
        {
            for (int i = _rewinds.Count - 1; i >= 0; i--)
            {
                AnimRewind rewind = _rewinds[i];

                if (rewind.animator == null)
                {
                    _rewinds.RemoveAt(i);
                    continue;
                }

                if (Time.time >= rewind.endTime)
                {
                    // Fim do reverse: devolve a velocidade normal.
                    rewind.animator.speed = 1f;
                    _rewinds.RemoveAt(i);
                }
                else
                {
                    // Re-assert: os controllers podem escrever animator.speed a meio.
                    rewind.animator.speed = -rewindSpeed;
                }
            }
        }

        private void ProcessDirectPushes()
        {
            for (int i = _pushes.Count - 1; i >= 0; i--)
            {
                DirectPush push = _pushes[i];

                if (push.body == null || Time.time >= push.endTime)
                {
                    _pushes.RemoveAt(i);
                    continue;
                }

                // VelocityChange só no plano XZ — não interfere com a gravidade (anti-hopping).
                push.body.AddForce(new Vector3(push.direction.x, 0f, push.direction.z) * push.speed,
                    ForceMode.VelocityChange);
            }
        }

        // ---------------------------------------------------------------
        // SOM
        // ---------------------------------------------------------------

        private void PlayClashSound(Vector3 position)
        {
            if (clashSounds == null || clashSounds.Length == 0)
            {
                if (debugLogs)
                    Debug.LogWarning($"[{nameof(SwordClashController)}] Clash sem som — preencher 'Clash Sounds' (Element +).", this);
                return;
            }

            // UnityEngine.Random qualificado: o 'using System;' (para o evento Action) traz o
            // System.Random e criava ambiguidade (erro CS0104).
            SoundData soundData = clashSounds[UnityEngine.Random.Range(0, clashSounds.Length)];
            if (soundData == null || soundData.GetClip() == null) return;

            EnsureSFXPool();
            if (_sfxPool == null) return;

            _sfxPool.Play(soundData, position);
        }

        private void EnsureSFXPool()
        {
            if (_sfxPool != null) return;

            if (sfxContainer == null)
            {
                GameObject go = new GameObject("SwordClash_SFX");
                go.transform.SetParent(transform, false);
                sfxContainer = go.transform;
            }

            _sfxPool = SFXPool.GetOrCreate(sfxContainer);
        }

        // ---------------------------------------------------------------
        // INTERNO
        // ---------------------------------------------------------------

        private static Vector3 FlatDirection(Vector3 from, Vector3 to)
        {
            Vector3 dir = to - from;
            dir.y = 0f;
            return dir.sqrMagnitude > 0.0001f ? dir.normalized : Vector3.back;
        }
    }
}
