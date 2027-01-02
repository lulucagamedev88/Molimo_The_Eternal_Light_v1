using System.Collections;
using UnityEngine;

namespace MolimoByLulucaGameDev
{
    /// <summary>
    /// CLASH do lado do ENEMY — colisão SIMULTÂNEA de espadas com o Player.
    ///
    /// Colocar na ARMA do enemy (junto ao EnemyWeaponHitbox, ou num pai dela). Funciona para
    /// qualquer enemy que carregue uma espada. O componente regista automaticamente os
    /// Colliders trigger da própria arma (via SwordClashRelay) e deteta contactos com a
    /// espada do Player (WeaponHitBox).
    ///
    /// Quando as DUAS janelas de ataque estão activas (ambos a meio do golpe), dispara o
    /// CLASH no SEU lado:
    ///   1) TRIGGER de animação "Clash" no Animator do enemy (estado de Clash com recuo);
    ///   2) INTERROMPER o ataque em CÓDIGO (IClashInterruptible — ex.: SatanoController);
    ///   3) REPULSÃO: empurrão leve no enemy (KnockbackReceiver) que separa os dois
    ///     lutadores no fim do Clash.
    ///
    /// O feedback mundial (SOM + VFX + camera shake) é tocado pelo WeaponHitBox do Player
    /// na espada do Player — este componente trata apenas da animação/interrupção do enemy,
    /// para os efeitos não tocarem em duplicado.
    /// </summary>
    [DisallowMultipleComponent]
    public class EnemySwordClashController : MonoBehaviour, ISwordClashContactHandler
    {
        [Header("References (vazio = resolvido automaticamente)")]
        [Tooltip("EnemyWeaponHitbox desta arma — dono da janela de ataque usada na validação do Clash.")]
        [SerializeField] private EnemyWeaponHitbox weaponHitbox;

        [Tooltip("Animator do enemy — dispara o Trigger de Clash.")]
        [SerializeField] private Animator animator;

        [Header("Animação do Clash")]
        [Tooltip("Nome do TRIGGER de animação de Clash no Animator do enemy.")]
        [SerializeField] private string clashTriggerName = "Clash";

        [Tooltip("Nome do STATE de Clash no Animator do enemy (ex.: Clash). Usado pelo " +
                 "watchdog que garante que o Clash toca DE IMEDIATO e desarma o trigger se não for consumido.")]
        [SerializeField] private string clashStateName = "Z_Clash";

        [Header("Regras do Clash")]
        [Tooltip("Só faz Clash se as DUAS janelas de ataque estiverem activas (golpes simultâneos).")]
        [SerializeField] private bool requireBothAttacking = true;

        [Tooltip("Intervalo mínimo entre Clashes (segundos). Evita disparar em todas as frames de sobreposição.")]
        [SerializeField, Min(0f)] private float clashCooldown = 0.5f;

        [Header("Repulsão do Clash")]
        [Tooltip("Empurrão leve no enemy ao fazer Clash — separa os dois lutadores. Aplicado " +
                 "via KnockbackReceiver do enemy (se existir; sem ele, sem repulsão).")]
        [SerializeField, Min(0f)] private float clashPushbackDistance = 0.6f;

        [Tooltip("Duração do empurrão de repulsão (segundos).")]
        [SerializeField, Min(0.01f)] private float clashPushbackDuration = 0.2f;

        [Header("Debug")]
        [SerializeField] private bool debugLogs = false;

        private IKnockbackReceiver _knockbackReceiver;
        private float _lastClashTime = -Mathf.Infinity;
        private int _clashTriggerHash;
        private int _clashStateHash;

        // Verificação ÚNICA (no Awake): o componente é auto-adicionado a QUALQUER enemy
        // com EnemyWeaponHitbox (com default "Z_Clash", que só existe no controller do
        // Zakar). Sem o estado, o watchdog abstém-se em silêncio — sem log repetitivo
        // em combate.
        private bool _canForceClashState;

        private void Awake()
        {
            _clashTriggerHash = Animator.StringToHash(clashTriggerName);
            _clashStateHash = Animator.StringToHash(clashStateName);

            if (weaponHitbox == null) weaponHitbox = GetComponentInParent<EnemyWeaponHitbox>();
            if (weaponHitbox == null) weaponHitbox = GetComponentInChildren<EnemyWeaponHitbox>();
            if (animator == null) animator = GetComponentInParent<Animator>();
            if (_knockbackReceiver == null) _knockbackReceiver = GetComponentInParent<IKnockbackReceiver>();

            if (weaponHitbox == null)
                Debug.LogWarning($"[{nameof(EnemySwordClashController)}] EnemyWeaponHitbox não encontrada — " +
                                 "o Clash não consegue validar a janela de ataque do enemy.", this);
            if (animator == null)
                Debug.LogWarning($"[{nameof(EnemySwordClashController)}] Animator não encontrado nos pais — sem animação de Clash.", this);

            // Verificação única do estado de Clash (silenciosa): enemies sem animação de
            // Clash (ex.: spiders) simplesmente não forçam o Play no watchdog.
            _canForceClashState = animator != null && animator.HasState(0, _clashStateHash);

            BindRelays();
        }

