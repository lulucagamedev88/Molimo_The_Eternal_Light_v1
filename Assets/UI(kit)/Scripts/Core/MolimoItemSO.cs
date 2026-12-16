using System;
using System.Collections.Generic;
using UnityEngine;

namespace MolimoByLulucaGameDev
{
    [Serializable]
    public struct ItemStatEntry
    {
        public string label;
        public string value;
        public int numericAttackBonus;
        public int numericDefenseBonus;
        public int numericResonanceBonus;
        public float numericSpeedMultiplier;
    }

    /// <summary>
    /// Definição reutilizável de item para Inventário, Equipamento e Loja.
    /// </summary>
    [CreateAssetMenu(fileName = "MolimoItem", menuName = "Molimo/Data/Item Definition", order = 1)]
    public class MolimoItemSO : ScriptableObject
    {
        [Header("Identidade")]
        [SerializeField] private string itemId;
        [SerializeField] private string displayName;
        [SerializeField] private ItemCategory category = ItemCategory.Reliquias;
        [SerializeField] private ItemRarity rarity = ItemRarity.Comum;
        [SerializeField] private Sprite icon;

        [Header("Economia & Empilhamento")]
        [SerializeField] [Min(0)] private int price = 100;
        [SerializeField] [Min(1)] private int maxStack = 1;
        [SerializeField] [Range(0.1f, 1f)] private float sellMultiplier = 0.6f;

        [Header("Equipamento & Uso")]
        [SerializeField] private EquipmentSlotType equipSlot = EquipmentSlotType.None;
        [SerializeField] private bool isConsumable;

        [Header("Descrição & Atributos")]
        [SerializeField] [TextArea(3, 6)] private string description;
        [SerializeField] private List<ItemStatEntry> stats = new List<ItemStatEntry>();

        public string ItemId => itemId;
        public string DisplayName => displayName;
        public ItemCategory Category => category;
        public ItemRarity Rarity => rarity;
        public Sprite Icon => icon;
        public int Price => price;
        public int SellPrice => Mathf.Max(1, Mathf.FloorToInt(price * sellMultiplier));
        public int MaxStack => maxStack;
        public EquipmentSlotType EquipSlot => equipSlot;
        public bool IsConsumable => isConsumable || category == ItemCategory.Consumiveis;
        public string Description => description;
        public IReadOnlyList<ItemStatEntry> Stats => stats;

        public void ConfigureRuntime(
            string id,
            string nameValue,
            ItemCategory itemCategory,
            ItemRarity itemRarity,
            Sprite itemIcon,
            int itemPrice,
            int stackLimit,
            EquipmentSlotType slot,
            bool consumable,
            string itemDescription,
            List<ItemStatEntry> itemStats)
        {
            itemId = id;
            displayName = nameValue;
            category = itemCategory;
            rarity = itemRarity;
            icon = itemIcon;
            price = itemPrice;
            maxStack = Mathf.Max(1, stackLimit);
            equipSlot = slot;
            isConsumable = consumable;
            description = itemDescription;
            stats = itemStats ?? new List<ItemStatEntry>();
        }
    }
}
