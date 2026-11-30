using UnityEngine;

namespace MolimoByLulucaGameDev
{
    /// <summary>
    /// Relay de triggers da <see cref="EnemyWeaponHitbox"/>.
    ///
    /// PORQUÊ: o Unity só entrega OnTriggerEnter/OnTriggerStay ao GameObject que TEM o Collider
    /// (e ao Rigidbody associado). Se a EnemyWeaponHitbox estiver no osso da espada e o Collider
    /// trigger num filho (ex.: HitPoint), o script no pai NUNCA recebe os callbacks.
    ///
    /// A EnemyWeaponHitbox adiciona este relay automaticamente (no Awake) a cada GameObject filho
    /// que tenha um Collider em Trigger — o relay encaminha os eventos para a hitbox dona.
    /// Não é preciso configurar nada: é gerido 100% pela EnemyWeaponHitbox.
    /// </summary>
    [DisallowMultipleComponent]
    public class EnemyWeaponHitboxTriggerRelay : MonoBehaviour
    {
        private EnemyWeaponHitbox _hitbox;

        /// <summary>Liga o relay à hitbox dona. Sem hitbox, o relay é inofensivo.</summary>
        public void Bind(EnemyWeaponHitbox hitbox)
        {
            _hitbox = hitbox;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (_hitbox != null) _hitbox.NotifyTriggerEnter(other);
        }

        private void OnTriggerStay(Collider other)
        {
            if (_hitbox != null) _hitbox.NotifyTriggerStay(other);
        }
    }
}
