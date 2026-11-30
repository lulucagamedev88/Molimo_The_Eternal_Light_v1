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
    ///   2) REVERSE lento das animações de ataque de ambos — feito por SCRUB MANUAL do
    ///     tempo do estado (Animator.Play com normalizedTime decrescente), porque o
    ///     Unity NÃO suporta animator.speed negativo (congela a animação).
    ///
    /// O reverse anda FRAME A FRAME alinhado ao frame rate das animações
    /// (Animation Frame Rate = 12 ou 24 neste projeto) e à velocidade de playback
    /// (Reverse Speed = 0.5 → reverse a metade da velocidade normal, lento, com peso).
    /// Quando o normalizedTime chega a 0 (frame inicial do golpe), a pose fica
    /// retida até terminar a janela de reverse e depois a animação retoma o curso normal.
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

        [Header("Reverse Animation (scrub manual)")]
        [Tooltip("Frame rate das animações de ataque (este projeto usa 12 ou 24 fps). " +
                 "O reverse anda de frame em frame deste rate — dá o look pixel art.")]
        [SerializeField, Min(1f)] private float animationFrameRate = 12f;

        [Tooltip("Velocidade do reverse em relação à velocidade normal de playback. " +
                 "0.5 = reverse a metade da velocidade (lento, dá peso ao impacto das espadas).")]
        [SerializeField, Range(0.05f, 1f)] private float reverseSpeed = 0.5f;

        [Tooltip("Duração da janela de reverse (segundos). Depois a animação retoma o curso normal.")]
        [SerializeField, Min(0f)] private float rewindDuration = 0.35f;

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

        // Reverse por scrub manual: o Unity não suporta animator.speed negativo (congela),
        // por isso o tempo do estado é re-escrito a cada frame (Animator.Play com
        // normalizedTime decrescente, andando de frame em frame da animação).
        private struct AnimRewind
        {
            public Animator animator;
            public int stateHash;         // fullPathHash do estado de ataque em curso no momento do Clash
            public float clipLength;      // duração do clip do estado (segundos)
            public float normalizedTime;  // tempo atual do reverse (0..1, parte fracionária)
            public float frameStep;       // normalizedTime de UMA frame da animação (1/fps)/clipLength
            public float stepTimer;       // acumulador de tempo real entre frames de reverse
            public float endTime;         // fim da janela de reverse
        }

        private readonly List<AnimRewind> _rewinds = new List<AnimRewind>();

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

            // 2) REVERSE lento das animações de ataque de ambos (scrub manual, frame a frame).
            StartRewind(playerHit.GetComponentInParent<Animator>());
            StartRewind(enemyHit.GetComponentInParent<Animator>());

            if (debugLogs)
                Debug.Log($"[{nameof(SwordClashController)}] CLASH em {clashPoint}!", this);

            Clashed?.Invoke(clashPoint);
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

            // Captura o estado de ataque EM CURSO no momento do Clash.
            AnimatorStateInfo state = animator.GetCurrentAnimatorStateInfo(0);
            if (state.length <= 0f) return;

            // Parte fracionária do normalizedTime (ignora o contador de loops).
            float normalizedTime = state.normalizedTime - Mathf.Floor(state.normalizedTime);

            // UMA frame da animação em normalizedTime: (1/fps) segundos de clip / duração.
            float frameStep = (1f / animationFrameRate) / state.length;

            _rewinds.Add(new AnimRewind
            {
                animator = animator,
                stateHash = state.fullPathHash,
                clipLength = state.length,
                normalizedTime = normalizedTime,
                frameStep = frameStep,
                stepTimer = 0f,
                endTime = Time.time + rewindDuration
            });
        }

        // Scrub manual do reverse — corre em Update para sobrepor-se ao playback normal
        // (a cada frame o Animator avança; nós re-escrevemos o tempo para trás).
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
                    // Fim da janela: a animação retoma o curso normal do sítio onde ficou.
                    _rewinds.RemoveAt(i);
                    continue;
                }

                // Passos de reverse alinhados ao frame rate real da animação:
                // reverseSpeed = fração da velocidade normal → passos de reverse por segundo
                // de tempo REAL = animationFrameRate * reverseSpeed.
                rewind.stepTimer += Time.deltaTime;
                float stepInterval = 1f / (animationFrameRate * reverseSpeed);

                bool reachedStart = rewind.normalizedTime <= 0f;

                while (!reachedStart && rewind.stepTimer >= stepInterval)
                {
                    rewind.stepTimer -= stepInterval;
                    rewind.normalizedTime -= rewind.frameStep;

                    if (rewind.normalizedTime <= 0f)
                    {
                        rewind.normalizedTime = 0f;
                        reachedStart = true;
                    }
                }

                // Re-escreve o tempo do estado (scrub). Quando chega à frame inicial,
                // a pose fica RETIDA até terminar a janela — dá o "peso" do impacto.
                rewind.animator.Play(rewind.stateHash, 0, rewind.normalizedTime);

                _rewinds[i] = rewind;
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
    }
}
