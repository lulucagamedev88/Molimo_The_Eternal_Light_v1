#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace MolimoByLulucaGameDev.Editor
{
    /// <summary>
    /// Ferramenta completa de auditoria e validação para Unity 6.5 (EditorWindow + MenuItems).
    /// Verifica referências em falta, EventSystem, CanvasScaler, definições Pixel Art,
    /// biblioteca de áudio, hierarquia dos Prefabs, ficheiros .meta e GUIDs duplicados.
    /// </summary>
    public class UISetupValidator : EditorWindow
    {
        private const string KitRoot = "Assets/MOLIMO/UI";
        private Vector2 _scrollPos;
        private string _lastReport = "Clique num botão acima para executar a validação.";

        [MenuItem("Molimo/Validation/Abrir Setup & Validation Wizard")]
        public static void ShowWindow()
        {
            UISetupValidator win = GetWindow<UISetupValidator>("MOLIMO UI Validator");
            win.minSize = new Vector2(640f, 460f);
            win.Show();
        }

        [MenuItem("Molimo/Validation/Executar Auditoria Completa")]
        public static void RunFullValidationMenu()
        {
            string report = GenerateFullValidationReport(out int errorCount, out int warningCount);
            if (errorCount > 0)
            {
                Debug.LogError(report);
            }
            else if (warningCount > 0)
            {
                Debug.LogWarning(report);
            }
            else
            {
                Debug.Log(report);
            }
        }

        private void OnGUI()
        {
            EditorGUILayout.Space(8f);
            EditorGUILayout.LabelField("MOLIMO — A Luz Eterna | Unity 6.5 Setup & Validator", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox(
                "Auditoria completa para o pacote Assets/MOLIMO/UI: valida .meta/GUIDs, sprites Pixel Art, " +
                "clips WAV, UIAudioLibrary, Prefabs, Scenes, EventSystem e CanvasScaler.",
                MessageType.Info);

            EditorGUILayout.Space(6f);
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("1. Validar Tudo (Relatório)", GUILayout.Height(30f)))
            {
                _lastReport = GenerateFullValidationReport(out _, out _);
            }
            if (GUILayout.Button("2. Corrigir Sprites & Audio", GUILayout.Height(30f)))
            {
                MolimoGameFlowBuilder.ValidateAssetsAndAudio();
                _lastReport = GenerateFullValidationReport(out _, out _);
            }
            if (GUILayout.Button("3. Reconstruir Prefabs & Scenes", GUILayout.Height(30f)))
            {
                MolimoGameFlowBuilder.BuildAllScenesAndRegisterBuildProfiles();
                _lastReport = GenerateFullValidationReport(out _, out _);
            }
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.Space(8f);
            _scrollPos = EditorGUILayout.BeginScrollView(_scrollPos);
            EditorGUILayout.TextArea(_lastReport, GUILayout.ExpandHeight(true));
            EditorGUILayout.EndScrollView();
        }

        /// <summary>
        /// Executa a auditoria completa do pacote e devolve um relatório legível.
        /// </summary>
        public static string GenerateFullValidationReport(out int errors, out int warnings)
        {
            errors = 0;
            warnings = 0;
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("=== RELATÓRIO DE VALIDAÇÃO MOLIMO UI KIT (UNITY 6.5) ===");
            sb.AppendLine($"Raiz inspecionada: {KitRoot}");
            sb.AppendLine();

            // 1. Verificar ficheiros .meta e GUIDs duplicados
            CheckMetaAndGuids(sb, ref errors);

            // 2. Verificar Texturas e Sprites Pixel Art
            CheckSpriteImportSettings(sb, ref warnings);

            // 3. Verificar AudioClips e UIAudioLibrary
            CheckAudioLibrary(sb, ref errors, ref warnings);

            // 4. Verificar Prefabs e Missing References
            CheckPrefabs(sb, ref errors, ref warnings);

            // 5. Verificar Scenes e Build Settings
            CheckScenesAndBuildSettings(sb, ref errors, ref warnings);

            // 6. Verificar Cena Aberta (CanvasScaler, EventSystem, InputSystemUIInputModule, Fontes TMP)
            CheckActiveSceneUI(sb, ref errors, ref warnings);

            // 7. Verificar Arquitetura Híbrida (Gamepad + Keyboard + Mouse)
            sb.AppendLine();
            sb.AppendLine(MolimoInputValidator.GenerateGamepadAuditReport(out int inputErrors, out int inputWarnings));
            errors += inputErrors;
            warnings += inputWarnings;

            sb.AppendLine();
            sb.AppendLine($"=== RESUMO FINAL: {errors} Erros | {warnings} Avisos ===");
            return sb.ToString();
        }

        private static void CheckMetaAndGuids(StringBuilder sb, ref int errors)
        {
            sb.AppendLine("[1] Ficheiros .meta & Integridade GUID");
            if (!Directory.Exists(KitRoot))
            {
                sb.AppendLine("  ERRO: Pasta raiz Assets/MOLIMO/UI não encontrada.");
                errors++;
                return;
            }

            Dictionary<string, string> guidMap = new Dictionary<string, string>();
            int missingMetas = 0;
            int dupGuids = 0;

            foreach (string path in Directory.EnumerateFileSystemEntries(KitRoot, "*", SearchOption.AllDirectories))
            {
                string norm = path.Replace("\\", "/");
                if (norm.EndsWith(".meta", StringComparison.OrdinalIgnoreCase)) continue;

                string metaPath = norm + ".meta";
                if (!File.Exists(metaPath))
                {
                    sb.AppendLine($"  ERRO: .meta em falta -> {norm}");
                    missingMetas++;
                    errors++;
                    continue;
                }

                string[] lines = File.ReadAllLines(metaPath);
                foreach (string line in lines)
                {
                    if (line.StartsWith("guid:", StringComparison.Ordinal))
                    {
                        string guid = line.Substring(5).Trim();
                        if (guidMap.TryGetValue(guid, out string firstPath))
                        {
                            sb.AppendLine($"  ERRO: GUID duplicado ({guid}) entre {firstPath} e {norm}");
                            dupGuids++;
                            errors++;
                        }
                        else
                        {
                            guidMap[guid] = norm;
                        }
                        break;
                    }
                }
            }

            sb.AppendLine($"  GUIDs únicos: {guidMap.Count} | .meta em falta: {missingMetas} | Duplicados: {dupGuids}");
        }

        private static void CheckSpriteImportSettings(StringBuilder sb, ref int warnings)
        {
            sb.AppendLine("[2] Definições Pixel Art (FilterMode.Point & Uncompressed)");
            string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { $"{KitRoot}/Art" });
            int invalidCount = 0;

            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                TextureImporter imp = AssetImporter.GetAtPath(path) as TextureImporter;
                if (imp == null) continue;

                if (imp.filterMode != FilterMode.Point || imp.mipmapEnabled || imp.textureCompression != TextureImporterCompression.Uncompressed)
                {
                    sb.AppendLine($"  AVISO: Configuração não-PixelArt em {path} (execute '2. Corrigir Sprites & Audio').");
                    invalidCount++;
                    warnings++;
                }
            }

            sb.AppendLine($"  Texturas verificadas: {guids.Length} | Necessitam ajuste: {invalidCount}");
        }

        private static void CheckAudioLibrary(StringBuilder sb, ref int errors, ref int warnings)
        {
            sb.AppendLine("[3] Biblioteca Sonora (3 WAVs Oficiais & UIAudioLibrary.asset)");
            string libPath = $"{KitRoot}/ScriptableObjects/Audio/UIAudioLibrary.asset";
            UIAudioLibrary lib = AssetDatabase.LoadAssetAtPath<UIAudioLibrary>(libPath);
            if (lib == null)
            {
                sb.AppendLine($"  ERRO: UIAudioLibrary.asset não encontrado em {libPath}");
                errors++;
                return;
            }

            int nullClips = 0;
            foreach (UISoundId id in Enum.GetValues(typeof(UISoundId)))
            {
                if (!lib.TryGetEntry(id, out UISoundEntry entry) || entry == null || entry.clip == null)
                {
                    sb.AppendLine($"  AVISO: Som em falta na biblioteca: {id}");
                    nullClips++;
                    warnings++;
                }
            }
            sb.AppendLine($"  UIAudioLibrary carregada | Sons em falta: {nullClips}");
        }

        private static void CheckPrefabs(StringBuilder sb, ref int errors, ref int warnings)
        {
            sb.AppendLine("[4] Prefabs & Referências Serializadas");
            string[] guids = AssetDatabase.FindAssets("t:Prefab", new[] { $"{KitRoot}/Prefabs" });
            int missingComponents = 0;

            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (prefab == null)
                {
                    sb.AppendLine($"  ERRO: Falha ao carregar Prefab {path}");
                    errors++;
                    continue;
                }

                Component[] comps = prefab.GetComponentsInChildren<Component>(true);
                for (int i = 0; i < comps.Length; i++)
                {
                    if (comps[i] == null)
                    {
                        sb.AppendLine($"  ERRO: Script/Componente em falta no Prefab {path}");
                        missingComponents++;
                        errors++;
                    }
                }
            }

            if (guids.Length < 16)
            {
                sb.AppendLine($"  AVISO: Encontrados {guids.Length} prefabs (esperados 16).");
                warnings++;
            }

            sb.AppendLine($"  Prefabs inspecionados: {guids.Length} | Scripts em falta: {missingComponents}");
        }

        private static void CheckScenesAndBuildSettings(StringBuilder sb, ref int errors, ref int warnings)
        {
            sb.AppendLine("[5] Scenes Oficiais & Build Profiles");
            string[] expectedScenes =
            {
                $"{KitRoot}/Scenes/MainMenu/MainMenu.unity",
                $"{KitRoot}/Scenes/PlayerRegistration/PlayerRegistration.unity",
                $"{KitRoot}/Scenes/Cutscene/Cutscene.unity",
                $"{KitRoot}/Scenes/GameplayUI/GameplayUI.unity"
            };

            HashSet<string> inBuild = new HashSet<string>();
            foreach (EditorBuildSettingsScene s in EditorBuildSettings.scenes)
            {
                if (s.enabled) inBuild.Add(s.path);
            }

            foreach (string scenePath in expectedScenes)
            {
                if (!File.Exists(scenePath))
                {
                    sb.AppendLine($"  ERRO: Scene oficial em falta -> {scenePath}");
                    errors++;
                }
                else if (!inBuild.Contains(scenePath))
                {
                    sb.AppendLine($"  AVISO: Scene não registada nos Build Profiles -> {scenePath}");
                    warnings++;
                }
            }
            sb.AppendLine($"  Scenes ativas no EditorBuildSettings: {inBuild.Count}");
        }

        private static void CheckActiveSceneUI(StringBuilder sb, ref int errors, ref int warnings)
        {
            sb.AppendLine("[6] Inspeção da Scene Ativa no Editor");
            Scene active = SceneManager.GetActiveScene();
            sb.AppendLine($"  Scene ativa: {active.name} ({active.path})");

            EventSystem es = FindFirstObjectByType<EventSystem>();
            if (es == null)
            {
                sb.AppendLine("  AVISO: Nenhum EventSystem na Scene ativa.");
                warnings++;
            }
            else
            {
                if (es.GetComponent<StandaloneInputModule>() != null)
                {
                    sb.AppendLine("  ERRO: EventSystem contém StandaloneInputModule legado! Substitua por InputSystemUIInputModule.");
                    errors++;
                }
                if (es.GetComponent<InputSystemUIInputModule>() == null)
                {
                    sb.AppendLine("  ERRO: EventSystem sem InputSystemUIInputModule (obrigatório para navegação por Gamepad).");
                    errors++;
                }
            }

            Canvas[] canvases = FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (Canvas c in canvases)
            {
                CanvasScaler scaler = c.GetComponent<CanvasScaler>();
                if (scaler == null || scaler.uiScaleMode != CanvasScaler.ScaleMode.ScaleWithScreenSize || scaler.referenceResolution != new Vector2(1920f, 1080f))
                {
                    sb.AppendLine($"  AVISO: Canvas '{c.name}' sem CanvasScaler 1920x1080 (ScaleWithScreenSize).");
                    warnings++;
                }
            }

            TMP_Text[] tmps = FindObjectsByType<TMP_Text>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            int missingFont = 0;
            foreach (TMP_Text t in tmps)
            {
                if (t.font == null) missingFont++;
            }
            if (missingFont > 0)
            {
                sb.AppendLine($"  AVISO: {missingFont} componentes TextMeshPro sem TMP_FontAsset atribuído (importe Pixelify Sans / JetBrains Mono via Fonts/FONTS_SETUP.md).");
                warnings++;
            }
        }
    }
}
#endif
