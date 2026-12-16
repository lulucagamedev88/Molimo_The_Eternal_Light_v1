#if UNITY_EDITOR
using System;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace MolimoByLulucaGameDev.Editor
{
    /// <summary>
    /// Validador e utilitário de configuração híbrida de Input (Gamepad + Keyboard + Mouse) para Unity 6.5.
    /// Verifica pacote Input System, Active Input Handling, Molimo_InputActions.inputactions,
    /// EventSystem + InputSystemUIInputModule e ausência de UnityEngine.Input legado.
    /// </summary>
    public class MolimoInputValidator : EditorWindow
    {
        private const string KitRoot = "Assets/MOLIMO/UI";
        private const string InputActionsPath = "Assets/MOLIMO/UI/Settings/Molimo_InputActions.inputactions";
        private const string InputSettingsPath = "Assets/MOLIMO/UI/Settings/MolimoInputSettings.asset";
        private const string InputManagerPrefabPath = "Assets/MOLIMO/UI/Prefabs/Common/Molimo_InputManager.prefab";

        private Vector2 _scrollPos;
        private string _lastReport = "Clique em 'Validar Sistema Híbrido' para executar a auditoria completa.";

        [MenuItem("Molimo/Input/Abrir Hybrid Input Validator")]
        public static void ShowWindow()
        {
            MolimoInputValidator win = GetWindow<MolimoInputValidator>("MOLIMO Hybrid Input Validator");
            win.minSize = new Vector2(680f, 500f);
            win.Show();
        }

        [MenuItem("Molimo/Input/Executar Auditoria Hybrid Input")]
        public static void RunAuditMenu()
        {
            string report = GenerateGamepadAuditReport(out int errors, out int warnings);
            if (errors > 0) Debug.LogError(report);
            else if (warnings > 0) Debug.LogWarning(report);
            else Debug.Log(report);
        }

        [MenuItem("Molimo/Input/Configurar Input System (Active Input Handling + Scenes)")]
        public static void ConfigureProjectForGamepadOnly()
        {
            bool changedSettings = EnsureActiveInputHandlingNew();
            MolimoGameFlowBuilder.BuildAllScenesAndRegisterBuildProfiles();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[Molimo Input] Projeto configurado para Input System Package (New) (alterado={changedSettings}) com suporte Gamepad + Keyboard + Mouse.");
        }

        private void OnGUI()
        {
            EditorGUILayout.Space(8f);
            EditorGUILayout.LabelField("MOLIMO — A Luz Eterna | Hybrid Input Validator (Gamepad + Keyboard + Mouse)", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox(
                "Auditoria dedicada à arquitetura híbrida UnityEngine.InputSystem: verifica Gamepad + KeyboardMouse, " +
                "Active Input Handling = New, EventSystem + InputSystemUIInputModule e ausência de Input Manager legado.",
                MessageType.Info);

            EditorGUILayout.Space(6f);
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("1. Validar Sistema Híbrido", GUILayout.Height(30f)))
            {
                _lastReport = GenerateGamepadAuditReport(out _, out _);
            }
            if (GUILayout.Button("2. Ativar Input System (New) no Projeto", GUILayout.Height(30f)))
            {
                EnsureActiveInputHandlingNew();
                _lastReport = GenerateGamepadAuditReport(out _, out _);
            }
            if (GUILayout.Button("3. Reconstruir Prefabs & Scenes", GUILayout.Height(30f)))
            {
                ConfigureProjectForGamepadOnly();
                _lastReport = GenerateGamepadAuditReport(out _, out _);
            }
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.Space(8f);
            _scrollPos = EditorGUILayout.BeginScrollView(_scrollPos);
            EditorGUILayout.TextArea(_lastReport, GUILayout.ExpandHeight(true));
            EditorGUILayout.EndScrollView();
        }

        public static bool EnsureActiveInputHandlingNew()
        {
            UnityEngine.Object[] assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset");
            if (assets == null || assets.Length == 0) return false;

            SerializedObject ps = new SerializedObject(assets[0]);
            SerializedProperty prop = ps.FindProperty("activeInputHandler");
            if (prop == null) return false;

            if (prop.intValue != 1)
            {
                prop.intValue = 1; // 1 = Input System Package (New)
                ps.ApplyModifiedPropertiesWithoutUndo();
                AssetDatabase.SaveAssets();
                return true;
            }
            return false;
        }

        public static string GenerateGamepadAuditReport(out int errors, out int warnings)
        {
            errors = 0;
            warnings = 0;
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("=== AUDITORIA HYBRID INPUT MOLIMO (GAMEPAD + KEYBOARD + MOUSE) ===");
            sb.AppendLine();

            CheckInputSystemPackageAndProjectSettings(sb, ref errors, ref warnings);
            CheckInputActionsAsset(sb, ref errors, ref warnings);
            CheckInputSettingsAsset(sb, ref errors);
            CheckInputManagerPrefab(sb, ref errors, ref warnings);
            CheckScenesEventSystemAndNavigation(sb, ref errors, ref warnings);
            CheckScriptsForLegacyInput(sb, ref errors);

            sb.AppendLine();
            sb.AppendLine($"=== RESULTADO FINAL: {errors} Erros | {warnings} Avisos ===");
            return sb.ToString();
        }

        private static void CheckInputSystemPackageAndProjectSettings(StringBuilder sb, ref int errors, ref int warnings)
        {
            sb.AppendLine("[1] Unity Input System & Project Settings");
            sb.AppendLine($"  UnityEngine.InputSystem: {typeof(InputSystem) != null} | InputSystemUIInputModule: {typeof(InputSystemUIInputModule) != null}");

            UnityEngine.Object[] assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset");
            if (assets != null && assets.Length > 0)
            {
                SerializedObject ps = new SerializedObject(assets[0]);
                SerializedProperty prop = ps.FindProperty("activeInputHandler");
                if (prop != null && prop.intValue == 1)
                {
                    sb.AppendLine("  Active Input Handling: Input System Package (New) [OK]");
                }
                else
                {
                    sb.AppendLine("  AVISO: Ative Input System Package (New) em Project Settings.");
                    warnings++;
                }
            }
        }

        private static void CheckInputActionsAsset(StringBuilder sb, ref int errors, ref int warnings)
        {
            sb.AppendLine("[2] Molimo_InputActions.inputactions");
            InputActionAsset asset = AssetDatabase.LoadAssetAtPath<InputActionAsset>(InputActionsPath);
            if (asset == null)
            {
                sb.AppendLine($"  ERRO: Asset não encontrado em {InputActionsPath}");
                errors++;
                return;
            }

            bool hasGamepad = false;
            bool hasKbMouse = false;
            foreach (InputControlScheme scheme in asset.controlSchemes)
            {
                if (scheme.name == "Gamepad") hasGamepad = true;
                if (scheme.name == "KeyboardMouse") hasKbMouse = true;
            }

            if (!hasGamepad || !hasKbMouse)
            {
                sb.AppendLine("  ERRO: Control Schemes obrigatórios em falta (Gamepad + KeyboardMouse).");
                errors++;
            }
            else
            {
                sb.AppendLine("  Control Schemes: Gamepad + KeyboardMouse [OK]");
            }

            string[] requiredMaps = { "Gameplay", "UI", "Dialogue", "PlayerRegistration" };
            foreach (string mapName in requiredMaps)
            {
                InputActionMap map = asset.FindActionMap(mapName, throwIfNotFound: false);
                if (map == null)
                {
                    sb.AppendLine($"  ERRO: Action Map em falta -> {mapName}");
                    errors++;
                }
                else
                {
                    sb.AppendLine($"  Action Map '{mapName}': {map.actions.Count} actions [OK]");
                }
            }
        }

        private static void CheckInputSettingsAsset(StringBuilder sb, ref int errors)
        {
            sb.AppendLine("[3] MolimoInputSettings.asset");
            MolimoInputSettings settings = AssetDatabase.LoadAssetAtPath<MolimoInputSettings>(InputSettingsPath);
            if (settings == null)
            {
                sb.AppendLine($"  ERRO: MolimoInputSettings.asset em falta em {InputSettingsPath}");
                errors++;
                return;
            }

            sb.AppendLine($"  Deadzone LS/RS: {settings.LeftStickDeadzone:F2}/{settings.RightStickDeadzone:F2} | Sensibilidade: {settings.MovementSensitivity:F2} [OK]");
        }

        private static void CheckInputManagerPrefab(StringBuilder sb, ref int errors, ref int warnings)
        {
            sb.AppendLine("[4] Molimo_InputManager.prefab");
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(InputManagerPrefabPath);
            if (prefab == null)
            {
                sb.AppendLine($"  ERRO: Prefab central em falta -> {InputManagerPrefabPath}");
                errors++;
                return;
            }

            MolimoInputManager mgr = prefab.GetComponent<MolimoInputManager>();
            if (mgr == null || mgr.SourceActionsAsset == null)
            {
                sb.AppendLine("  ERRO: MolimoInputManager ou inputActionsAsset em falta.");
                errors++;
                return;
            }
            sb.AppendLine("  Molimo_InputManager.prefab íntegro [OK]");
        }

        private static void CheckScenesEventSystemAndNavigation(StringBuilder sb, ref int errors, ref int warnings)
        {
            sb.AppendLine("[5] Scenes, EventSystem & InputSystemUIInputModule");
            string[] scenePaths =
            {
                $"{KitRoot}/Scenes/MainMenu/MainMenu.unity",
                $"{KitRoot}/Scenes/PlayerRegistration/PlayerRegistration.unity",
                $"{KitRoot}/Scenes/Cutscene/Cutscene.unity",
                $"{KitRoot}/Scenes/GameplayUI/GameplayUI.unity",
                $"{KitRoot}/Scenes/UITest/UITest.unity"
            };

            string originalScenePath = SceneManager.GetActiveScene().path;
            foreach (string path in scenePaths)
            {
                if (!File.Exists(path))
                {
                    sb.AppendLine($"  ERRO: Scene em falta -> {path}");
                    errors++;
                    continue;
                }

                Scene loaded = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                EventSystem[] esList = FindObjectsByType<EventSystem>(FindObjectsInactive.Include, FindObjectsSortMode.None);
                if (esList.Length != 1)
                {
                    sb.AppendLine($"  ERRO: {loaded.name} possui {esList.Length} EventSystems.");
                    errors++;
                }
                else
                {
                    EventSystem es = esList[0];
                    if (es.GetComponent<StandaloneInputModule>() != null)
                    {
                        sb.AppendLine($"  ERRO: {loaded.name} ainda contém StandaloneInputModule legado!");
                        errors++;
                    }
                    InputSystemUIInputModule uiMod = es.GetComponent<InputSystemUIInputModule>();
                    if (uiMod == null)
                    {
                        sb.AppendLine($"  ERRO: {loaded.name} sem InputSystemUIInputModule!");
                        errors++;
                    }
                    else if (uiMod.deselectOnBackgroundClick)
                    {
                        sb.AppendLine($"  AVISO: {loaded.name} tem deselectOnBackgroundClick ativo.");
                        warnings++;
                    }
                }
                sb.AppendLine($"  Scene {loaded.name}: EventSystem e UI híbrida verificados.");
            }

            if (!string.IsNullOrEmpty(originalScenePath) && File.Exists(originalScenePath))
            {
                EditorSceneManager.OpenScene(originalScenePath, OpenSceneMode.Single);
            }
        }

        private static void CheckScriptsForLegacyInput(StringBuilder sb, ref int errors)
        {
            sb.AppendLine("[6] Inspeção de Scripts C# (Sem Input Manager Legado)");
            string scriptsRoot = $"{KitRoot}/Scripts";
            string[] csFiles = Directory.GetFiles(scriptsRoot, "*.cs", SearchOption.AllDirectories);

            Regex legacyInputRegex = new Regex(@"\bUnityEngine\.Input\b|\bInput\.(GetKey|GetAxis|GetButton|GetMouse|mousePosition|inputString)", RegexOptions.Compiled);

            int violations = 0;
            foreach (string file in csFiles)
            {
                string norm = file.Replace("\\", "/");
                if (norm.EndsWith("MolimoInputValidator.cs", StringComparison.OrdinalIgnoreCase)) continue;

                string text = File.ReadAllText(file);
                if (legacyInputRegex.IsMatch(text))
                {
                    sb.AppendLine($"  ERRO: Referência a Input Manager legado em {norm}");
                    violations++;
                    errors++;
                }
            }

            if (violations == 0)
            {
                sb.AppendLine($"  {csFiles.Length} scripts verificados: 0 dependências de Input legado [OK]");
            }
        }
    }
}
#endif
