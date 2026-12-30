using UnityEngine;

namespace MolimoByLulucaGameDev
{
    /// <summary>
    /// Paleta oficial MOLIMO — Desolate Royal Fantasy (60/30/10),
    /// espelhada diretamente do Preview web (src/styles.css).
    /// </summary>
    public static class UIKitPalette
    {
        // 60% Fundos & Pedra
        public static readonly Color VoidDeep        = Hex("#070504");
        public static readonly Color Void            = Hex("#0B0907");
        public static readonly Color Obsidian        = Hex("#0D0B09");
        public static readonly Color Basalt          = Hex("#14110E");
        public static readonly Color Umbra           = Hex("#1D1712");
        public static readonly Color Stone           = Hex("#282119");

        // 30% Marfim, Bronze & Terra
        public static readonly Color Ivory           = Hex("#EFE3C8");
        public static readonly Color Parchment       = Hex("#D8C7A4");
        public static readonly Color Sand            = Hex("#A69578");
        public static readonly Color SandMuted       = Hex("#786A54");
        public static readonly Color Earth           = Hex("#5B4732");
        public static readonly Color Bronze          = Hex("#7A5E3B");

        // 10% Ouro Real & Acentos Naturais
        public static readonly Color Gold            = Hex("#C8A25A");
        public static readonly Color Champagne       = Hex("#E6D3A3");
        public static readonly Color ChampagneWarm   = Hex("#F2E4BD");
        public static readonly Color ChampagneBright = Hex("#F7EDD0");
        public static readonly Color ChampagneStam   = Hex("#DFCFA6");
        public static readonly Color AmberSolar      = Hex("#C99848");
        public static readonly Color Ruby            = Hex("#8C2D2D");
        public static readonly Color RubyTrail       = Hex("#4A1212");
        public static readonly Color RubyHighlight   = Hex("#C94E4E");
        public static readonly Color Danger          = Hex("#A83B3B");

        // Translúcidos para UI sem contornos pesados (outline-free)
        public static readonly Color HudClusterBg    = new Color(0.043f, 0.035f, 0.027f, 0.54f);
        public static readonly Color BarTrackBg      = new Color(0.051f, 0.043f, 0.035f, 0.88f);
        public static readonly Color ModalBackdrop   = new Color(0.027f, 0.020f, 0.016f, 0.82f);
        public static readonly Color HairlineBronze  = new Color(0.478f, 0.369f, 0.231f, 0.42f);
        public static readonly Color HairlineGold    = new Color(0.784f, 0.635f, 0.353f, 0.68f);
        public static readonly Color SubtitleBg      = new Color(0.043f, 0.035f, 0.027f, 0.78f);

        public static Color Hex(string hex)
        {
            if (ColorUtility.TryParseHtmlString(hex, out Color color))
                return color;
            return Color.magenta;
        }

        public static Color ForRarity(string rarity)
        {
            switch (rarity)
            {
                case "Sagrado": return Gold;
                case "Nobre":   return ChampagneStam;
                default:        return Bronze;
            }
        }

        public static Color ForMapState(string state)
        {
            switch (state)
            {
                case "Descoberto":   return ChampagneStam;
                case "Em Progresso": return AmberSolar;
                default:             return RubyHighlight;
            }
        }
    }
}
