using System;
using System.Collections.Generic;
using UnityEngine;

namespace MolimoByLulucaGameDev
{
    [Serializable]
    public struct DemoInventorySeed
    {
        public MolimoItemSO item;
        [Min(1)] public int quantity;
    }

    [Serializable]
    public struct DemoEquipmentSeed
    {
        public EquipmentSlotType slotType;
        public MolimoItemSO item;
    }

    [Serializable]
    public struct DemoShopSeed
    {
        public MolimoItemSO item;
        [Min(0)] public int stock;
    }

    /// <summary>
    /// Base de dados isolada para a cena de demonstração Molimo_UI_Demo.
    /// </summary>
    [CreateAssetMenu(fileName = "MolimoDemoDatabase", menuName = "Molimo/Data/Demo Database", order = 2)]
    public class MolimoDemoDatabaseSO : ScriptableObject
    {
        [Header("Estado Inicial de Demonstração")]
        [SerializeField] [Min(0)] private int startingAurum = 1450;
        [SerializeField] private List<DemoInventorySeed> initialInventory = new List<DemoInventorySeed>();
        [SerializeField] private List<DemoEquipmentSeed> initialEquipment = new List<DemoEquipmentSeed>();
        [SerializeField] private List<DemoShopSeed> initialShopStock = new List<DemoShopSeed>();

        public int StartingAurum => startingAurum;
        public IReadOnlyList<DemoInventorySeed> InitialInventory => initialInventory;
        public IReadOnlyList<DemoEquipmentSeed> InitialEquipment => initialEquipment;
        public IReadOnlyList<DemoShopSeed> InitialShopStock => initialShopStock;

        public void ConfigureRuntime(
            int aurum,
            List<DemoInventorySeed> inventory,
            List<DemoEquipmentSeed> equipment,
            List<DemoShopSeed> shop)
        {
            startingAurum = Mathf.Max(0, aurum);
            initialInventory = inventory ?? new List<DemoInventorySeed>();
            initialEquipment = equipment ?? new List<DemoEquipmentSeed>();
            initialShopStock = shop ?? new List<DemoShopSeed>();
        }
    }
}
