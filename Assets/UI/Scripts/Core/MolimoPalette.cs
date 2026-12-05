using UnityEngine;

namespace MolimoByLulucaGameDev
{
    /// <summary>
    /// Paleta cromática oficial consolidada de MOLIMO — A Luz Eterna (disciplina 60-30-10).
    /// </summary>
    public static class MolimoPalette
    {
        // 60% Fundos & Pedra (Obsidiana-Sepia Desolada)
        public static readonly Color ObsidianVoid   = FromHex("#0D0B09");
        public static readonly Color CharcoalBasalt = FromHex("#14110E");
        public static readonly Color WeatheredUmber = FromHex("#1D1712");
        public static readonly Color AncestralStone = FromHex("#282119");
        public static readonly Color DeepChamber    = FromHex("#120E0B");
        public static readonly Color InsetPanel     = FromHex("#17130F");

        // 30% Marfim, Bronze & Terra
        public static readonly Color RoyalIvory       = FromHex("#EFE3C8");
        public static readonly Color AgedParchment    = FromHex("#D8C7A4");
        public static readonly Color SandDust         = FromHex("#A69578");
        public static readonly Color EarthUmber       = FromHex("#5B4732");
        public static readonly Color DeepBronze       = FromHex("#7A5E3B");

        // 10% Ouro Real & Acentos Vitais Desolados
        public static readonly Color AntiqueGold    = FromHex("#C8A25A");
        public static readonly Color ChampagneGold  = FromHex("#E6D3A3");
        public static readonly Color OliveMoss      = FromHex("#DFCFA6");
        public static readonly Color GuardianSage   = FromHex("#EBD8AE");
        public static readonly Color SolarAmber     = FromHex("#C99848");
        public static readonly Color DarkRuby       = FromHex("#8C2D2D");
        public static readonly Color RubyHighlight  = FromHex("#A83B3B");
        public static readonly Color RubyShadow     = FromHex("#4A1212");
        public static readonly Color TerracottaClay = FromHex("#8C2D2D");
        public static readonly Color CriticalAlert  = FromHex("#C76D5C");

        public static Color GetRarityAccent(ItemRarity rarity)
        {
            return rarity switch
            {
                ItemRarity.Sagrado => ChampagneGold,
                ItemRarity.Nobre => AntiqueGold,
                _ => AgedParchment
            };
        }

        public static string GetCategoryLabel(ItemCategory category)
        {
            return category switch
            {
                ItemCategory.Armas => "Armas",
                ItemCategory.Escudos => "Escudos",
                ItemCategory.Armaduras => "Armaduras",
                ItemCategory.Reliquias => "Relíquias",
                ItemCategory.Consumiveis => "Consumíveis",
                _ => "Todos"
            };
        }

        public static string GetRarityLabel(ItemRarity rarity)
        {
            return rarity switch
            {
                ItemRarity.Sagrado => "Sagrado",
                ItemRarity.Nobre => "Nobre",
                _ => "Comum"
            };
        }

        public static string GetSlotLabel(EquipmentSlotType slotType)
        {
            return slotType switch
            {
                EquipmentSlotType.Diadema => "Diadema",
                EquipmentSlotType.Peitoral => "Peitoral",
                EquipmentSlotType.Manto => "Manto",
                EquipmentSlotType.Grevas => "Grevas",
                EquipmentSlotType.ArmaPrincipal => "Arma Principal",
                EquipmentSlotType.EscudoAncestral => "Escudo",
                EquipmentSlotType.Amuleto => "Amuleto",
                EquipmentSlotType.Anel => "Anel",
                _ => "Nenhum"
            };
        }

        private static Color FromHex(string hex)
        {
            return ColorUtility.TryParseHtmlString(hex, out Color c) ? c : Color.white;
        }
    }
}
