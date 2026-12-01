using UnityEngine;

namespace MolimoByLulucaGameDev
{
    /// <summary>
    /// Contrato dos componentes Clash por espada (PlayerSwordClashController e
    /// EnemySwordClashController). Cada um trata apenas do SEU lado do Clash.
    /// </summary>
    public interface ISwordClashContactHandler
    {
        /// <summary>Chamado pelo SwordClashRelay quando um collider da própria arma toca noutro collider.</summary>
        void ReportWeaponContact(GameObject selfWeapon, Collider other);
    }

    /// <summary>
    /// Relay leve adicionado AUTOMATICAMENTE por cada componente Clash aos Colliders trigger
    /// da sua própria arma (espada do Player ou arma do enemy).
    ///
    /// O Unity só entrega callbacks de trigger ao GameObject que TEM o Collider, por isso
    /// o componente Clash (que vive no objecto da espada, acima dos colliders) não consegue
    /// "ver" as colisões directamente — este relay faz a ponte (mesmo padrão do
    /// EnemyWeaponHitboxTriggerRelay do PR #47).
    ///
    /// Não colocar manualmente: cada SwordClashController regista os colliders da sua arma
    /// e liga os relays em runtime (Awake).
    /// </summary>
    [DisallowMultipleComponent]
    public class SwordClashRelay : MonoBehaviour
    {
        private ISwordClashContactHandler _handler;

        public void Bind(ISwordClashContactHandler handler)
        {
            _handler = handler;
        }

        private void OnTriggerEnter(Collider other) => Report(other);

        private void OnTriggerStay(Collider other) => Report(other);

        private void Report(Collider other)
        {
            if (_handler == null || other == null) return;
            _handler.ReportWeaponContact(gameObject, other);
        }
    }
}
