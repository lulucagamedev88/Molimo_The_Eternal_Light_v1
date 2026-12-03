#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace MolimoByLulucaGameDev
{
    /// <summary>
    /// Utilitário de Editor para Unity 6.5: cria o UIAudioLibrary.asset povoado com
    /// os 46 ficheiros WAV, valida as definições de importação e gera o prefab UIAudioManager.
    /// </summary>
    public static class MolimoAudioSetupWindow
    {
        private const string KitRoot = "Assets/MOLIMO/UI";
        private const string AudioRoot = KitRoot + "/Audio";
        private const string LibraryAssetPath = KitRoot + "/ScriptableObjects/Audio/UIAudioLibrary.asset";
        private const string ManagerPrefabPath = KitRoot + "/Prefabs/Common/Molimo_UIAudioManager.prefab";

        [MenuItem("Molimo/Audio/1. Configurar Importação dos 46 WAVs")]
        public static void ConfigureAudioImportSettings()
        {
            string[] guids = AssetDatabase.FindAssets("t:AudioClip", new[] { AudioRoot });
            int updated = 0;

            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                AudioImporter importer = AssetImporter.GetAtPath(path) as AudioImporter;
                if (importer == null) continue;

                bool isLongTransition = path.Contains("/Transitions/") || path.Contains("UI_Loading_");
                AudioImporterSampleSettings settings = importer.defaultSampleSettings;
                settings.loadType = isLongTransition
                    ? AudioClipLoadType.CompressedInMemory
                    : AudioClipLoadType.DecompressOnLoad;
                settings.compressionFormat = AudioCompressionFormat.PCM;
                settings.quality = 1.0f;

                importer.defaultSampleSettings = settings;
                importer.loadInBackground = isLongTransition;
                importer.SaveAndReimport();
                updated++;
            }

            Debug.Log($"[Molimo Audio] Definições de importação atualizadas em {updated} ficheiros WAV.");
        }

        [MenuItem("Molimo/Audio/2. Criar UIAudioLibrary.asset e Povoar WAVs")]
        public static UIAudioLibrary CreateAndPopulateLibrary()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(LibraryAssetPath) ?? "Assets");

            UIAudioLibrary library = AssetDatabase.LoadAssetAtPath<UIAudioLibrary>(LibraryAssetPath);
            if (library == null)
            {
                library = ScriptableObject.CreateInstance<UIAudioLibrary>();
                AssetDatabase.CreateAsset(library, LibraryAssetPath);
            }

            var entries = new List<UISoundEntry>();
            string[] guids = AssetDatabase.FindAssets("t:AudioClip", new[] { AudioRoot });

            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                string fileName = Path.GetFileNameWithoutExtension(path);
                if (!Enum.TryParse(fileName, out UISoundId soundId)) continue;

                AudioClip clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
                UIAudioCategory category = ResolveCategoryFromPath(path);

                entries.Add(new UISoundEntry
                {
                    soundId = soundId,
                    category = category,
                    clip = clip,
                    defaultVolume = soundId == UISoundId.UI_Button_Hover ? 0.55f : 0.85f,
                    pitchVariance = soundId.ToString().Contains("Transition") ? 0.01f : 0.03f,
                    cooldownSeconds = soundId == UISoundId.UI_Button_Hover ? 0.065f : 0.04f,
                    maxSimultaneousVoices = 2
                });
            }

            entries.Sort((a, b) => a.soundId.CompareTo(b.soundId));
            library.SetEntries(entries);
            EditorUtility.SetDirty(library);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log($"[Molimo Audio] UIAudioLibrary criada com {entries.Count} efeitos em {LibraryAssetPath}.");
            return library;
        }

        [MenuItem("Molimo/Audio/3. Criar Prefab UIAudioManager")]
        public static void CreateAudioManagerPrefab()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(ManagerPrefabPath) ?? "Assets");
            UIAudioLibrary library = CreateAndPopulateLibrary();

            GameObject root = new GameObject("Molimo_UIAudioManager");
            UIAudioSettings settings = root.AddComponent<UIAudioSettings>();
            UIAudioManager manager = root.AddComponent<UIAudioManager>();

            SerializedObject so = new SerializedObject(manager);
            so.FindProperty("audioLibrary").objectReferenceValue = library;
            so.FindProperty("audioSettings").objectReferenceValue = settings;
            so.ApplyModifiedPropertiesWithoutUndo();

            PrefabUtility.SaveAsPrefabAsset(root, ManagerPrefabPath);
            UnityEngine.Object.DestroyImmediate(root);
            AssetDatabase.SaveAssets();

            Debug.Log($"[Molimo Audio] Prefab UIAudioManager criado em {ManagerPrefabPath}. Associe o grupo UI do AudioMixer no Inspector.");
        }

        private static UIAudioCategory ResolveCategoryFromPath(string assetPath)
        {
            if (assetPath.Contains("/Buttons/")) return UIAudioCategory.Buttons;
            if (assetPath.Contains("/Navigation/") || assetPath.Contains("/Keyboard/")) return UIAudioCategory.Navigation;
            if (assetPath.Contains("/Notifications/")) return UIAudioCategory.HUD;
            if (assetPath.Contains("/Menus/")) return UIAudioCategory.Menus;
            if (assetPath.Contains("/HUD/")) return UIAudioCategory.HUD;
            if (assetPath.Contains("/Inventory/")) return UIAudioCategory.Inventory;
            if (assetPath.Contains("/Equipment/")) return UIAudioCategory.Equipment;
            if (assetPath.Contains("/Shop/")) return UIAudioCategory.Shop;
            if (assetPath.Contains("/WorldMap/")) return UIAudioCategory.WorldMap;
            if (assetPath.Contains("UI_Loading_")) return UIAudioCategory.LoadingScreen;
            return UIAudioCategory.TransitionCanvas;
        }
    }
}
#endif
