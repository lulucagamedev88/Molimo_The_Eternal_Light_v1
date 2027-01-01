#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace MolimoByLulucaGameDev
{
    /// <summary>
    /// Utilitário de Editor para Unity 6.5: configura os 3 WAVs oficiais em Assets/UI_Kit_Molimo_LulucaGamedev/Audio/,
    /// gera UIAudioLibrary.asset e reconstrói o prefab Molimo_UIAudioManager.
    /// </summary>
    public static class MolimoAudioSetupWindow
    {
        private const string KitRoot = "Assets/UI_Kit_Molimo_LulucaGamedev";
        private const string AudioRoot = KitRoot + "/Audio";
        private const string LibraryAssetPath = KitRoot + "/ScriptableObjects/Audio/UIAudioLibrary.asset";
        private const string ManagerPrefabPath = KitRoot + "/Prefabs/Common/Molimo_UIAudioManager.prefab";

        [MenuItem("Molimo/Audio/1. Configurar Importação dos 3 WAVs UI")]
        public static void ConfigureAudioImportSettings()
        {
            string[] guids = AssetDatabase.FindAssets("t:AudioClip", new[] { AudioRoot });
            int updated = 0;

            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                AudioImporter importer = AssetImporter.GetAtPath(path) as AudioImporter;
                if (importer == null) continue;

                AudioImporterSampleSettings settings = importer.defaultSampleSettings;
                settings.loadType = AudioClipLoadType.DecompressOnLoad;
                settings.compressionFormat = AudioCompressionFormat.PCM;
                settings.quality = 1.0f;

                importer.defaultSampleSettings = settings;
                importer.loadInBackground = false;
                importer.SaveAndReimport();
                updated++;
            }

            Debug.Log($"[Molimo Audio] Definições de importação atualizadas em {updated} ficheiros WAV em {AudioRoot}.");
        }

        [MenuItem("Molimo/Audio/2. Atualizar UIAudioLibrary.asset (3 Sons UI)")]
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

                entries.Add(new UISoundEntry
                {
                    soundId = soundId,
                    category = UIAudioCategory.SharedUI,
                    clip = clip,
                    defaultVolume = soundId == UISoundId.UI_Select ? 0.65f : 0.85f,
                    pitchVariance = 0.02f,
                    cooldownSeconds = soundId == UISoundId.UI_Select ? 0.055f : 0.04f,
                    maxSimultaneousVoices = 1
                });
            }

            entries.Sort((a, b) => a.soundId.CompareTo(b.soundId));
            library.SetEntries(entries);
            EditorUtility.SetDirty(library);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log($"[Molimo Audio] UIAudioLibrary atualizada com {entries.Count} sons em {LibraryAssetPath}.");
            return library;
        }

        [MenuItem("Molimo/Audio/3. Criar Prefab UIAudioManager")]
        public static void CreateAudioManagerPrefab()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(ManagerPrefabPath) ?? "Assets");
            UIAudioLibrary library = CreateAndPopulateLibrary();

            GameObject root = new GameObject("Molimo_UIAudioManager");
            AudioSource source = root.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f;

            UIAudioSettings settings = root.AddComponent<UIAudioSettings>();
            UIAudioManager manager = root.AddComponent<UIAudioManager>();

            SerializedObject so = new SerializedObject(manager);
            so.FindProperty("audioLibrary").objectReferenceValue = library;
            so.FindProperty("audioSettings").objectReferenceValue = settings;
            so.FindProperty("primaryUiSource").objectReferenceValue = source;
            so.ApplyModifiedPropertiesWithoutUndo();

            PrefabUtility.SaveAsPrefabAsset(root, ManagerPrefabPath);
            UnityEngine.Object.DestroyImmediate(root);
            AssetDatabase.SaveAssets();

            Debug.Log($"[Molimo Audio] Prefab UIAudioManager criado em {ManagerPrefabPath}.");
        }
    }
}
#endif
