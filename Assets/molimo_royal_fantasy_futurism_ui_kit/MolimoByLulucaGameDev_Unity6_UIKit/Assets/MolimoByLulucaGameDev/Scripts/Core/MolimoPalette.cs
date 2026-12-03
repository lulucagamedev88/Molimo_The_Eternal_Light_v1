using UnityEngine;

namespace MolimoByLulucaGameDev
{
    /// <summary>
    /// Paleta cromática oficial consolidada de MOLIMO — A Luz Eterna (disciplina 60-30-10).
    /// </summary>
    public static class MolimoPalette
    {
        // 60% Fundos & Pedra
        public static readonly Color ObsidianVoid   = FromHex("#110F0D");
        public static readonly Color CharcoalBasalt = FromHex("#1A1714");
        public static readonly Color WeatheredUmber = FromHex("#26211B");
        public static readonly Color AncestralStone = FromHex("#332C24");
        public static readonly Color DeepChamber    = FromHex("#14110E");
        public static readonly Color InsetPanel     = FromHex("#1D1915");

        // 30% Marfim, Bronze & Terra
        public static readonly Color RoyalIvory       = FromHex("#F4EFE4");
        public static readonly Color AgedParchment    = FromHex("#D6CCB8");
        public static readonly Color SandDust         = FromHex("#A89B82");
        public static readonly Color EarthUmber       = FromHex("#5E4B38");
        public static readonly Color DeepBronze       = FromHex("#7A5A32");

        // 10% Ouro Real & Acentos Naturais / Vitais
        public static readonly Color AntiqueGold    = FromHex("#C99E4C");
        public static readonly Color ChampagneGold  = FromHex("#E8CD8A");
        public static readonly Color OliveMoss      = FromHex("#5B6E43");
        public static readonly Color GuardianSage   = FromHex("#7B9456");
        public static readonly Color SolarAmber     = FromHex("#C98A32");
        public static readonly Color DarkRuby       = FromHex("#7C2424");
        public static readonly Color RubyHighlight  = FromHex("#A83B3B");
        public static readonly Color RubyShadow     = FromHex("#4A1212");
        public static readonly Color TerracottaClay = FromHex("#9E4737");
        public static readonly Color CriticalAlert  = FromHex("#E07A68");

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
