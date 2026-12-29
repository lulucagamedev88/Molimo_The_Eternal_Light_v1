using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace MolimoByLulucaGameDev.Editor
{
    /// <summary>
    /// Registra automaticamente as 4 cenas oficiais do UI Kit na Scene List do Build Profiles (Unity 6.5)
    /// sem remover nem reordenar cenas já adicionadas pelo projeto.
    /// </summary>
    [InitializeOnLoad]
    public static class MolimoBuildProfileSetup
    {
        private static readonly string[] RequiredScenePaths =
        {
            "Assets/UI_Kit_Molimo_LulucaGamedev/Scenes/MainMenu/MainMenu.unity",
            "Assets/UI_Kit_Molimo_LulucaGamedev/Scenes/PlayerRegistration/PlayerRegistration.unity",
            "Assets/UI_Kit_Molimo_LulucaGamedev/Scenes/Cutscene/Cutscene.unity",
            "Assets/UI_Kit_Molimo_LulucaGamedev/Scenes/GameplayHUD/GameplayHUD.unity"
        };

        private static bool _checkedThisLoad;

        static MolimoBuildProfileSetup()
        {
            EditorApplication.delayCall += () =>
            {
                if (_checkedThisLoad || EditorApplication.isPlayingOrWillChangePlaymode) return;
                _checkedThisLoad = true;
                EnsureScenesRegistered(logIfAlreadyOk: false);
            };
        }

        [MenuItem("Molimo/UI Kit v2/4. Registrar Cenas no Build Profile")]
        public static void RegisterScenesMenuItem()
        {
            EnsureScenesRegistered(logIfAlreadyOk: true);
        }

        public static void EnsureScenesRegistered(bool logIfAlreadyOk)
        {
            List<EditorBuildSettingsScene> scenes = EditorBuildSettings.scenes != null
                ? EditorBuildSettings.scenes.ToList()
                : new List<EditorBuildSettingsScene>();

            int added = 0;
            int enabledCount = 0;

            foreach (string path in RequiredScenePaths)
            {
                if (!File.Exists(path))
                {
                    Debug.LogWarning($"[MolimoBuildProfileSetup] Cena não encontrada no projeto: {path}");
                    continue;
                }

                EditorBuildSettingsScene existing = scenes.FirstOrDefault(
                    s => string.Equals(s.path.Replace("\\", "/"), path, System.StringComparison.OrdinalIgnoreCase));

                if (existing == null)
                {
                    scenes.Add(new EditorBuildSettingsScene(path, true));
                    added++;
                }
                else if (!existing.enabled)
                {
                    existing.enabled = true;
                    enabledCount++;
                }
            }

            if (added > 0 || enabledCount > 0)
            {
                EditorBuildSettings.scenes = scenes.ToArray();
                Debug.Log($"[MolimoBuildProfileSetup] Build Profiles atualizado: {added} cena(s) adicionada(s), {enabledCount} reativada(s).");
            }
            else if (logIfAlreadyOk)
            {
                Debug.Log("[MolimoBuildProfileSetup] Todas as 4 cenas do UI Kit já estão registradas e ativas no Build Profile.");
            }
        }
    }
}
