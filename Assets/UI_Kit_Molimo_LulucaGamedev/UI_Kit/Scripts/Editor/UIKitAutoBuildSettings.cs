using System.Collections.Generic;
using System.IO;
using UnityEditor;

namespace MolimoByLulucaGameDev
{
    /// <summary>
    /// Regista automaticamente as 8 cenas de Assets/UI_Kit/Scenes/ no EditorBuildSettings
    /// assim que o pacote é importado ou o Editor compila, garantindo que Slot 01 -> Inserir Nome ->
    /// Cutscene -> HUD funcionem imediatamente sem configuração manual.
    /// </summary>
    [InitializeOnLoad]
    public static class UIKitAutoBuildSettings
    {
        private static string ResolveScenesDir()
        {
            string[] guids = AssetDatabase.FindAssets("UIKitAutoBuildSettings t:MonoScript");
            for (int i = 0; i < guids.Length; i++)
            {
                string p = AssetDatabase.GUIDToAssetPath(guids[i]).Replace('\\', '/');
                if (p.EndsWith("/Scripts/Editor/UIKitAutoBuildSettings.cs", System.StringComparison.OrdinalIgnoreCase))
                {
                    string root = p.Substring(0, p.Length - "/Scripts/Editor/UIKitAutoBuildSettings.cs".Length);
                    return root + "/Scenes";
                }
            }
            const string targetDir = "Assets/UI_Kit_Molimo_LulucaGamedev/UI_Kit/Scenes";
            if (Directory.Exists(targetDir)) return targetDir;
            return "Assets/UI_Kit/Scenes";
        }

        private static readonly string[] OrderedScenes =
        {
            "UIKit_MainMenu",
            "UIKit_Registration",
            "UIKit_Cutscene",
            "UIKit_HUD",
            "UIKit_WorldMap",
            "UIKit_Inventory",
            "UIKit_Equipment",
            "UIKit_Shop"
        };

        static UIKitAutoBuildSettings()
        {
            EditorApplication.delayCall += EnsureScenesRegistered;
        }

        [MenuItem("Molimo/Register UI_Kit Scenes in Build Settings", false, 25)]
        public static void EnsureScenesRegistered()
        {
            string scenesDir = ResolveScenesDir();
            var existing = EditorBuildSettings.scenes;
            var pathSet = new HashSet<string>();
            var merged = new List<EditorBuildSettingsScene>();

            if (existing != null)
            {
                for (int i = 0; i < existing.Length; i++)
                {
                    var sc = existing[i];
                    if (sc != null && !string.IsNullOrEmpty(sc.path))
                    {
                        merged.Add(sc);
                        pathSet.Add(sc.path.Replace('\\', '/'));
                    }
                }
            }

            bool changed = false;
            for (int i = 0; i < OrderedScenes.Length; i++)
            {
                string fullPath = $"{scenesDir}/{OrderedScenes[i]}.unity";
                if (!File.Exists(fullPath)) continue;

                if (!pathSet.Contains(fullPath))
                {
                    merged.Add(new EditorBuildSettingsScene(fullPath, true));
                    pathSet.Add(fullPath);
                    changed = true;
                }
                else
                {
                    // Garante que a cena está ativada
                    for (int j = 0; j < merged.Count; j++)
                    {
                        if (merged[j].path.Replace('\\', '/') == fullPath && !merged[j].enabled)
                        {
                            merged[j].enabled = true;
                            changed = true;
                        }
                    }
                }
            }

            if (changed)
            {
                EditorBuildSettings.scenes = merged.ToArray();
            }
        }
    }
}
