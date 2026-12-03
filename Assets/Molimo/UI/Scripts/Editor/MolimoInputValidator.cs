#if UNITY_EDITOR
using System;
using System.Collections.Generic;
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
    /// Validador e utilitário de configuração de Input exclusivo por Gamepad para Unity 6.5.
    /// Verifica pacote Input System, Active Input Handling, Molimo_InputActions.inputactions,
    /// EventSystem + InputSystemUIInputModule, navegação UI, teclado virtual e ausência de Keyboard/Mouse/Legacy Input.
    /// </summary>
    public class MolimoInputValidator : EditorWindow
    {
        private const string KitRoot = "Assets/MOLIMO/UI";
        private const string InputActionsPath = "Assets/MOLIMO/UI/Settings/Molimo_InputActions.inputactions";
        private const string InputSettingsPath = "Assets/MOLIMO/UI/Settings/MolimoInputSettings.asset";
        private const string InputManagerPrefabPath = "Assets/MOLIMO/UI/Prefabs/Common/Molimo_InputManager.prefab";

        private Vector2 _scrollPos;
        private string _lastReport = "Clique em 'Validar Sistema Gamepad' para executar a auditoria completa.";

        [MenuItem("Molimo/Input/Abrir Gamepad Input Validator")]
        public static void ShowWindow()
        {
            MolimoInputValidator win = GetWindow<MolimoInputValidator>("MOLIMO Gamepad Validator");
            win.minSize = new Vector2(680f, 500f);
            win.Show();
        }

        [MenuItem("Molimo/Input/Executar Auditoria Gamepad")]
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
            Debug.Log($"[Molimo Input] Projeto configurado para Input System Package (New) (alterado={changedSettings}) e todas as Scenes reconstruídas com InputSystemUIInputModule.");
        }

        private void OnGUI()
        {
            EditorGUILayout.Space(8f);
            EditorGUILayout.LabelField("MOLIMO — A Luz Eterna | Gamepad Input Validator (Unity 6.5)", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox(
                "Auditoria dedicada à arquitetura 100% Gamepad: verifica Unity.InputSystem, Active Input Handling = New, " +
                "Molimo_InputActions.inputactions (apenas esquema Gamepad), EventSystem + InputSystemUIInputModule, " +
                "Molimo_InputManager.prefab, VirtualKeyboardInput e ausência de Keyboard/Mouse/Input legado.",
                MessageType.Info);

            EditorGUILayout.Space(6f);
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("1. Validar Sistema Gamepad", GUILayout.Height(30f)))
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
            sb.AppendLine("=== AUDITORIA GAMEPAD-ONLY MOLIMO (UNITY 6.5) ===");
            sb.AppendLine();

            CheckInputSystemPackageAndProjectSettings(sb, ref errors, ref warnings);
            CheckInputActionsAsset(sb, ref errors, ref warnings);
            CheckInputSettingsAsset(sb, ref errors);
            CheckInputManagerPrefab(sb, ref errors, ref warnings);
            CheckScenesEventSystemAndNavigation(sb, ref errors, ref warnings);
            CheckScriptsForLegacyOrForbiddenInput(sb, ref errors, ref warnings);

            sb.AppendLine();
            sb.AppendLine($"=== RESULTADO FINAL: {errors} Erros | {warnings} Avisos ===");
            return sb.ToString();
        }

        private static void CheckInputSystemPackageAndProjectSettings(StringBuilder sb, ref int errors, ref int warnings)
        {
            sb.AppendLine("[1] Unity Input System & Project Settings");
            Type inputSysType = typeof(InputSystem);
            Type uiModuleType = typeof(InputSystemUIInputModule);
            sb.AppendLine($"  UnityEngine.InputSystem disponível: {inputSysType != null} | InputSystemUIInputModule disponível: {uiModuleType != null}");

            UnityEngine.Object[] assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset");
            if (assets != null && assets.Length > 0)
            {
                SerializedObject ps = new SerializedObject(assets[0]);
                SerializedProperty prop = ps.FindProperty("activeInputHandler");
                if (prop != null)
                {
                    if (prop.intValue == 1)
                    {
                        sb.AppendLine("  Active Input Handling: Input System Package (New) [OK]");
                    }
                    else
                    {
                        sb.AppendLine($"  AVISO: Active Input Handling está definido como {prop.intValue} (esperado 1 = Input System Package (New)). Clique em '2. Ativar Input System (New) no Projeto'.");
                        warnings++;
                    }
                }
            }
            else
            {
                sb.AppendLine("  AVISO: ProjectSettings/ProjectSettings.asset não encontrado para inspeção direta.");
                warnings++;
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

            // Control Schemes: apenas Gamepad permitido
            if (asset.controlSchemes.Count != 1 || !string.Equals(asset.controlSchemes[0].name, "Gamepad", StringComparison.Ordinal))
            {
                sb.AppendLine($"  ERRO: Control Schemes inválidos ({asset.controlSchemes.Count}). Deve existir apenas 'Gamepad'.");
                errors++;
            }
            else
            {
                sb.AppendLine("  Control Scheme exclusivo: Gamepad [OK]");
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

            // Verificar que não existem bindings de teclado ou rato
            foreach (InputActionMap map in asset.actionMaps)
            {
                foreach (InputBinding b in map.bindings)
                {
                    if (!string.IsNullOrEmpty(b.path) &&
                        (b.path.IndexOf("<Keyboard>", StringComparison.OrdinalIgnoreCase) >= 0 ||
                         b.path.IndexOf("<Mouse>", StringComparison.OrdinalIgnoreCase) >= 0))
                    {
                        sb.AppendLine($"  ERRO: Binding proibido encontrado em {map.name}/{b.action}: {b.path}");
                        errors++;
                    }
                    if (!string.IsNullOrEmpty(b.path) && b.path.IndexOf("<Gamepad>", StringComparison.OrdinalIgnoreCase) < 0)
                    {
                        sb.AppendLine($"  AVISO: Binding não-Gamepad em {map.name}/{b.action}: {b.path}");
                        warnings++;
                    }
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

            sb.AppendLine($"  Deadzone LS/RS: {settings.LeftStickDeadzone:F2}/{settings.RightStickDeadzone:F2} | Sensibilidade: {settings.MovementSensitivity:F2} | UI Repeat: {settings.UINavigationRepeatDelay:F2}s / {settings.UINavigationRepeatRate:F2}s [OK]");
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
            MolimoInputStateManager state = prefab.GetComponent<MolimoInputStateManager>();
            MolimoGamepadHandler pad = prefab.GetComponent<MolimoGamepadHandler>();
            MolimoUIInputController ui = prefab.GetComponent<MolimoUIInputController>();

            if (mgr == null || state == null || pad == null || ui == null)
            {
                sb.AppendLine("  ERRO: Componentes obrigatórios em falta em Molimo_InputManager.prefab.");
                errors++;
                return;
            }

            if (mgr.SourceActionsAsset == null)
            {
                sb.AppendLine("  ERRO: inputActionsAsset não atribuído em MolimoInputManager.");
                errors++;
            }
            if (mgr.Settings == null)
            {
                sb.AppendLine("  AVISO: inputSettings não atribuído em MolimoInputManager.");
                warnings++;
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
                $"{KitRoot}/Scenes/Loading/Loading.unity",
                $"{KitRoot}/Scenes/GameplayUI/GameplayUI.unity"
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
                    sb.AppendLine($"  ERRO: {loaded.name} possui {esList.Length} EventSystems (esperado exatamente 1).");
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
                    else
                    {
                        if (uiMod.point != null || uiMod.leftClick != null || uiMod.rightClick != null || uiMod.scrollWheel != null)
                        {
                            sb.AppendLine($"  AVISO: {loaded.name} InputSystemUIInputModule tem ações de rato atribuídas (devem estar nulas para Gamepad-only).");
                            warnings++;
                        }
                        if (uiMod.deselectOnBackgroundClick)
                        {
                            sb.AppendLine($"  AVISO: {loaded.name} tem deselectOnBackgroundClick ativo (pode perder foco).");
                            warnings++;
                        }
                    }
                }

                MolimoInputManager[] mgrs = FindObjectsByType<MolimoInputManager>(FindObjectsInactive.Include, FindObjectsSortMode.None);
                if (mgrs.Length > 1)
                {
                    sb.AppendLine($"  ERRO: {loaded.name} possui {mgrs.Length} instâncias de MolimoInputManager.");
                    errors++;
                }

                if (loaded.name == "PlayerRegistration")
                {
                    MolimoVirtualKeyboardInput vkbInput = FindFirstObjectByType<MolimoVirtualKeyboardInput>(FindObjectsInactive.Include);
                    if (vkbInput == null)
                    {
                        sb.AppendLine("  ERRO: PlayerRegistration sem MolimoVirtualKeyboardInput.");
                        errors++;
                    }
                }

                if (loaded.name == "MainMenu" || loaded.name == "PlayerRegistration")
                {
                    UINavigator nav = FindFirstObjectByType<UINavigator>(FindObjectsInactive.Include);
                    if (nav == null)
                    {
                        sb.AppendLine($"  AVISO: {loaded.name} sem UINavigator para foco inicial.");
                        warnings++;
                    }
                }

                Selectable[] selectables = FindObjectsByType<Selectable>(FindObjectsInactive.Include, FindObjectsSortMode.None);
                int noNavCount = 0;
                foreach (Selectable sel in selectables)
                {
                    if (sel.interactable && sel.navigation.mode == Navigation.Mode.None)
                    {
                        noNavCount++;
                    }
                }
                if (noNavCount > 0)
                {
                    sb.AppendLine($"  AVISO: {loaded.name} possui {noNavCount} Selectables interativos com Navigation.Mode.None.");
                    warnings++;
                }

                sb.AppendLine($"  Scene {loaded.name}: EventSystem e UI verificados.");
            }

            if (!string.IsNullOrEmpty(originalScenePath) && File.Exists(originalScenePath))
            {
                EditorSceneManager.OpenScene(originalScenePath, OpenSceneMode.Single);
            }
        }

        private static void CheckScriptsForLegacyOrForbiddenInput(StringBuilder sb, ref int errors, ref int warnings)
        {
            sb.AppendLine("[6] Inspeção de Scripts C# (Sem Teclado / Rato / Input Legado)");
            string scriptsRoot = $"{KitRoot}/Scripts";
            string[] csFiles = Directory.GetFiles(scriptsRoot, "*.cs", SearchOption.AllDirectories);

            Regex legacyInputRegex = new Regex(@"\bUnityEngine\.Input\b|\bInput\.(GetKey|GetAxis|GetButton|GetMouse|mousePosition|inputString)", RegexOptions.Compiled);
            Regex kbMouseRegex = new Regex(@"\bKeyboard\.current\b|\bMouse\.current\b|\bPointer\.current\b", RegexOptions.Compiled);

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
                if (kbMouseRegex.IsMatch(text))
                {
                    sb.AppendLine($"  ERRO: Referência a Keyboard/Mouse encontrada em {norm}");
                    violations++;
                    errors++;
                }
            }

            if (violations == 0)
            {
                sb.AppendLine($"  {csFiles.Length} scripts verificados: 0 dependências de teclado, rato ou Input legado [OK]");
            }
        }
    }
}
#endif
