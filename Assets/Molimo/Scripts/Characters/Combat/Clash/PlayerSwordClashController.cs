using System;
using System.Collections;
using Unity.Cinemachine;
using UnityEngine;

namespace MolimoByLulucaGameDev
{
    /// <summary>
    /// CLASH do lado do PLAYER — colisão SIMULTÂNEA de espadas com um enemy.
    ///
    /// Colocar no objecto da ESPADA do Player (junto ao WeaponHitBox, ou num pai dele).
    /// O componente regista automaticamente os Colliders trigger da própria arma (via
    /// SwordClashRelay) e deteta contactos com a arma de um enemy (EnemyWeaponHitbox).
    ///
    /// Quando as DUAS janelas de ataque estão activas (ambos a meio do golpe), dispara o
    /// CLASH no SEU lado:
    ///   1) TRIGGER de animação "Clash" no Animator do Player (estado K_Clash_01);
    ///   2) INTERROMPER o ataque em CÓDIGO (IClashInterruptible — PlayerCombat);
    ///   3) FEEDBACK mundial do Clash: SOM + VFX de faíscas + camera shake no ponto de
    ///     impacto (só este componente toca o feedback — o EnemySwordClashController
    ///     trata apenas da animação/interrupção do enemy, para não duplicar efeitos);
    ///   4) REPULSÃO: empurrão leve no Player (PlayerMovement.ApplyClashPushback) que
    ///     separa os dois lutadores no fim do Clash.
    ///
    /// O lado do enemy reage por si próprio via EnemySwordClashController na arma dele.
    /// </summary>
    [DisallowMultipleComponent]
    public class PlayerSwordClashController : MonoBehaviour, ISwordClashContactHandler
    {
        [Header("References (vazio = resolvido automaticamente)")]
        [Tooltip("WeaponHitBox do Player — dono da janela de ataque usada na validação do Clash.")]
        [SerializeField] private WeaponHitBox weaponHitBox;

        [Tooltip("Animator do Player — dispara o Trigger de Clash.")]
        [SerializeField] private Animator animator;

        [Header("Animação do Clash")]
        [Tooltip("Nome do TRIGGER de animação de Clash no Animator do Player.")]
        [SerializeField] private string clashTriggerName = "Clash";

        [Tooltip("Nome do STATE de Clash no Animator do Player (ex.: K_Clash_01). Usado pelo " +
                 "watchdog que garante que o Clash toca DE IMEDIATO e desarma o trigger se não for consumido.")]
        [SerializeField] private string clashStateName = "K_Clash_01";

        [Header("Regras do Clash")]
        [Tooltip("Só faz Clash se as DUAS janelas de ataque estiverem activas (golpes simultâneos).")]
        [SerializeField] private bool requireBothAttacking = true;

        [Tooltip("Intervalo mínimo entre Clashes (segundos). Evita disparar em todas as frames de sobreposição.")]
        [SerializeField, Min(0f)] private float clashCooldown = 0.5f;

        [Header("Som do Clash (Element +)")]
        [Tooltip("Variações de som do Clash. Uma é escolhida ao acaso em cada impacto.")]
        [SerializeField] private SoundData[] clashSounds;

        [Tooltip("Container dos SFX. Vazio = cria 'SwordClash_SFX' sob este objecto.")]
        [SerializeField] private Transform sfxContainer;

        [Header("VFX do Clash (Element +)")]
        [Tooltip("Particle Systems de faíscas (Sparks) tocados em cada Clash. Cada Clash faz " +
                 "Stop (não acumular/loop) + Play, no ponto de impacto.")]
        [SerializeField] private ParticleSystem[] clashVFX;

        [Tooltip("Move o Particle System para o ponto de impacto ao tocar (desligue se o VFX " +
                 "estiver preso a um osso da espada e quiseres que fique lá).")]
        [SerializeField] private bool moveVFXToImpactPoint = true;

        [Header("Camera Shake (Cinemachine Impulse)")]
        [Tooltip("CinemachineImpulseSource (neste objecto ou num filho). O tremor é " +
                 "gerado NO PONTO DE IMPACTO do Clash (GenerateImpulseAt), por isso a câmara " +
                 "sente o shake de acordo com a distância real ao impacto. Vazio = resolvido " +
                 "automaticamente; a câmara ativa precisa de um CinemachineImpulseListener. " +
                 "A amplitude/forma/duração do tremor configuram por inteiro no próprio " +
                 "CinemachineImpulseSource (Impulse Shape, Duration, Amplitude, Velocity).")]
        [SerializeField] private CinemachineImpulseSource impulseSource;

