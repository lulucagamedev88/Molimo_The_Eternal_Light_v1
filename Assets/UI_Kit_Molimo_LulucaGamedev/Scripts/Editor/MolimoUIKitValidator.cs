#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace MolimoByLulucaGameDev.Editor
{
    /// <summary>
    /// Validador de integridade do pacote UI_Kit_Molimo_LulucaGamedev (Unity 6.5).
    /// </summary>
    public static class MolimoUIKitValidator
    {
        private const string KitRoot = "Assets/UI_Kit_Molimo_LulucaGamedev";

        [MenuItem("Molimo/UI Kit v2/3. Validar GUIDs & Integridade")]
        public static void ValidatePackage()
        {
            if (!Directory.Exists(KitRoot))
            {
                Debug.LogError($"[Molimo v2] Pasta {KitRoot} não encontrada.");
                return;
            }

            Dictionary<string, string> guids = new Dictionary<string, string>();
            int missingMeta = 0;
            int dupGuids = 0;

            foreach (string entry in Directory.EnumerateFileSystemEntries(KitRoot, "*", SearchOption.AllDirectories))
            {
                string norm = entry.Replace("\\", "/");
                if (norm.EndsWith(".meta")) continue;
                string meta = norm + ".meta";
                if (!File.Exists(meta)) { missingMeta++; continue; }
                foreach (string line in File.ReadAllLines(meta))
                {
                    if (line.StartsWith("guid:"))
                    {
                        string g = line.Substring(5).Trim();
                        if (guids.ContainsKey(g)) dupGuids++;
                        else guids[g] = norm;
                        break;
                    }
                }
            }

            StringBuilder sb = new StringBuilder();
            sb.AppendLine("=== VALIDAÇÃO UI_Kit_Molimo_LulucaGamedev (UNITY 6.5) ===");
            sb.AppendLine($"GUIDs únicos: {guids.Count} | .meta em falta: {missingMeta} | Duplicados: {dupGuids}");
            int legacyHits = 0;
            string[] forbidden = { "PixelButtonVisuals", "btn_sil_", "ornament_corner_tl", "menu_logo_crest", "equip_guardian_diagram" };
            foreach (string entry in Directory.EnumerateFiles(KitRoot, "*.*", SearchOption.AllDirectories))
            {
                if (!entry.EndsWith(".cs") && !entry.EndsWith(".prefab") && !entry.EndsWith(".unity")) continue;
                string content = File.ReadAllText(entry);
                foreach (string f in forbidden)
                {
                    if (content.Contains(f)) { legacyHits++; Debug.LogWarning($"[Molimo Legacy] {f} em {entry}"); }
                }
            }
            sb.AppendLine($"Referências antigas encontradas: {legacyHits}");
            Debug.Log(sb.ToString());
        }
    }
}
#endif
