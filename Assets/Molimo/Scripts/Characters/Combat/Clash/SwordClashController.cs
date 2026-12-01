using System;
using System.Collections;
using System.Collections.Generic;
using Unity.Cinemachine;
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
    ///   2) TRIGGER de animação "Clash" em AMBOS os Animators (Player + enemy) —
    ///     cada Animator tem um estado de Clash com a animação de recuo/reverse
    ///     (os braços/espadas voltam para trás após o impacto), criado no Editor.
    ///
    /// O nome do Trigger é configurável (default "Clash") e tem de ser igual nos dois
    /// Animators. Os estados de Clash terminam por Exit Time para Idle/Move — os
    /// controllers não precisam de saber nada sobre o Clash.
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

        [Header("Animação do Clash")]
        [Tooltip("Nome do TRIGGER de animação de Clash — igual nos Animators do Player e dos enemies. " +
                 "Cada Animator precisa de um estado de Clash com a animação de recuo das espadas " +
                 "(transição: estados de ataque → Clash quando o Trigger dispara; Clash → Idle/Move por Exit Time).")]
        [SerializeField] private string clashTriggerName = "Clash";

        [Tooltip("Nome do STATE de Clash no Animator do Player (ex.: K_Clash_01). Usado pelo watchdog " +
                 "que garante que o Clash toca DE IMEDIATO e desarma o trigger se não for consumido.")]
        [SerializeField] private string playerClashStateName = "K_Clash_01";

        [Tooltip("Nome do STATE de Clash no Animator dos enemies (ex.: Sat_Clash).")]
        [SerializeField] private string enemyClashStateName = "Sat_Clash";

        [Header("VFX do Clash (Element +)")]
        [Tooltip("Particle Systems de faíscas (Sparks) tocados em cada Clash. Cada Clash faz " +
                 "Stop (não acumular/loop) + Play, no ponto de impacto.")]
        [SerializeField] private ParticleSystem[] clashVFX;

        [Tooltip("Move o Particle System para o ponto de impacto ao tocar (desligue se o VFX " +
                 "estiver preso a um osso da espada e quiseres que fique lá).")]
        [SerializeField] private bool moveVFXToImpactPoint = true;

        [Header("Camera Shake (Cinemachine Impulse)")]
        [Tooltip("Componente CinemachineImpulseSource (neste objecto ou num filho). O tremor é " +
                 "gerado NO PONTO DE IMPACTO do Clash (GenerateImpulseAt), por isso a câmara " +
                 "sente o shake de acordo com a distância real ao impacto. Vazio = resolvido " +
                 "automaticamente; a câmara ativa precisa de um CinemachineImpulseListener.")]
        [SerializeField] private CinemachineImpulseSource impulseSource;

        [Tooltip("Força do tremor de câmara no Clash (multiplica a velocidade do impulso; " +
                 "a forma/duração configuram no próprio CinemachineImpulseSource).")]
        [SerializeField, Min(0f)] private float clashShakeStrength = 1f;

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
        private int _clashTriggerHash;

        // ---------------------------------------------------------------
        // CICLO DE VIDA
        // ---------------------------------------------------------------

        private void Awake()
        {
            _clashTriggerHash = Animator.StringToHash(clashTriggerName);
            if (impulseSource == null) impulseSource = GetComponent<CinemachineImpulseSource>();
            if (impulseSource == null) impulseSource = GetComponentInChildren<CinemachineImpulseSource>();
        }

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
        }

        // ---------------------------------------------------------------
        // REGISTO DAS ARMAS (relays automáticos)
        // ---------------------------------------------------------------

        /// <summary>Re-escaneia a cena e liga relays a todas as armas ainda não registadas.</summary>
        public void BindAllWeapons()
        {
            int bound = 0;

            WeaponHitBox[] playerWeapons =
                FindObjectsByType<WeaponHitBox>(FindObjectsInactive.Exclude);
            for (int i = 0; i < playerWeapons.Length; i++)
                bound += BindWeapon(playerWeapons[i], SwordClashRelay.ClashSide.Player);

            EnemyWeaponHitbox[] enemyWeapons =
                FindObjectsByType<EnemyWeaponHitbox>(FindObjectsInactive.Exclude);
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

            // 1.1) VFX de faíscas + tremor de câmara no ponto de impacto.
            PlayClashVFX(clashPoint);
            PlayClashShake(clashPoint);

            // 2) TRIGGER de animação de Clash em ambos os Animators — cada Animator
            //    transita para o seu estado de Clash (recuo/reverse das espadas).
            //    Nota: se o Animator ainda não tiver o Trigger/estado, o SetTrigger é
            //    simplesmente ignorado (sem erros) — o Clash fica só com o som.
            PlayClashReaction(playerHit.GetComponentInParent<Animator>(), playerClashStateName, playerHit, enemyHit);
            PlayClashReaction(enemyHit.GetComponentInParent<Animator>(), enemyClashStateName, playerHit, enemyHit);

            // 3) INTERROMPER o ataque em CÓDIGO em ambos os lados (IClashInterruptible).
            //    O Clash interrompe a animação, mas os locks de movimento/física e os
            //    timers do ataque continuavam a correr até ao fim do golpe original —
            //    o personagem ficava parado em idle (vulnerável) depois do Clash.
            playerHit.GetComponentInParent<IClashInterruptible>()?.InterruptAttack();
            enemyHit.GetComponentInParent<IClashInterruptible>()?.InterruptAttack();

            if (debugLogs)
                Debug.Log($"[{nameof(SwordClashController)}] CLASH em {clashPoint}!", this);

            Clashed?.Invoke(clashPoint);
        }

        private void PlayClashReaction(Animator animator, string clashStateName,
                                       WeaponHitBox playerHit, EnemyWeaponHitbox enemyHit)
        {
            if (animator == null) return;
            animator.SetTrigger(_clashTriggerHash);
            StartCoroutine(ClashWatchdog(animator, clashStateName, playerHit, enemyHit));
        }

        // Se o Animator estiver no meio de outra transição não-interrompível, o Trigger pode
        // não ser consumido: fica ARMADO e o Clash só acontecia no PRÓXIMO ataque (por isso o
        // som tocava e o Clash aparecia só depois). O watchdog desarma o trigger e força o
        // state de Clash se os dois ainda estiverem a meio do golpe.
        private IEnumerator ClashWatchdog(Animator animator, string clashStateName,
                                          WeaponHitBox playerHit, EnemyWeaponHitbox enemyHit)
        {
            yield return null;
            yield return null;

            if (animator == null || string.IsNullOrEmpty(clashStateName)) yield break;
            int clashStateHash = Animator.StringToHash(clashStateName);

            AnimatorStateInfo current = animator.GetCurrentAnimatorStateInfo(0);
            AnimatorStateInfo next = animator.IsInTransition(0)
                ? animator.GetNextAnimatorStateInfo(0)
                : current;

            if (current.shortNameHash == clashStateHash || next.shortNameHash == clashStateHash)
                yield break; // o Clash está a tocar (ou a entrar) — tudo certo.

            // O Trigger não foi consumido: desarmar para não disparar num ataque futuro...
            animator.ResetTrigger(_clashTriggerHash);

            // ...e forçar o Clash AGORA se os dois golpes ainda estiverem activos.
            if (requireBothAttacking && playerHit != null && enemyHit != null &&
                playerHit.IsHitWindowActive && enemyHit.IsActive)
            {
                animator.Play(clashStateHash, 0, 0f);
            }
        }

        // ---------------------------------------------------------------
        // VFX DO CLASH (Sparks) — também disponível para Animation Events
        // ---------------------------------------------------------------

        /// <summary>
        /// Liga as faíscas (Sparks) do Clash: Stop (para não acumular/loop) + Play em cada
        /// Particle System, movido para o ponto de impacto. Chamado automaticamente em cada
        /// Clash, mas também pode ser usado por Animation Events.
        /// </summary>
        public void PlayClashVFX(Vector3 impactPoint)
        {
            if (clashVFX == null) return;

            for (int i = 0; i < clashVFX.Length; i++)
            {
                ParticleSystem ps = clashVFX[i];
                if (ps == null) continue;

                if (moveVFXToImpactPoint)
                    ps.transform.position = impactPoint;

                ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                ps.Play(true);
            }
        }

        /// <summary>Desliga as faíscas do Clash (Stop + Clear). Disponível para Animation Events.</summary>
        public void StopClashVFX()
        {
            if (clashVFX == null) return;

            for (int i = 0; i < clashVFX.Length; i++)
                clashVFX[i]?.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }

        // ---------------------------------------------------------------
        // CAMERA SHAKE (Cinemachine Impulse)
        // ---------------------------------------------------------------

        /// <summary>
        /// Gera o tremor da câmara NO PONTO DE IMPACTO do Clash (GenerateImpulseAt),
        /// com a força 'Clash Shake Strength'. Chamado automaticamente em cada Clash,
        /// mas também pode ser usado por Animation Events. A câmara ativa precisa de
        /// um CinemachineImpulseListener.
        /// </summary>
        public void PlayClashShake(Vector3 impactPoint)
        {
            if (impulseSource == null) return;

            impulseSource.GenerateImpulseAt(impactPoint, Vector3.one * clashShakeStrength);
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
