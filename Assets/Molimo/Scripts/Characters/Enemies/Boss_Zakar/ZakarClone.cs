using System.Collections.Generic;
using UnityEngine;

namespace MolimoByLulucaGameDev
{
    /// <summary>
    /// Componente mínimo do clone do cerco: identidade visual + triggers de animação + janela de dano.
    /// Toda a lógica vive no ZakarCloneSiege — o clone mantém-se burro e barato de poolar.
    /// Animação: usa os parâmetros do Zakar_Anim_Controller (padrão: Kick no telegraph, Combo no golpe).
    /// Dano: EnemyWeaponHitbox da espada do clone (auto-resolvida) com janela curta no impacto;
    /// pesado se o nome "Strike" constar no EnemyHeavyAttack do clone — causa Knockdown em block.
    /// </summary>
    public class ZakarClone : MonoBehaviour
    {
        [SerializeField] private Animator animator;

        [Tooltip("Trigger do telegraph (preparação do golpe). Padrão: Kick — clip curto existente.")]
        [SerializeField] private string telegraphTrigger = "Kick";

        [Tooltip("Triggers do golpe (impacto) — o clone escolhe um ALEATÓRIO por golpe. Padrão: Attack_01 / DashAtack / Kick.")]
        [SerializeField] private string[] strikeTriggers = { "Attack_01", "DashAtack", "Kick" };

        [Tooltip("Nome do golpe no EnemyHeavyAttack do clone (marcar \"Strike\" em heavyAttackNames = pesado).")]
        [SerializeField] private string strikeAttackName = "Strike";

        public bool InPosition { get; private set; }

        private readonly HashSet<int> parameterHashes = new HashSet<int>();
        private EnemyWeaponHitbox hitbox;
        private EnemyHeavyAttack heavyAttack;

        private void Awake()
        {
            if (animator == null) animator = GetComponentInChildren<Animator>();
            if (hitbox == null) hitbox = GetComponentInChildren<EnemyWeaponHitbox>();
            if (heavyAttack == null) heavyAttack = GetComponentInChildren<EnemyHeavyAttack>();

            // O golpe do clone BLOQUEIA o Player (movimento + animação):
            // qualquer ligação da hitbox → knockdown (input travado + animação
            // de knockdown, com recuperação pela própria animação/safety).
            if (hitbox != null) hitbox.Hit += OnCloneHit;
        }

        private void OnDestroy()
        {
            if (hitbox != null) hitbox.Hit -= OnCloneHit;
        }

        private void OnCloneHit(PlayerHealth health, Vector3 hitPoint)
        {
            if (health == null) return;

            PlayerBrain brain = health.GetComponentInParent<PlayerBrain>();
            if (brain == null) brain = PlayerBrain.Instance;
            if (brain != null) brain.TriggerKnockdown();

            if (animator != null)
            {
                AnimatorControllerParameter[] parameters = animator.parameters;
                for (int i = 0; i < parameters.Length; i++)
                    parameterHashes.Add(parameters[i].nameHash);
            }
        }

        public void MarkMoving() => InPosition = false;
        public void MarkInPosition() => InPosition = true;

        /// <summary>Os clones olham TOTALMENTE para o alvo — sem snap retro de 8/6/2 direções:
        /// a rotação é a exata em direção ao Player (regra do cerco).</summary>
        public void FaceTowards(Vector3 flatDirection)
        {
            Vector3 dir = ZakarCombatUtility.Flat(flatDirection);
            if (dir.sqrMagnitude > 0.0001f)
                transform.rotation = Quaternion.LookRotation(dir.normalized);
        }

        /// <summary>Abre a janela de dano da espada do clone no momento do impacto.</summary>
        public void BeginStrikeWindow(float damage)
        {
            if (hitbox == null) return;
            hitbox.SetDamage(damage);
            if (heavyAttack != null) heavyAttack.SetAttackName(strikeAttackName);
            hitbox.BeginSwing();
        }

        public void EndStrikeWindow()
        {
            if (hitbox != null) hitbox.EndSwing();
            if (heavyAttack != null) heavyAttack.ClearAttackName();
        }

        public void PlayTelegraph() => PlayTrigger(telegraphTrigger);

        /// <summary>Golpe com animação ALEATÓRIA: Attack_01, DashAtack ou Kick (strikeTriggers).</summary>
        public void PlayStrike()
        {
            if (strikeTriggers == null || strikeTriggers.Length == 0)
            {
                PlayTrigger("Attack_01");
                return;
            }
            PlayTrigger(strikeTriggers[UnityEngine.Random.Range(0, strikeTriggers.Length)]);
        }

        private void PlayTrigger(string trigger)
        {
            if (animator == null || string.IsNullOrEmpty(trigger)) return;
            int hash = Animator.StringToHash(trigger);
            if (!parameterHashes.Contains(hash)) return;
            animator.SetTrigger(hash);
        }
    }
}