        [Tooltip("PlayerMovement do Player — aplica a repulsão do Clash (empurrão que separa " +
                 "os dois lutadores). Vazio = resolvido automaticamente nos pais.")]
        [SerializeField] private PlayerMovement playerMovement;

        [Header("Debug")]
        [SerializeField] private bool debugLogs = false;

        /// <summary>Emitido em cada Clash. Parâmetro: ponto de impacto aproximado.</summary>
        public event Action<Vector3> Clashed;

        private SFXPool _sfxPool;
        private float _lastClashTime = -Mathf.Infinity;
        private int _clashTriggerHash;
        private int _clashStateHash;

        private void Awake()
        {
            _clashTriggerHash = Animator.StringToHash(clashTriggerName);
            _clashStateHash = Animator.StringToHash(clashStateName);

            if (weaponHitBox == null) weaponHitBox = GetComponentInParent<WeaponHitBox>();
            if (weaponHitBox == null) weaponHitBox = GetComponentInChildren<WeaponHitBox>();
            if (animator == null) animator = GetComponentInParent<Animator>();
            if (impulseSource == null) impulseSource = GetComponent<CinemachineImpulseSource>();
            if (impulseSource == null) impulseSource = GetComponentInChildren<CinemachineImpulseSource>();
            if (playerMovement == null) playerMovement = GetComponentInParent<PlayerMovement>();

            if (weaponHitBox == null)
                Debug.LogWarning($"[{nameof(PlayerSwordClashController)}] WeaponHitBox não encontrado — " +
                                 "o Clash não consegue validar a janela de ataque do Player.", this);
            if (playerMovement == null)
                Debug.LogWarning($"[{nameof(PlayerSwordClashController)}] PlayerMovement não encontrado nos pais — sem repulsão do Clash.", this);
            if (animator == null)
                Debug.LogWarning($"[{nameof(PlayerSwordClashController)}] Animator não encontrado nos pais — sem animação de Clash.", this);

            BindRelays();
        }

        private void OnDrawGizmosSelected()
        {
            if (weaponHitBox == null) return;
            if (!weaponHitBox.IsHitWindowActive) return;

            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(transform.position, 0.25f);
        }

        // ---------------------------------------------------------------
        // REGISTO DA ARMA (relays automáticos nos colliders da própria espada)
        // ---------------------------------------------------------------

        private void BindRelays()
        {
            Collider[] colliders = GetComponentsInChildren<Collider>();
            int bound = 0;

            for (int i = 0; i < colliders.Length; i++)
            {
                Collider c = colliders[i];
                if (c == null || !c.isTrigger) continue;

                SwordClashRelay relay = c.GetComponent<SwordClashRelay>();
                if (relay == null)
                    relay = c.gameObject.AddComponent<SwordClashRelay>();

                relay.Bind(this);
                bound++;
            }

            if (debugLogs && bound > 0)
                Debug.Log($"[{nameof(PlayerSwordClashController)}] {bound} colliders da espada registados para o Clash.", this);
        }

        // ---------------------------------------------------------------
        // DETECÇÃO DO CLASH (lado do Player)
        // ---------------------------------------------------------------

        /// <summary>Chamado pelos SwordClashRelay dos colliders desta espada.</summary>
        public void ReportWeaponContact(GameObject selfWeapon, Collider other)
        {
            if (other == null) return;
            if (Time.time - _lastClashTime < clashCooldown) return;

            EnemyWeaponHitbox enemyHit = other.GetComponentInParent<EnemyWeaponHitbox>();
            if (enemyHit == null) return; // tocou noutra coisa qualquer (escudo, parede, corpo) — não é Clash de espadas.

            if (requireBothAttacking && !(weaponHitBox != null && weaponHitBox.IsHitWindowActive && enemyHit.IsActive))
            {
                if (debugLogs)
                    Debug.Log($"[{nameof(PlayerSwordClashController)}] Contacto espada↔espada mas não é simultâneo " +
                              $"(PlayerActive={weaponHitBox != null && weaponHitBox.IsHitWindowActive}, EnemyActive={enemyHit.IsActive}).", this);
                return;
            }

            _lastClashTime = Time.time;

            Vector3 clashPoint = ComputeClashPoint(selfWeapon, other);
            TriggerClash(enemyHit, clashPoint);

            Clashed?.Invoke(clashPoint);
        }

