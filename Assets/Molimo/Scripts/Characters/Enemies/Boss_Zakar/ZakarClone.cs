using UnityEngine;

namespace MolimoByLulucaGameDev
{
    /// <summary>
    /// Componente mínimo do clone do cerco: identidade visual + triggers de animação.
    /// Toda a lógica vive no ZakarCloneSiege — o clone mantém-se burro e barato de poolar.
    /// Adicionar este componente ao prefab do clone (mesh do Zakar) e arrastá-lo no campo
    /// "clone Prefab" do ZakarCloneSiege. Direções em 8 direções (estilo retro, igual ao Satanon).
    /// </summary>
    public class ZakarClone : MonoBehaviour
    {
        [SerializeField] private Animator animator;
        [SerializeField] private string telegraphTrigger = "Telegraph";
        [SerializeField] private string strikeTrigger = "Strike";
        [Tooltip("Facing do clone (igual ao Satanon). O corte segue sempre 8 direções.")]
        [SerializeField] private ZakarFacingMode facingMode = ZakarFacingMode.Directions6;

        public bool InPosition { get; private set; }

        public void MarkMoving() => InPosition = false;
        public void MarkInPosition() => InPosition = true;

        public void FaceTowards(Vector3 flatDirection)
        {
            Vector3 currentFacing = ZakarCombatUtility.Flat(transform.forward);
            Vector3 dir = ZakarCombatUtility.SnapToFacing(flatDirection, facingMode, currentFacing);
            if (dir.sqrMagnitude > 0.0001f)
                transform.rotation = Quaternion.LookRotation(dir);
        }

        public void PlayTelegraph()
        {
            if (animator != null && !string.IsNullOrEmpty(telegraphTrigger)) animator.SetTrigger(telegraphTrigger);
        }

        public void PlayStrike()
        {
            if (animator != null && !string.IsNullOrEmpty(strikeTrigger)) animator.SetTrigger(strikeTrigger);
        }
    }
}
