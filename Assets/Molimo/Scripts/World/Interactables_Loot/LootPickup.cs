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

        private PlayerProgression _progressionCache;

        /// <summary>
        /// Define o loot desta orbe em runtime — usado pelo LootDropper para propagar o
        /// LootItem sorteado (ex.: XP de 15/45/100 conforme o inimigo) à orbe instanciada.
        /// </summary>
        public void SetLootItem(LootItem item)
        {
            if (item != null) lootItemData = item;
        }

        private void OnTriggerEnter(Collider other)
        {

            if ((playerLayer.value & (1 << other.gameObject.layer)) != 0 || other.CompareTag("Player"))
            {
                Pickup(other);
            }
        }

        /// <summary>
        /// Resolve o PlayerProgression a partir do collider atingido com fallback em cadeia
        /// (o collider pode ser um filho/arma do Player, não a raiz). Com cache — o Player
        /// não muda durante a sessão.
        /// </summary>
        private PlayerProgression ResolveProgression(Collider hit)
        {
            if (_progressionCache != null) return _progressionCache;

            PlayerProgression progression = hit.GetComponent<PlayerProgression>();
            if (progression == null) progression = hit.GetComponentInParent<PlayerProgression>();
            if (progression == null) progression = hit.GetComponentInChildren<PlayerProgression>();
            if (progression == null) progression = FindFirstObjectByType<PlayerProgression>(FindObjectsInactive.Include);

            // Último recurso: auto-bootstrap no root do collider (a HUD costuma já ter
            // criado o componente no Awake dela — este ramo cobre cenas sem HUD).
            if (progression == null)
            {
                progression = hit.transform.root.gameObject.AddComponent<PlayerProgression>();
                Debug.Log($"[LootPickup] PlayerProgression auto-criado em '{hit.transform.root.name}'.", progression);
            }

            _progressionCache = progression;
            return progression;
        }

        private void Pickup(Collider player)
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
                PlayerProgression progression = ResolveProgression(player);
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
                var playerInventory = player.GetComponentInParent<PlayerInventory>();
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