        private static Vector3 ComputeClashPoint(GameObject selfWeapon, Collider other)
        {
            Collider selfCollider = selfWeapon.GetComponent<Collider>();
            if (selfCollider != null)
                return (selfCollider.bounds.center + other.bounds.center) * 0.5f;

            return (selfWeapon.transform.position + other.transform.position) * 0.5f;
        }

        // ---------------------------------------------------------------
        // EFEITOS DO CLASH (lado do Player + feedback mundial)
        // ---------------------------------------------------------------

        private void TriggerClash(EnemyWeaponHitbox enemyHit, Vector3 clashPoint)
        {
            // Feedback mundial (SFX + VFX + shake) — só o lado do Player o toca.
            PlayClashSound(clashPoint);
            PlayClashVFX(clashPoint);
            PlayClashShake(clashPoint);

            // Repulsão: empurrão leve que separa os dois lutadores (PlayerMovement).
            if (playerMovement != null)
                playerMovement.ApplyClashPushback(enemyHit.transform.root.position);

            // Animação + interrupção do SEU lado.
            PlayClashReaction(enemyHit, clashPoint);
        }

        private void PlayClashReaction(EnemyWeaponHitbox enemyHit, Vector3 clashPoint)
        {
            if (animator != null)
            {
                animator.SetTrigger(_clashTriggerHash);
                StartCoroutine(ClashWatchdog());
            }

            GetComponentInParent<IClashInterruptible>()?.InterruptAttack();

            if (debugLogs)
                Debug.Log($"[{nameof(PlayerSwordClashController)}] CLASH em {clashPoint}!", this);
        }

        // Se o Animator estiver no meio de outra transição não-interrompível, o Trigger pode
        // não ser consumido: fica ARMADO e o Clash só acontecia no PRÓXIMO ataque (por isso o
        // som tocava e o Clash aparecia só depois). O watchdog desarma o trigger e força o
        // state de Clash se os dois ainda estiverem a meio do golpe.
        private IEnumerator ClashWatchdog()
        {
            yield return null;
            yield return null;

            if (animator == null) yield break;

            AnimatorStateInfo current = animator.GetCurrentAnimatorStateInfo(0);
            AnimatorStateInfo next = animator.IsInTransition(0)
                ? animator.GetNextAnimatorStateInfo(0)
                : current;

            if (current.shortNameHash == _clashStateHash || next.shortNameHash == _clashStateHash)
                yield break; // o Clash está a tocar (ou a entrar) — tudo certo.

            // O Trigger não foi consumido: desarmar para não disparar num ataque futuro e
            // forçar o Clash AGORA. O watchdog só corre depois de um Clash JÁ VALIDADO no
            // impacto — re-validar as janelas aqui falharia em silêncio (fecham em poucas
            // frames) e matava a animação do Player.
            animator.ResetTrigger(_clashTriggerHash);
            animator.Play(_clashStateHash, 0, 0f);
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
        /// Gera o tremor da câmara NO PONTO DE IMPACTO do Clash (GenerateImpulseAt).
        /// A amplitude/forma/duração configuram por inteiro no próprio CinemachineImpulseSource.
        /// Chamado automaticamente em cada Clash, mas também pode ser usado por Animation
        /// Events. A câmara ativa precisa de um CinemachineImpulseListener.
        /// </summary>
        public void PlayClashShake(Vector3 impactPoint)
        {
            if (impulseSource == null) return;

            impulseSource.GenerateImpulseAt(impactPoint, Vector3.one);
        }

        // ---------------------------------------------------------------
        // SOM
        // ---------------------------------------------------------------

        private void PlayClashSound(Vector3 position)
        {
            if (clashSounds == null || clashSounds.Length == 0)
            {
                if (debugLogs)
                    Debug.LogWarning($"[{nameof(PlayerSwordClashController)}] Clash sem som — preencher 'Clash Sounds' (Element +).", this);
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
