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
                Pickup(other.gameObject);
            }
        }

        private void Pickup(GameObject player)
        {
            if (lootItemData == null)
            {
                Debug.LogWarning($"{name}: LootPickup not has the LootItem assigned.");
                return;
            }

            Debug.Log($"Item coletado: {lootItemData.itemName}");

            // Loot de XP (xpValue > 0): envia o valor ao PlayerProgression (barra de XP /
            // desbloqueio do Combo04) em vez de entrar no inventário.
            if (lootItemData.xpValue > 0)
            {
                var progression = player.GetComponentInParent<PlayerProgression>();
                if (progression != null)
                {
                    progression.AddXp(lootItemData.xpValue);
                }
                else
                {
                    Debug.LogWarning($"{name}: PlayerProgression não encontrado no Player — XP não aplicado.");
                }
            }
            else
            {
                var playerInventory = player.GetComponent<PlayerInventory>();
                if (playerInventory != null)
                {
                    playerInventory.AddItem(lootItemData);
                }
            }

            if (destroyOnPickup)
            {
                Destroy(gameObject);
            }
        }
    }
}
