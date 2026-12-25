using UnityEngine;

namespace MolimoByLulucaGameDev
{
    [RequireComponent(typeof(Collider))]

    public class LootPickup : MonoBehaviour
    {
        [Header("Item Config")]
        [SerializeField] private LootItem lootItemData;

        [Header("Pickup Settings")]
        [SerializeField] private bool destroyOnPickup = true;
        [SerializeField] private LayerMask playerLayer;

        private void OnTriggerEnter(Collider other)
        {

            if ((playerLayer.value & (1 << other.gameObject.layer)) != 0 || other.CompareTag("Player"))
            {
                Pickup(other);
            }
        }

        private void Pickup(Collider player)
        {
            if (lootItemData == null)
            {
                Debug.LogWarning($"{name}: LootPickup not has the LootItem assigned.");
                return;
            }

            Debug.Log($"Item coletado: {lootItemData.itemName}");

            // Loot de vida/cura: entra no inventário do Player.
            // (XP é concedido diretamente no Die() dos inimigos — não passa por loot.)
            var playerInventory = player.GetComponentInParent<PlayerInventory>();
            if (playerInventory != null)
            {
                playerInventory.AddItem(lootItemData);
            }

            if (destroyOnPickup)
            {
                Destroy(gameObject);
            }
        }
    }
}