        // ---------------------------------------------------------------
        // REGISTO DA ARMA (relays automáticos nos colliders da própria arma)
        // ---------------------------------------------------------------

        private void BindRelays()
        {
            Collider[] colliders = GetComponentsInChildren<Collider>(true);
            int bound = 0;

            for (int i = 0; i < colliders.Length; i++)
            {
                Collider c = colliders[i];
                if (c == null || !c.isTrigger) continue;

                // O controlador vive no Animator/root do inimigo: registar apenas
                // triggers que pertençam a uma EnemyWeaponHitbox, nunca hitboxes do corpo.
                if (c.GetComponentInParent<EnemyWeaponHitbox>() == null) continue;

                SwordClashRelay relay = c.GetComponent<SwordClashRelay>();
                if (relay == null)
                    relay = c.gameObject.AddComponent<SwordClashRelay>();

                relay.Bind(this);
                bound++;
            }

            if (debugLogs && bound > 0)
                Debug.Log($"[{nameof(EnemySwordClashController)}] {bound} colliders da arma registados para o Clash.", this);
        }

        // ---------------------------------------------------------------
        // DETECÇÃO DO CLASH (lado do enemy)
        // ---------------------------------------------------------------

        /// <summary>Chamado pelos SwordClashRelay dos colliders desta arma.</summary>
        public void ReportWeaponContact(GameObject selfWeapon, Collider other)
        {
            if (other == null) return;
            if (Time.time - _lastClashTime < clashCooldown) return;

            // O relay pode estar em qualquer hitbox do mesmo inimigo. Validar a janela
            // da hitbox que originou este contacto, não apenas a primeira encontrada.
            EnemyWeaponHitbox contactingWeapon = selfWeapon != null
                ? selfWeapon.GetComponentInParent<EnemyWeaponHitbox>()
                : null;
            if (contactingWeapon == null) contactingWeapon = weaponHitbox;

            WeaponHitBox playerHit = other.GetComponentInParent<WeaponHitBox>();
            if (playerHit == null || contactingWeapon == null) return;

            // Alguns golpes (ex.: Kick do Zakar) não são confrontos de espada.
            if (!contactingWeapon.CanClash) return;

            if (requireBothAttacking && !(contactingWeapon.IsActive && playerHit.IsHitWindowActive))
            {
                if (debugLogs)
                    Debug.Log($"[{nameof(EnemySwordClashController)}] Contacto espada↔espada mas não é simultâneo " +
                              $"(EnemyActive={weaponHitbox != null && weaponHitbox.IsActive}, PlayerActive={playerHit.IsHitWindowActive}).", this);
                return;
            }

            _lastClashTime = Time.time;

            Vector3 clashPoint = ComputeClashPoint(selfWeapon, other);
            TriggerClash(playerHit, clashPoint);
        }

        private static Vector3 ComputeClashPoint(GameObject selfWeapon, Collider other)
        {
            Collider selfCollider = selfWeapon.GetComponent<Collider>();
            if (selfCollider != null)
                return (selfCollider.bounds.center + other.bounds.center) * 0.5f;

            return (selfWeapon.transform.position + other.transform.position) * 0.5f;
        }

        // ---------------------------------------------------------------
        // EFEITOS DO CLASH (lado do enemy)
        // ---------------------------------------------------------------

        private void TriggerClash(WeaponHitBox playerHit, Vector3 clashPoint)
        {
            // Repulsão: empurrão leve que separa os dois lutadores (KnockbackReceiver do enemy).
            if (_knockbackReceiver != null)
            {
                Vector3 pushDirection = transform.root.position - playerHit.transform.root.position;
                pushDirection.y = 0f;
                _knockbackReceiver.ApplyKnockback(pushDirection, clashPushbackDistance, clashPushbackDuration);
            }

            if (animator != null)
            {
                animator.SetTrigger(_clashTriggerHash);
                StartCoroutine(ClashWatchdog());
            }

            GetComponentInParent<IClashInterruptible>()?.InterruptAttack();

            if (debugLogs)
                Debug.Log($"[{nameof(EnemySwordClashController)}] CLASH em {clashPoint}!", this);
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
            // frames).
            animator.ResetTrigger(_clashTriggerHash);

            // Sem o estado no controller (verificado UMA vez no Awake) não forçamos o
            // Play — a FSM do enemy corre normal. Silencioso: o trigger já foi desarmado.
            if (!_canForceClashState)
                yield break;

            animator.Play(_clashStateHash, 0, 0f);
        }
    }
}
