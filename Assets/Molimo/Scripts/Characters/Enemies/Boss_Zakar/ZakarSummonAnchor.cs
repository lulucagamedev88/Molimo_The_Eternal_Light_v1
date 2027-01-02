using UnityEngine;

namespace MolimoByLulucaGameDev
{
    /// <summary>
    /// Objeto VAZIO que segue o Player e serve de ANCORA da invocação de clones do Zakar.
    ///
    /// Como funciona (pedidos do cerco novo):
    ///   1) Enquanto 'followPlayer' está ON, acompanha o Player em XZ (LateUpdate, depois
    ///      de tudo o resto se mover — nunca fica uma frame atrás da posição gravada).
    ///   2) Quando o Zakar invoca os clones, o ZakarBossController chama Freeze(): o objeto
    ///      GRAVA a posição do Player (com o Y assente no chão por raycast) e DEIXA de seguir.
    ///   3) Os slots do círculo de clones são gerados a partir desta posição gravada —
    ///      os clones emergem do chão exatamente aqui, nunca na posição móvel do Player.
    ///   4) No fim do cerco o controlador chama Release() e a âncora volta a seguir o Player.
    ///
    /// Pode ser colocado manualmente na cena (recomendado: raiz da cena, fora do Zakar) ou
    /// deixado de fora — o ZakarBossController cria-o automaticamente se não existir.
    /// </summary>
    [DisallowMultipleComponent]
    [AddComponentMenu("Molimo/Boss/Zakar Summon Anchor")]
    public class ZakarSummonAnchor : MonoBehaviour
    {
        [Tooltip("Alvo a seguir. Vazio = PlayerBrain.Instance (resolvido automaticamente).")]
        [SerializeField] private Transform followTarget;

        [Tooltip("ON: segue o Player em XZ. O Zakar desliga (Freeze) no momento da invocação.")]
        [SerializeField] private bool followPlayer = true;

        [Tooltip("Layers consideradas chão quando o Y da posição gravada é assentado por raycast.")]
        [SerializeField] private LayerMask groundMask = ~0;

        [Tooltip("Altura de partida do raio de chão, medida a partir do Player.")]
        [SerializeField, Min(0.5f)] private float groundProbeHeight = 3f;

        [Tooltip("Alcance do raio de chão para baixo.")]
        [SerializeField, Min(0.5f)] private float groundProbeDistance = 12f;

        private bool frozen;
        private Vector3 frozenPosition;

        public bool IsFrozen => frozen;

        /// <summary>Posição gravada no Freeze() (ou a posição atual, se nunca foi congelada).</summary>
        public Vector3 FrozenPosition => frozen ? frozenPosition : transform.position;

        private void LateUpdate()
        {
            if (frozen || !followPlayer) return;

            Transform target = ResolveTarget();
            if (target == null) return;

            Vector3 position = transform.position;
            position.x = target.position.x;
            position.z = target.position.z;
            transform.position = position;
        }

        /// <summary>
        /// Grava a posição ATUAL do Player (Y assente no chão) e pára de seguir.
        /// Chamado pelo ZakarBossController no instante da invocação dos clones.
        /// </summary>
        public void Freeze()
        {
            Transform target = ResolveTarget();
            Vector3 desired = target != null ? target.position : transform.position;
            desired.y = ProbeGroundY(desired);

            frozenPosition = desired;
            frozen = true;
        }

        /// <summary>Volta a seguir o Player (fim do cerco).</summary>
        public void Release()
        {
            frozen = false;
        }

        private Transform ResolveTarget()
        {
            if (followTarget == null)
            {
                PlayerBrain brain = PlayerBrain.Instance;
                if (brain != null) followTarget = brain.transform;
            }
            return followTarget;
        }

        /// <summary>
        /// Y do chão sob a posição dada. Exclui o próprio Player (o raycast parte acima
        /// dele) e fica com a superfície mais ALTA abaixo dos pés — funciona sobre
        /// plataformas/tetos sem prender a invocação ao solo mais fundo da cena.
        /// </summary>
        private float ProbeGroundY(Vector3 at)
        {
            Vector3 origin = at + Vector3.up * groundProbeHeight;
            float probeLength = groundProbeHeight + groundProbeDistance;

            Rigidbody playerBody = null;
            PlayerBrain brain = PlayerBrain.Instance;
            if (brain != null) playerBody = brain.PlayerRigidbody;

            RaycastHit[] hits = Physics.RaycastAll(origin, Vector3.down, probeLength, groundMask, QueryTriggerInteraction.Ignore);

            float best = float.NegativeInfinity;
            for (int i = 0; i < hits.Length; i++)
            {
                Collider hitCollider = hits[i].collider;
                if (hitCollider == null) continue;
                if (playerBody != null && hitCollider.attachedRigidbody == playerBody) continue;
                if (hitCollider.GetComponentInParent<ZakarBossController>() != null) continue;
                if (hits[i].point.y > best) best = hits[i].point.y;
            }

            return best == float.NegativeInfinity ? transform.position.y : best;
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = frozen ? Color.yellow : Color.cyan;
            Gizmos.DrawWireSphere(transform.position, 0.4f);
            Gizmos.color = new Color(0f, 1f, 1f, 0.25f);
            Gizmos.DrawRay(transform.position + Vector3.up * groundProbeHeight, Vector3.down * (groundProbeHeight + groundProbeDistance));
        }
    }
}
