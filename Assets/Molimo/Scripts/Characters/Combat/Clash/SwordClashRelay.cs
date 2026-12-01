using UnityEngine;

namespace MolimoByLulucaGameDev
{
    /// <summary>
    /// Relay leve adicionado AUTOMATICAMENTE pelo SwordClashController aos Colliders trigger
    /// das armas (espada do Player e armas dos enemies).
    ///
    /// O Unity só entrega callbacks de trigger ao GameObject que TEM o Collider, por isso
    /// o objecto vazio do Clash não consegue "ver" as colisões entre as armas — este relay
    /// faz a ponte (mesmo padrão do EnemyWeaponHitboxTriggerRelay do PR #47).
    ///
    /// Não colocar manualmente: o SwordClashController regista as armas e liga os relays
    /// em runtime (Start + re-scan periódico para apanhar enemies que apareçam depois).
    /// </summary>
    [DisallowMultipleComponent]
    public class SwordClashRelay : MonoBehaviour
    {
        public enum ClashSide
        {
            Player,
            Enemy
        }

        private SwordClashController _controller;
        private ClashSide _side;

        public void Bind(SwordClashController controller, ClashSide side)
        {
            _controller = controller;
            _side = side;
        }

        private void OnTriggerEnter(Collider other) => Report(other);

        private void OnTriggerStay(Collider other) => Report(other);

        private void Report(Collider other)
        {
            if (_controller == null || other == null) return;
            _controller.ReportWeaponContact(gameObject, _side, other);
        }
    }
}
