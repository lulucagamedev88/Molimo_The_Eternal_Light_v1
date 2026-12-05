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

        [Tooltip("Trigger do golpe (impacto). Padrão: Combo — Z_Combo_All é o golpe poderoso existente.")]
        [SerializeField] private string strikeTrigger = "Combo";

        [Tooltip("Nome do golpe no EnemyHeavyAttack do clone (marcar \"Strike\" em heavyAttackNames = pesado).")]
        [SerializeField] private string strikeAttackName = "Strike";

        [Tooltip("Facing do clone (igual ao Satanon). O corte segue sempre 8 direções.")]
        [SerializeField] private ZakarFacingMode facingMode = ZakarFacingMode.Directions6;

        public bool InPosition { get; private set; }

        private readonly HashSet<int> parameterHashes = new HashSet<int>();
        private EnemyWeaponHitbox hitbox;
        private EnemyHeavyAttack heavyAttack;

        private void Awake()
        {
            if (animator == null) animator = GetComponentInChildren<Animator>();
            if (hitbox == null) hitbox = GetComponentInChildren<EnemyWeaponHitbox>();
            if (heavyAttack == null) heavyAttack = GetComponentInChildren<EnemyHeavyAttack>();

            if (animator != null)
            {
                AnimatorControllerParameter[] parameters = animator.parameters;
                for (int i = 0; i < parameters.Length; i++)
                    parameterHashes.Add(parameters[i].nameHash);
            }
        }

        public void MarkMoving() => InPosition = false;
        public void MarkInPosition() => InPosition = true;

        public void FaceTowards(Vector3 flatDirection)
        {
            Vector3 currentFacing = ZakarCombatUtility.Flat(transform.forward);
            Vector3 dir = ZakarCombatUtility.SnapToFacing(flatDirection, facingMode, currentFacing);
            if (dir.sqrMagnitude > 0.0001f)
                transform.rotation = Quaternion.LookRotation(dir);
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
        public void PlayStrike() => PlayTrigger(strikeTrigger);

        private void PlayTrigger(string trigger)
        {
            if (animator == null || string.IsNullOrEmpty(trigger)) return;
            int hash = Animator.StringToHash(trigger);
            if (!parameterHashes.Contains(hash)) return;
            animator.SetTrigger(hash);
        }
    }
}
