using UnityEngine;

namespace MolimoByLulucaGameDev
{
    [CreateAssetMenu(
        fileName = "NewLootItem",
        menuName = "Molimo/Loot/Loot Item"
    )]

    public class LootItem : ScriptableObject
    {
        [Header("Item Information")]
        public string itemName;

        [TextArea]
        public string description;

        [Header("XP")]
        [Tooltip("XP dado ao Player ao coletar este loot (0 = não é loot de XP).\n" +
                 "Loot com xpValue > 0 vai para o PlayerProgression em vez do inventário.")]
        public int xpValue = 0;

        [Header("visual")]
        public Sprite icon;

        [Header("World")]
        public GameObject itemPrefab;
    }
}
