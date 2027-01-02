using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace MolimoByLulucaGameDev
{
    /// <summary>
    /// Builder automático do MOLIMO UI_Kit para Unity 6.5 (URP).
    /// Menus:
    /// - Molimo > Build UI_Kit (Prefabs & Scenes)
    /// - Molimo > Configure UI_Kit Sprites
    /// - Molimo > Validate UI_Kit Integrity (Unity 6.5 URP)
    /// - Molimo > Export UI_Kit .unitypackage
    /// </summary>
    public static class UIKitBuilder
    {
        private static string _cachedRootDir;
        private static string RootDir
        {
            get
            {
                if (!string.IsNullOrEmpty(_cachedRootDir) && Directory.Exists(_cachedRootDir))
                    return _cachedRootDir;
                string[] guids = AssetDatabase.FindAssets("UIKitBuilder t:MonoScript");
                for (int i = 0; i < guids.Length; i++)
                {
                    string p = AssetDatabase.GUIDToAssetPath(guids[i]).Replace('\\', '/');
                    if (p.EndsWith("/Scripts/Editor/UIKitBuilder.cs", System.StringComparison.OrdinalIgnoreCase))
                    {
                        _cachedRootDir = p.Substring(0, p.Length - "/Scripts/Editor/UIKitBuilder.cs".Length);
                        return _cachedRootDir;
                    }
                }
                const string targetRoot = "Assets/UI_Kit_Molimo_LulucaGamedev/UI_Kit";
                _cachedRootDir = Directory.Exists(targetRoot) ? targetRoot : "Assets/UI_Kit";
                return _cachedRootDir;
            }
        }
        private static string ArtDir        => RootDir + "/Art";
        private static string UiArtDir      => ArtDir + "/UI";
        private static string FontsDir      => RootDir + "/Fonts";
        private static string DataDir       => RootDir + "/Data";
        private static string PrefabsDir    => RootDir + "/Prefabs";
        private static string ScenesDir     => RootDir + "/Scenes";
        private static string WhitePng      => ArtDir + "/HUD/ui_white_pixel.png";
        private static string ExportPackage => RootDir + "/MOLIMO_UI_Kit_Unity65_URP.unitypackage";

        private static readonly Vector2 RefRes = new Vector2(1920f, 1080f);

        private static Sprite _whiteSprite;
        private static Sprite _chamferFillSprite;
        private static Sprite _chamferBorderSprite;
        private static Sprite _tabFillSprite;
        private static Sprite _tabBorderSprite;
        private static Sprite _dashedRouteSprite;
        private static Sprite _mapRadialSprite;
        private static Sprite _backdropGradSprite;
        private static Sprite _pixelGridSprite;
        private static Sprite _circleBadgeSprite;
        private static Sprite _gamepadDiagramSprite;
        private static Sprite _kmDiagramSprite;

        [MenuItem("Molimo/Build UI_Kit (Prefabs & Scenes)", false, 10)]
        public static void BuildAll()
        {
            EnsureFolder(PrefabsDir);
            EnsureFolder(ScenesDir);
            EnsureWhitePixelSprite();

            ConfigureAllAssets();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            CacheUiSprites();

            var corePrefab  = BuildCoreSystemsPrefab();
            var pausePrefab = BuildPauseMenuPrefab();
            var builtScenes = new List<EditorBuildSettingsScene>
            {
                BuildModule("UIKit_MainMenu",     corePrefab, null,        BuildMainMenu),
                BuildModule("UIKit_Registration", corePrefab, null,        BuildRegistration),
                BuildModule("UIKit_Cutscene",     corePrefab, null,        BuildCutscene),
                BuildModule("UIKit_HUD",          corePrefab, pausePrefab, BuildHud),
                BuildModule("UIKit_WorldMap",     corePrefab, pausePrefab, BuildWorldMap),
                BuildModule("UIKit_Inventory",    corePrefab, pausePrefab, BuildInventory),
                BuildModule("UIKit_Equipment",    corePrefab, pausePrefab, BuildEquipment),
                BuildModule("UIKit_Shop",         corePrefab, pausePrefab, BuildShop)
            };

            WireWorldMapToggleOnCorePrefab(corePrefab);

            // Regista todas as 8 cenas no Build Settings preservando outras cenas válidas
            var merged = new List<EditorBuildSettingsScene>();
            var existing = EditorBuildSettings.scenes;
            for (int i = 0; i < existing.Length; i++)
            {
                if (!existing[i].path.StartsWith(ScenesDir + "/") && File.Exists(existing[i].path))
                    merged.Add(existing[i]);
            }
            merged.AddRange(builtScenes);
            EditorBuildSettings.scenes = merged.ToArray();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[MOLIMO UI_Kit] Build concluído! 10 Prefabs (CoreSystems + PauseMenu + 8 janelas) + 8 Scenes criados em {RootDir}/ e registados no Build Settings.");
        }

        [MenuItem("Molimo/Configure UI_Kit Sprites", false, 20)]
        public static void ConfigureAllAssets()
        {
            EnsureWhitePixelSprite();
            int texCount = 0;

            AssetDatabase.StartAssetEditing();
            try
            {
                string[] texGuids = AssetDatabase.FindAssets("t:Texture2D", new[] { ArtDir });
                for (int i = 0; i < texGuids.Length; i++)
                {
                    string path = AssetDatabase.GUIDToAssetPath(texGuids[i]);
                    var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                    if (importer == null) continue;
                    UIKitSpriteImportPostprocessor.ApplyTextureSettings(importer, path);
                    importer.SaveAndReimport();
                    texCount++;
                }
            }
            finally
            {
                AssetDatabase.StopAssetEditing();
            }

            Debug.Log($"[MOLIMO UI_Kit] {texCount} sprites configurados para Unity 6.5 URP.");
        }

        [MenuItem("Molimo/Validate UI_Kit Integrity (Unity 6.5 URP)", false, 30)]
        public static void ValidateIntegrity()
        {
            var issues = new List<string>();

            string[] requiredJson =
            {
                DataDir + "/items.json",
                DataDir + "/shop.json",
                DataDir + "/map_regions.json",
                DataDir + "/cutscene_cues.json",
                DataDir + "/palette.json",
                DataDir + "/Molimo_UIKit.inputactions"
            };
            for (int i = 0; i < requiredJson.Length; i++)
            {
                if (!File.Exists(requiredJson[i]))
                    issues.Add($"Em falta: {requiredJson[i]}");
            }

            string[] requiredUiSprites =
            {
                WhitePng,
                UiArtDir + "/btn_chamfer_fill.png",
                UiArtDir + "/btn_chamfer_border.png",
                UiArtDir + "/panel_tab_fill.png",
                UiArtDir + "/panel_tab_border.png",
                UiArtDir + "/route_dashed.png",
                UiArtDir + "/map_radial_bg.png",
                UiArtDir + "/backdrop_gradient.png",
                UiArtDir + "/pixel_grid_tile.png",
                UiArtDir + "/circle_badge.png",
                UiArtDir + "/gamepad_diagram.png",
                UiArtDir + "/keyboard_mouse_diagram.png"
            };
            for (int i = 0; i < requiredUiSprites.Length; i++)
            {
                if (!File.Exists(requiredUiSprites[i]))
                    issues.Add($"Sprite UI em falta: {requiredUiSprites[i]}");
            }

            string[] requiredFonts =
            {
                FontsDir + "/Cinzel-Regular.ttf",
                FontsDir + "/Cinzel-SemiBold.ttf",
                FontsDir + "/Cinzel-Bold.ttf",
                FontsDir + "/PlusJakartaSans-Regular.ttf",
                FontsDir + "/PlusJakartaSans-SemiBold.ttf",
                FontsDir + "/PlusJakartaSans-Bold.ttf",
                FontsDir + "/JetBrainsMono-Regular.ttf",
                FontsDir + "/JetBrainsMono-Bold.ttf"
            };
            for (int i = 0; i < requiredFonts.Length; i++)
            {
                if (!File.Exists(requiredFonts[i]))
                    issues.Add($"Fonte SIL OFL em falta: {requiredFonts[i]}");
            }

            var itemsTa = AssetDatabase.LoadAssetAtPath<TextAsset>(DataDir + "/items.json");
            if (itemsTa != null)
            {
                var db = JsonUtility.FromJson<UIKitItemsDatabase>(itemsTa.text);
                if (db != null && db.items != null)
                {
                    for (int i = 0; i < db.items.Count; i++)
                    {
                        var sp = db.items[i].spritePath;
                        if (string.IsNullOrEmpty(sp)) continue;
                        string resolved = ResolveAssetPath(sp);
                        if (!File.Exists(resolved) && !File.Exists(sp.Replace('\\', '/')))
                            issues.Add($"items.json aponta para sprite inexistente: {sp} (procurado em {resolved})");
                    }
                }
            }

            if (issues.Count == 0)
            {
                Debug.Log("[MOLIMO UI_Kit] Validação OK — todos os JSONs, sprites e caminhos estão íntegros.");
            }
            else
            {
                for (int i = 0; i < issues.Count; i++)
                    Debug.LogError("[MOLIMO UI_Kit] " + issues[i]);
            }
        }

        [MenuItem("Molimo/Export UI_Kit .unitypackage", false, 40)]
        public static void ExportUnityPackage()
        {
            AssetDatabase.ExportPackage(
                new[] { RootDir },
                ExportPackage,
                ExportPackageOptions.Recurse | ExportPackageOptions.IncludeDependencies
            );
            Debug.Log($"[MOLIMO UI_Kit] Pacote exportado com sucesso para {ExportPackage}");
        }

        private static void CacheUiSprites()
        {
            _whiteSprite          = LoadSprite(WhitePng);
            _chamferFillSprite    = LoadSprite(UiArtDir + "/btn_chamfer_fill.png");
            _chamferBorderSprite  = LoadSprite(UiArtDir + "/btn_chamfer_border.png");
            _tabFillSprite        = LoadSprite(UiArtDir + "/panel_tab_fill.png");
            _tabBorderSprite      = LoadSprite(UiArtDir + "/panel_tab_border.png");
            _dashedRouteSprite    = LoadSprite(UiArtDir + "/route_dashed.png");
            _mapRadialSprite      = LoadSprite(UiArtDir + "/map_radial_bg.png");
            _backdropGradSprite   = LoadSprite(UiArtDir + "/backdrop_gradient.png");
            _pixelGridSprite      = LoadSprite(UiArtDir + "/pixel_grid_tile.png");
            _circleBadgeSprite    = LoadSprite(UiArtDir + "/circle_badge.png");
            _gamepadDiagramSprite = LoadSprite(UiArtDir + "/gamepad_diagram.png");
            _kmDiagramSprite      = LoadSprite(UiArtDir + "/keyboard_mouse_diagram.png");
        }

        private static void EnsureWhitePixelSprite()
        {
            if (File.Exists(WhitePng)) return;
            EnsureFolder(Path.GetDirectoryName(WhitePng).Replace('\\', '/'));
            var tex = new Texture2D(4, 4, TextureFormat.RGBA32, false);
            var cols = new Color[16];
            for (int i = 0; i < cols.Length; i++) cols[i] = Color.white;
            tex.SetPixels(cols);
            tex.Apply();
            File.WriteAllBytes(WhitePng, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(WhitePng, ImportAssetOptions.ForceUpdate);
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            string leaf = Path.GetFileName(path);
            if (!AssetDatabase.IsValidFolder(parent))
                EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, leaf);
        }

        private static string ResolveAssetPath(string path)
        {
            if (string.IsNullOrEmpty(path)) return path;
            string norm = path.Replace('\\', '/');
            int idx = norm.IndexOf("/UI_Kit/", System.StringComparison.OrdinalIgnoreCase);
            if (idx >= 0)
                return RootDir + "/" + norm.Substring(idx + "/UI_Kit/".Length);
            if (norm.StartsWith("UI_Kit/", System.StringComparison.OrdinalIgnoreCase))
                return RootDir + "/" + norm.Substring("UI_Kit/".Length);
            return norm;
        }

        private static Sprite LoadSprite(string path) => AssetDatabase.LoadAssetAtPath<Sprite>(ResolveAssetPath(path));

        /* ── CORE SYSTEMS PREFAB ────────────────────────────────────────────── */
        private static GameObject BuildCoreSystemsPrefab()
        {
            var go = new GameObject("UIKit_CoreSystems");

            var catalog = go.AddComponent<UIKitAssetCatalog>();
            catalog.itemsJson        = AssetDatabase.LoadAssetAtPath<TextAsset>(DataDir + "/items.json");
            catalog.shopJson         = AssetDatabase.LoadAssetAtPath<TextAsset>(DataDir + "/shop.json");
            catalog.mapRegionsJson   = AssetDatabase.LoadAssetAtPath<TextAsset>(DataDir + "/map_regions.json");
            catalog.cutsceneCuesJson = AssetDatabase.LoadAssetAtPath<TextAsset>(DataDir + "/cutscene_cues.json");
            catalog.paletteJson      = AssetDatabase.LoadAssetAtPath<TextAsset>(DataDir + "/palette.json");

            catalog.cinzelRegular   = AssetDatabase.LoadAssetAtPath<Font>(FontsDir + "/Cinzel-Regular.ttf");
            catalog.cinzelSemiBold  = AssetDatabase.LoadAssetAtPath<Font>(FontsDir + "/Cinzel-SemiBold.ttf");
            catalog.cinzelBold      = AssetDatabase.LoadAssetAtPath<Font>(FontsDir + "/Cinzel-Bold.ttf");
            catalog.jakartaRegular  = AssetDatabase.LoadAssetAtPath<Font>(FontsDir + "/PlusJakartaSans-Regular.ttf");
            catalog.jakartaSemiBold = AssetDatabase.LoadAssetAtPath<Font>(FontsDir + "/PlusJakartaSans-SemiBold.ttf");
            catalog.jakartaBold     = AssetDatabase.LoadAssetAtPath<Font>(FontsDir + "/PlusJakartaSans-Bold.ttf");
            catalog.monoRegular     = AssetDatabase.LoadAssetAtPath<Font>(FontsDir + "/JetBrainsMono-Regular.ttf");
            catalog.monoBold        = AssetDatabase.LoadAssetAtPath<Font>(FontsDir + "/JetBrainsMono-Bold.ttf");

            string[] spriteGuids = AssetDatabase.FindAssets("t:Sprite", new[] { ArtDir });
            for (int i = 0; i < spriteGuids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(spriteGuids[i]);
                var sp = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                if (sp != null)
                    catalog.sprites.Add(new UIKitSpriteEntry { path = path, sprite = sp });
            }

            go.AddComponent<UIKitAudioManager>();

            var session = go.AddComponent<UIKitSession>();
            session.catalog = catalog;

            var mapToggle = go.AddComponent<UIKitWorldMapToggle>();
            mapToggle.inputActions = AssetDatabase.LoadAssetAtPath<InputActionAsset>(DataDir + "/Molimo_UIKit.inputactions");

            var invToggle = go.AddComponent<UIKitInventoryToggle>();
            invToggle.inputActions = AssetDatabase.LoadAssetAtPath<InputActionAsset>(DataDir + "/Molimo_UIKit.inputactions");

            string prefabPath = $"{PrefabsDir}/UIKit_CoreSystems.prefab";
            var prefab = PrefabUtility.SaveAsPrefabAsset(go, prefabPath);
            Object.DestroyImmediate(go);
            return prefab;
        }

        private static void WireWorldMapToggleOnCorePrefab(GameObject corePrefab)
        {
            if (corePrefab == null) return;
            string corePath = AssetDatabase.GetAssetPath(corePrefab);
            if (string.IsNullOrEmpty(corePath)) return;

            var contents = PrefabUtility.LoadPrefabContents(corePath);
            var actionsAsset = AssetDatabase.LoadAssetAtPath<InputActionAsset>(DataDir + "/Molimo_UIKit.inputactions");

            var mapToggle = contents.GetComponent<UIKitWorldMapToggle>();
            if (mapToggle == null)
                mapToggle = contents.AddComponent<UIKitWorldMapToggle>();

            mapToggle.inputActions = actionsAsset;
            mapToggle.worldMapPrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabsDir}/UIKit_WorldMap.prefab");
            mapToggle.actionPath = "UI/MapToggle";

            var invToggle = contents.GetComponent<UIKitInventoryToggle>();
            if (invToggle == null)
                invToggle = contents.AddComponent<UIKitInventoryToggle>();

            invToggle.inputActions = actionsAsset;
            invToggle.inventoryPrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabsDir}/UIKit_Inventory.prefab");
            invToggle.actionPath = "UI/InventoryToggle";

            PrefabUtility.SaveAsPrefabAsset(contents, corePath);
            PrefabUtility.UnloadPrefabContents(contents);
        }

        private static GameObject BuildPauseMenuPrefab()
        {
            var go = CreateRect("UIKit_PauseMenu", null, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            BuildPauseMenuPanel(go);
            string prefabPath = $"{PrefabsDir}/UIKit_PauseMenu.prefab";
            var prefab = PrefabUtility.SaveAsPrefabAsset(go.gameObject, prefabPath);
            Object.DestroyImmediate(go.gameObject);
            return prefab;
        }

        /* ── SCENE & PREFAB WRAPPER ─────────────────────────────────────────── */
        private delegate void WindowBuilderFn(RectTransform canvasRoot);

        private static EditorBuildSettingsScene BuildModule(string name, GameObject corePrefab, GameObject pausePrefab, WindowBuilderFn buildFn)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = UIKitPalette.Void;
            cam.orthographic = true;
            camGo.AddComponent<AudioListener>();

            if (corePrefab != null)
                PrefabUtility.InstantiatePrefab(corePrefab);

            var esGo = new GameObject("EventSystem");
            esGo.AddComponent<EventSystem>();
            var inputModule = esGo.AddComponent<InputSystemUIInputModule>();
            inputModule.AssignDefaultActions();
            var actionsAsset = AssetDatabase.LoadAssetAtPath<InputActionAsset>(DataDir + "/Molimo_UIKit.inputactions");
            if (actionsAsset != null)
                inputModule.actionsAsset = actionsAsset;

            var canvasGo = new GameObject($"{name}_Canvas");
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = RefRes;
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();

            var rootRt = CreateRect(name, canvasGo.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            buildFn(rootRt);

            if (corePrefab != null)
            {
                var cat = corePrefab.GetComponent<UIKitAssetCatalog>();
                UIKitFontManager.ApplyCatalogFontsToScene(cat);
            }

            string prefabPath = $"{PrefabsDir}/{name}.prefab";
            PrefabUtility.SaveAsPrefabAsset(rootRt.gameObject, prefabPath);

            if (pausePrefab != null)
                PrefabUtility.InstantiatePrefab(pausePrefab, canvasGo.transform);

            string scenePath = $"{ScenesDir}/{name}.unity";
            EditorSceneManager.SaveScene(scene, scenePath);
            return new EditorBuildSettingsScene(scenePath, true);
        }

        /* ── 01. MAIN MENU ──────────────────────────────────────────────────── */
        private static void BuildMainMenu(RectTransform root)
        {
            var ctrl = root.gameObject.AddComponent<UIKitMainMenuController>();
            AddBackdrop(root, withVeins: false, withLeftGradient: true);

            // Moldura fiel ao Preview (1760x920 com aba MAIN MENU · 16:9 VIEWPORT)
            var viewportFrame = CreateViewportFrame("ViewportFrame", root, new Vector2(1760f, 920f), "MAIN MENU · 16:9 VIEWPORT", 360f);

            // Painel Principal (Centrado — apenas botões)
            var mainWin = CreateWindowGroup("MainPanel", viewportFrame, startOpen: true, playAudio: false);
            ctrl.mainPanel = mainWin;

            // Resolução discreta no canto superior direito (apenas no Main Menu para não duplicar em Definições)
            var resMeta = CreateText("ResolutionMeta", mainWin.transform, "1920x1080 · Ecrã Inteiro", 16, UIKitPalette.Gold, TextAlignmentOptions.Right);
            resMeta.characterSpacing = 1.5f;
            SetAnchors(resMeta.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-28f, -20f), new Vector2(380f, 30f), new Vector2(1f, 1f));
            ctrl.resolutionMetaText = resMeta;

            var centerStack = CreateRect("CenterColumn", mainWin.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(420f, 340f));

            var btnGroup = CreateRect("MenuButtons", centerStack, new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), Vector2.zero, new Vector2(0f, 340f), new Vector2(0.5f, 0.5f));
            var vlg = btnGroup.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 12f;
            vlg.childAlignment = TextAnchor.MiddleCenter;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            ctrl.newGameButton  = CreateMenuButton("Btn_NovoJogo",   btnGroup, "Novo Jogo",  false, UIKitSoundId.Enter);
            ctrl.continueButton = CreateMenuButton("Btn_Continuar",  btnGroup, "Continuar",  false, UIKitSoundId.Enter);
            ctrl.settingsButton = CreateMenuButton("Btn_Definicoes", btnGroup, "Definições", false, UIKitSoundId.Enter);
            ctrl.creditsButton  = CreateMenuButton("Btn_Creditos",   btnGroup, "Créditos",   false, UIKitSoundId.Enter);
            ctrl.quitButton     = CreateMenuButton("Btn_Sair",       btnGroup, "Sair",       true,  UIKitSoundId.Exit);
            ctrl.continueButton.gameObject.SetActive(false);

            var footer = CreateText("Footer", mainWin.transform, "LULUCAGAMEDEV 2027", 14, new Color(0.651f, 0.584f, 0.471f, 0.42f), TextAlignmentOptions.Right);
            footer.characterSpacing = 4f;
            SetAnchors(footer.rectTransform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-28f, 18f), new Vector2(360f, 26f), new Vector2(1f, 0f));

            // Painel Save Slots (01..04) — fiel ao Preview AI Studio (ecrã inteiro sobre as ruínas, sem cartão opaco)
            var slotsWin = CreateWindowGroup("SaveSlotsPanel", viewportFrame, startOpen: false, playAudio: true);
            ctrl.saveSlotsPanel = slotsWin;
            var slotsCard = CreateRect("SlotsCard", slotsWin.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            var slotsTitle = CreateText("Title", slotsCard, "SELECIONAR SAVE SLOT", 24, UIKitPalette.Champagne, TextAlignmentOptions.Center, FontStyles.Normal);
            slotsTitle.characterSpacing = 4.5f;
            SetAnchors(slotsTitle.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 8f), new Vector2(0f, 38f), new Vector2(0.5f, 1f));

            var dividerRow = CreateRect("SlotDivider", slotsCard, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -42f), new Vector2(0f, 14f), new Vector2(0.5f, 0.5f));
            var lineColor = new Color(0.478f, 0.369f, 0.231f, 0.36f);
            var divLeft = CreateImage("LineLeft", dividerRow, lineColor, raycast: false);
            divLeft.rectTransform.anchorMin = new Vector2(0f, 0.5f);
            divLeft.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            divLeft.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            divLeft.rectTransform.offsetMin = new Vector2(0f, -0.5f);
            divLeft.rectTransform.offsetMax = new Vector2(-18f, 0.5f);
            var divDiamond = CreateImage("Diamond", dividerRow, UIKitPalette.Gold, raycast: false);
            SetAnchors(divDiamond.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(8f, 8f));
            divDiamond.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f);
            var divRight = CreateImage("LineRight", dividerRow, lineColor, raycast: false);
            divRight.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
            divRight.rectTransform.anchorMax = new Vector2(1f, 0.5f);
            divRight.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            divRight.rectTransform.offsetMin = new Vector2(18f, -0.5f);
            divRight.rectTransform.offsetMax = new Vector2(0f, 0.5f);

            var slotsStack = CreateRect("SlotsStack", slotsCard, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -10f), new Vector2(620f, 352f));
            var svlg = slotsStack.gameObject.AddComponent<VerticalLayoutGroup>();
            svlg.spacing = 16f;
            svlg.childAlignment = TextAnchor.MiddleCenter;
            svlg.childControlWidth = true;
            svlg.childControlHeight = true;
            svlg.childForceExpandWidth = true;
            svlg.childForceExpandHeight = false;

            for (int i = 1; i <= 4; i++)
            {
                var rowBtn = CreateChamferButton($"Slot_0{i}", slotsStack, "", 620f, 76f);
                var rowLbl = rowBtn.GetComponentInChildren<TextMeshProUGUI>();
                if (rowLbl != null) Object.DestroyImmediate(rowLbl.gameObject);

                var st = CreateText("SlotTitle", rowBtn.transform, $"SLOT 0{i} · VAZIO", 19, UIKitPalette.Ivory, TextAlignmentOptions.Center, FontStyles.Normal);
                st.characterSpacing = 1.5f;
                st.rectTransform.anchorMin = Vector2.zero;
                st.rectTransform.anchorMax = Vector2.one;
                st.rectTransform.pivot = new Vector2(0.5f, 0.5f);
                st.rectTransform.offsetMin = new Vector2(20f, 0f);
                st.rectTransform.offsetMax = new Vector2(-20f, 0f);

                var sm = CreateText("SlotMeta", rowBtn.transform, "", 14, UIKitPalette.Sand, TextAlignmentOptions.Left);
                sm.rectTransform.anchorMin = new Vector2(0f, 0f);
                sm.rectTransform.anchorMax = new Vector2(0.76f, 0.5f);
                sm.rectTransform.pivot = new Vector2(0f, 0.5f);
                sm.rectTransform.offsetMin = new Vector2(28f, 6f);
                sm.rectTransform.offsetMax = new Vector2(-8f, -2f);
                sm.gameObject.SetActive(false);

                var sp = CreateText("SlotPct", rowBtn.transform, "", 20, UIKitPalette.Champagne, TextAlignmentOptions.Right, FontStyles.Bold);
                sp.rectTransform.anchorMin = new Vector2(0.76f, 0f);
                sp.rectTransform.anchorMax = new Vector2(1f, 1f);
                sp.rectTransform.pivot = new Vector2(1f, 0.5f);
                sp.rectTransform.offsetMin = new Vector2(0f, 0f);
                sp.rectTransform.offsetMax = new Vector2(-32f, 0f);
                sp.gameObject.SetActive(false);

                var rowFx = rowBtn.GetComponent<UIKitButtonFX>();
                if (rowFx != null)
                {
                    rowFx.targetLabel = st;
                    rowFx.extraLabels = new Graphic[] { sm, sp };
                }

                ctrl.slotButtons.Add(rowBtn);
                ctrl.slotTitleTexts.Add(st);
                ctrl.slotMetaTexts.Add(sm);
                ctrl.slotPctTexts.Add(sp);
            }

            ctrl.saveSlotsBackButton = CreateChamferButton("Btn_Voltar", slotsCard, "VOLTAR [B]", 168f, 46f);
            SetAnchors((RectTransform)ctrl.saveSlotsBackButton.transform, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 14f), new Vector2(168f, 46f), new Vector2(0f, 0f));
            var backLbl = ctrl.saveSlotsBackButton.GetComponentInChildren<TextMeshProUGUI>();
            if (backLbl != null)
            {
                backLbl.fontSize = 15f;
                backLbl.characterSpacing = 1.5f;
            }

            ctrl.clearSavesButton = CreateChamferButton("Btn_LimparSaves", slotsCard, "LIMPAR SAVES", 180f, 46f, isDanger: true);
            SetAnchors((RectTransform)ctrl.clearSavesButton.transform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(0f, 14f), new Vector2(180f, 46f), new Vector2(1f, 0f));
            var clearLbl = ctrl.clearSavesButton.GetComponentInChildren<TextMeshProUGUI>();
            if (clearLbl != null)
            {
                clearLbl.fontSize = 15f;
                clearLbl.characterSpacing = 1.5f;
            }
            ctrl.clearSavesButton.gameObject.SetActive(false);

            // Painel Definições Partilhado (HLD Outline-Free — idêntico ao Preview e ao Pause Menu)
            var setWin = CreateWindowGroup("SettingsPanel", viewportFrame, startOpen: false, playAudio: true);
            ctrl.settingsPanel = setWin;
            ctrl.settingsController = BuildSharedSettingsPanel((RectTransform)setWin.transform);

            // Painel Créditos Editáveis — sem cabeçalho nem borda externa
            var credWin = CreateWindowGroup("CreditsPanel", viewportFrame, startOpen: false, playAudio: true);
            ctrl.creditsPanel = credWin;
            var credCard = CreateSurfacePanel("CreditsCard", credWin.transform, new Vector2(980f, 540f));
            ctrl.creditsEditButton = CreateChamferButton("Btn_EditarCred", credCard, "Editar", 140f, 38f);
            SetAnchors((RectTransform)ctrl.creditsEditButton.transform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-190f, -28f), new Vector2(140f, 38f), new Vector2(1f, 1f));
            ctrl.creditsEditButtonLabel = ctrl.creditsEditButton.GetComponentInChildren<TextMeshProUGUI>();
            ctrl.creditsBackButton = CreateChamferButton("Btn_VoltarCred", credCard, "Voltar", 140f, 38f);
            SetAnchors((RectTransform)ctrl.creditsBackButton.transform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-40f, -28f), new Vector2(140f, 38f), new Vector2(1f, 1f));

            string[] credLabels = { "PROGRAMAÇÃO", "DIREÇÃO ARTÍSTICA", "MÚSICA & SOM", "AGRADECIMENTOS" };
            string[] credDefaults = { "Luluca GameDev", "Desolate Royal Fantasy", "Molimo Audio Team", "Comunidade Molimo" };
            var credGrid = CreateRect("CredGrid", credCard, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -18f), new Vector2(880f, 320f));
            var glg = credGrid.gameObject.AddComponent<GridLayoutGroup>();
            glg.cellSize = new Vector2(425f, 120f);
            glg.spacing = new Vector2(30f, 24f);
            glg.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            glg.constraintCount = 2;

            for (int i = 0; i < 4; i++)
            {
                var box = CreateRect($"Cred_{i}", credGrid, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                var lbl = CreateText("Label", box, credLabels[i], 14, UIKitPalette.Gold, TextAlignmentOptions.Left, FontStyles.Bold);
                SetAnchors(lbl.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), Vector2.zero, new Vector2(0f, 26f), new Vector2(0.5f, 1f));
                var inp = CreateInputField($"Input_{i}", box, credDefaults[i], 18);
                SetAnchors((RectTransform)inp.transform, new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(0f, -32f), new Vector2(0f, -44f), new Vector2(0.5f, 1f));
                ctrl.creditInputs[i] = inp;
            }

            // Modal Confirmar Sair
            ctrl.quitModal = CreateModalBackdrop("QuitModal", root, new Vector2(560f, 280f), out RectTransform quitCard);
            var qTitle = CreateText("Title", quitCard, "DESEJA SAIR?", 24, UIKitPalette.Champagne, TextAlignmentOptions.Left, FontStyles.Bold);
            SetAnchors(qTitle.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(32f, -28f), new Vector2(-64f, 36f), new Vector2(0.5f, 1f));
            var qBody = CreateText("Body", quitCard, "Tem a certeza que deseja sair do jogo?", 17, UIKitPalette.Parchment, TextAlignmentOptions.Left);
            SetAnchors(qBody.rectTransform, new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), new Vector2(32f, 4f), new Vector2(-64f, 70f), new Vector2(0.5f, 0.5f));
            ctrl.quitNoButton = CreateChamferButton("Btn_Nao", quitCard, "Não", 140f, 44f);
            SetAnchors((RectTransform)ctrl.quitNoButton.transform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-188f, 28f), new Vector2(140f, 44f), new Vector2(1f, 0f));
            ctrl.quitYesButton = CreateChamferButton("Btn_ConfirmarSair", quitCard, "Confirmar", 148f, 44f, isDanger: true);
            SetAnchors((RectTransform)ctrl.quitYesButton.transform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-32f, 28f), new Vector2(148f, 44f), new Vector2(1f, 0f));

            // Modal Sobrescrever Save
            ctrl.overwriteModal = CreateModalBackdrop("OverwriteModal", root, new Vector2(620f, 300f), out RectTransform ovCard);
            ctrl.overwriteTitleText = CreateText("Title", ovCard, "SLOT 01", 24, UIKitPalette.Champagne, TextAlignmentOptions.Left, FontStyles.Bold);
            SetAnchors(ctrl.overwriteTitleText.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(32f, -28f), new Vector2(-64f, 36f), new Vector2(0.5f, 1f));
            ctrl.overwriteMetaText = CreateText("Meta", ovCard, "", 16, UIKitPalette.Parchment, TextAlignmentOptions.Left);
            SetAnchors(ctrl.overwriteMetaText.rectTransform, new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), new Vector2(32f, 8f), new Vector2(-64f, 60f), new Vector2(0.5f, 0.5f));
            ctrl.overwriteContinueButton = CreateChamferButton("Btn_OvCont", ovCard, "Continuar", 160f, 44f, isPrimary: true);
            SetAnchors((RectTransform)ctrl.overwriteContinueButton.transform, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(32f, 28f), new Vector2(160f, 44f), new Vector2(0f, 0f));
            ctrl.overwriteConfirmButton = CreateChamferButton("Btn_OvSobr", ovCard, "Sobrescrever", 170f, 44f, isDanger: true);
            SetAnchors((RectTransform)ctrl.overwriteConfirmButton.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 28f), new Vector2(170f, 44f), new Vector2(0.5f, 0f));
            ctrl.overwriteCloseButton = CreateChamferButton("Btn_OvFechar", ovCard, "Fechar", 140f, 44f);
            SetAnchors((RectTransform)ctrl.overwriteCloseButton.transform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-32f, 28f), new Vector2(140f, 44f), new Vector2(1f, 0f));
        }

        /* ── 02. REGISTO / INSERIR NOME (PORTUGUÊS) ─────────────────────────── */
        private static void BuildRegistration(RectTransform root)
        {
            var ctrl = root.gameObject.AddComponent<UIKitRegistrationController>();
            AddBackdrop(root, withVeins: false, withLeftGradient: true);
            var ruinsTf = root.Find("Backdrop_Ruins");
            if (ruinsTf != null)
            {
                var ruinsImg = ruinsTf.GetComponent<Image>();
                if (ruinsImg != null)
                    ruinsImg.color = new Color(0.58f, 0.58f, 0.58f, 1f);
            }

            // Quadro transparente sobre as ruínas (sem cabeçalho nem borda externa)
            var frame = CreateRect("RegistrationFrame", root, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            ctrl.tabTitleText = null;
            ctrl.charCountText = null;

            // Coluna central flutuando diretamente sobre as ruínas (proporções exatas 1920x1080 do Preview)
            var center = CreateRect("CenterStack", frame, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1140f, 680f));

            var heading = CreateText("Heading", center, "INSERIR NOME", 36, UIKitPalette.Ivory, TextAlignmentOptions.Center, FontStyles.Bold);
            heading.characterSpacing = 9.5f;
            SetAnchors(heading.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 268f), new Vector2(900f, 48f));

            // Campo escuro translúcido sem linha dourada inferior (igual .vkb-name-row: 460x40 × ~1.92)
            var nameBg = CreateImage("NameInput", center, new Color(0.043f, 0.035f, 0.027f, 0.72f), raycast: true);
            SetAnchors(nameBg.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 182f), new Vector2(896f, 76f));
            var textArea = CreateRect("Text Area", nameBg.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            textArea.offsetMin = new Vector2(24f, 6f);
            textArea.offsetMax = new Vector2(-140f, -6f);
            textArea.gameObject.AddComponent<RectMask2D>();
            var inputTxt = CreateText("Text", textArea, "", 36, UIKitPalette.Ivory, TextAlignmentOptions.Center);
            inputTxt.characterSpacing = 7.5f;
            SetAnchors(inputTxt.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var inp = nameBg.gameObject.AddComponent<TMP_InputField>();
            inp.textViewport = textArea;
            inp.textComponent = inputTxt;
            inp.text = "";
            inp.customCaretColor = true;
            inp.caretWidth = 0;
            inp.caretColor = new Color(UIKitPalette.Champagne.r, UIKitPalette.Champagne.g, UIKitPalette.Champagne.b, 0f);
            ctrl.nameInput = inp;

            ctrl.inlineCharCountText = CreateText("CharCountInline", nameBg.transform, "0 / 16", 19, UIKitPalette.Champagne, TextAlignmentOptions.Right);
            ctrl.inlineCharCountText.characterSpacing = 1f;
            SetAnchors(ctrl.inlineCharCountText.rectTransform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-22f, 0f), new Vector2(92f, 28f), new Vector2(1f, 0.5f));

            // Cursor em bloco champagne alinhado à direita junto de "0 / 16" (igual .vkb-block-caret)
            var caretImg = CreateImage("BlockCaret", nameBg.transform, UIKitPalette.ChampagneStam, raycast: false);
            SetAnchors(caretImg.rectTransform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-124f, 0f), new Vector2(13f, 36f));
            caretImg.transform.SetAsLastSibling();
            ctrl.blockCaret = caretImg;

            // Teclado virtual contíguo escalonado (zero gap, fundo matte #0C0A08, bordas quase invisíveis)
            string[][] rows =
            {
                new[] { "Q","W","E","R","T","Y","U","I","O","P" },
                new[] { "A","S","D","F","G","H","J","K","L" },
                new[] { "Z","X","C","V","B","N","M","—","ENT" }
            };
            int[] rowLeftOffsets = { 0, 27, 65 };

            var kbWrap = CreateRect("VirtualKeyboard", center, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -38f), new Vector2(1100f, 276f));
            var kvlg = kbWrap.gameObject.AddComponent<VerticalLayoutGroup>();
            kvlg.spacing = 0f;
            kvlg.childAlignment = TextAnchor.MiddleCenter;
            kvlg.childControlWidth = false;
            kvlg.childControlHeight = false;

            Color keyBgNorm      = new Color(0.047f, 0.039f, 0.031f, 0.98f);
            Color keyBgHover     = UIKitPalette.ChampagneStam;
            Color keyBorderNorm  = new Color(0.651f, 0.584f, 0.471f, 0.04f);
            Color keyBorderHover = UIKitPalette.Ivory;

            for (int r = 0; r < rows.Length; r++)
            {
                var rowGo = CreateRect($"Row_{r}", kbWrap, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1100f, 92f));
                AddLayoutEl(rowGo.gameObject, 92f, 1100f);
                var hlg = rowGo.gameObject.AddComponent<HorizontalLayoutGroup>();
                hlg.spacing = 0f;
                hlg.padding = new RectOffset(rowLeftOffsets[r], 0, 0, 0);
                hlg.childAlignment = TextAnchor.MiddleCenter;
                hlg.childControlWidth = false;
                hlg.childControlHeight = false;

                for (int k = 0; k < rows[r].Length; k++)
                {
                    string key = rows[r][k];
                    bool isEnt = key == "ENT";
                    float kw = isEnt ? 161f : 104f;
                    var kBorder = CreateImage($"Key_{key}", rowGo, keyBorderNorm, raycast: true);
                    SetAnchors(kBorder.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(kw, 92f));
                    AddLayoutEl(kBorder.gameObject, 92f, kw);
                    var kBg = CreateImage("Bg", kBorder.transform, keyBgNorm, raycast: false);
                    SetAnchors(kBg.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, new Vector2(-2f, -2f));
                    var kBtn = kBorder.gameObject.AddComponent<Button>();
                    kBtn.targetGraphic = kBorder;
                    var kTxt = CreateText("Label", kBg.transform, key, isEnt ? 23 : 26, isEnt ? UIKitPalette.Champagne : UIKitPalette.Ivory, TextAlignmentOptions.Center, FontStyles.Bold);
                    if (isEnt) kTxt.characterSpacing = 2f;
                    SetAnchors(kTxt.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                    var kFx = kBorder.gameObject.AddComponent<UIKitButtonFX>();
                    kFx.targetBackground = kBg;
                    kFx.targetBorder = kBorder;
                    kFx.targetLabel = kTxt;
                    kFx.animateScale = false;
                    kFx.SetColors(keyBgNorm, keyBgHover, keyBorderNorm, keyBorderHover, isEnt ? UIKitPalette.Champagne : UIKitPalette.Ivory, UIKitPalette.Obsidian);
                    kFx.clickSound = isEnt ? UIKitSoundId.Enter : UIKitSoundId.Click;

                    ctrl.keyButtons.Add(kBtn);
                    ctrl.keyValues.Add(key);
                }
            }

            // 3 botões chanfrados iguais (CONFIRMAR, APAGAR, CANCELAR — 560x35 × ~1.92)
            var actRow = CreateRect("Actions", center, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -262f), new Vector2(1094f, 68f));
            var ahlg = actRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            ahlg.spacing = 31f;
            ahlg.childAlignment = TextAnchor.MiddleCenter;
            ahlg.childControlWidth = false;
            ahlg.childControlHeight = false;

            ctrl.confirmButton = CreateChamferButton("Btn_Confirmar", actRow, "CONFIRMAR", 344f, 68f);
            ctrl.deleteButton  = CreateChamferButton("Btn_Apagar",    actRow, "APAGAR",    344f, 68f);
            ctrl.cancelButton  = CreateChamferButton("Btn_Cancelar",  actRow, "CANCELAR",  344f, 68f);
            Button[] regBtns = { ctrl.confirmButton, ctrl.deleteButton, ctrl.cancelButton };
            for (int i = 0; i < regBtns.Length; i++)
            {
                var lbl = regBtns[i].GetComponentInChildren<TextMeshProUGUI>();
                if (lbl != null)
                {
                    lbl.fontSize = 20f;
                    lbl.fontStyle = FontStyles.Normal;
                    lbl.characterSpacing = 3f;
                }
                var fx = regBtns[i].GetComponent<UIKitButtonFX>();
                if (fx != null)
                {
                    fx.normalBg = new Color(0.047f, 0.039f, 0.031f, 0.96f);
                    fx.ApplyImmediate();
                }
            }
        }

        /* ── 03. CUTSCENE SYSTEM ────────────────────────────────────────────── */
        private static void BuildCutscene(RectTransform root)
        {
            var ctrl = root.gameObject.AddComponent<UIKitCutsceneController>();
            AddBackdrop(root, withVeins: false, withLeftGradient: false);

            var frame = CreateViewportFrame("CutsceneFrame", root, new Vector2(1760f, 920f), "CUTSCENE · SLOT 01", 310f);
            ctrl.tabTitleText = null;

            ctrl.timerText = CreateText("Timer", frame, "1.8s / 12s", 17, UIKitPalette.Champagne, TextAlignmentOptions.Right);
            SetAnchors(ctrl.timerText.rectTransform, new Vector2(0.6f, 1f), new Vector2(1f, 1f), new Vector2(-28f, -20f), new Vector2(0f, 30f), new Vector2(1f, 1f));

            ctrl.cueLabelText = CreateText("CueLabel", frame, "Frame Demo 01 / Sequência Substituível", 15, UIKitPalette.Champagne, TextAlignmentOptions.Left);
            SetAnchors(ctrl.cueLabelText.rectTransform, new Vector2(0f, 1f), new Vector2(0.55f, 1f), new Vector2(28f, -68f), new Vector2(0f, 30f), new Vector2(0f, 1f));

            ctrl.playPauseButton = CreateChamferButton("Btn_PlayPause", frame, "Reproduzir", 164f, 42f);
            SetAnchors((RectTransform)ctrl.playPauseButton.transform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-204f, -64f), new Vector2(164f, 42f), new Vector2(1f, 1f));
            ctrl.playPauseLabel = ctrl.playPauseButton.GetComponentInChildren<TextMeshProUGUI>();

            ctrl.skipButton = CreateChamferButton("Btn_Skip", frame, "Saltar ›", 152f, 42f, isPrimary: true);
            SetAnchors((RectTransform)ctrl.skipButton.transform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-28f, -64f), new Vector2(152f, 42f), new Vector2(1f, 1f));

            var subBg = CreateImage("SubtitleContainer", frame, UIKitPalette.SubtitleBg, raycast: false);
            SetAnchors(subBg.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 44f), new Vector2(1380f, 92f), new Vector2(0.5f, 0f));
            ctrl.subtitleContainer = subBg.gameObject;
            ctrl.subtitleText = CreateText("SubtitleText", subBg.transform,
                "Onde o sol antigo tombou, apenas as veias de ouro ainda recordam o juramento.",
                24, UIKitPalette.Ivory, TextAlignmentOptions.Center);
            SetAnchors(ctrl.subtitleText.rectTransform, Vector2.zero, Vector2.one, new Vector2(36f, 0f), new Vector2(-72f, 0f));
        }

        /* ── 04. HUD IN-GAME ────────────────────────────────────────────────── */
        private static void BuildHud(RectTransform root)
        {
            var ctrl = root.gameObject.AddComponent<UIKitHudController>();
            AddBackdrop(root, withVeins: false, withLeftGradient: false);

            ctrl.statusText = CreateText("StatusLabel", root, "ESTÁVEL", 16, UIKitPalette.Champagne, TextAlignmentOptions.Right, FontStyles.Bold);
            ctrl.statusText.characterSpacing = 3f;
            SetAnchors(ctrl.statusText.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-36f, -28f), new Vector2(220f, 28f), new Vector2(1f, 1f));

            var cluster = CreateImage("HudCluster", root, UIKitPalette.HudClusterBg, raycast: false);
            SetAnchors(cluster.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(32f, -32f), new Vector2(304f, 96f), new Vector2(0f, 1f));

            var portraitBg = CreateImage("PortraitBg", cluster.transform, new Color(0.051f, 0.043f, 0.035f, 0.88f), raycast: false);
            SetAnchors(portraitBg.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(12f, 0f), new Vector2(72f, 72f), new Vector2(0f, 0.5f));
            ctrl.portraitImage = CreateImage("KimPortrait", portraitBg.transform, Color.white, raycast: false);
            ctrl.portraitImage.sprite = LoadSprite(ArtDir + "/HUD/hud_kim_portrait_demo.png");
            ctrl.portraitImage.preserveAspect = true;
            SetAnchors(ctrl.portraitImage.rectTransform, Vector2.zero, Vector2.one, new Vector2(4f, 4f), new Vector2(-8f, -8f));

            var barsCol = CreateRect("BarsColumn", cluster.transform, new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), new Vector2(98f, 0f), new Vector2(-110f, 74f), new Vector2(0f, 0.5f));
            ctrl.playerNameText = CreateText("PlayerName", barsCol, "KIM", 17, UIKitPalette.Ivory, TextAlignmentOptions.Left, FontStyles.Bold);
            ctrl.playerNameText.characterSpacing = 3f;
            SetAnchors(ctrl.playerNameText.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), Vector2.zero, new Vector2(0f, 22f), new Vector2(0.5f, 1f));

            for (int i = 0; i < 4; i++)
            {
                float x = i * 44f;
                var track = CreateImage($"HP_Track_{i}", barsCol, UIKitPalette.BarTrackBg, raycast: false);
                SetAnchors(track.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(x, -29f), new Vector2(40f, 14f), new Vector2(0f, 1f));
                ctrl.hpTrailSegments[i] = CreateFilledBar($"HP_Trail_{i}", track.transform, UIKitPalette.RubyTrail);
                ctrl.hpSegments[i]      = CreateFilledBar($"HP_Fill_{i}",  track.transform, UIKitPalette.Ruby);
            }

            for (int i = 0; i < 3; i++)
            {
                float x = i * 32f;
                var track = CreateImage($"STAM_Track_{i}", barsCol, UIKitPalette.BarTrackBg, raycast: false);
                SetAnchors(track.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(x, -49f), new Vector2(28f, 9f), new Vector2(0f, 1f));
                ctrl.staminaSegments[i] = CreateFilledBar($"STAM_Fill_{i}", track.transform, UIKitPalette.ChampagneStam);
            }

            for (int i = 0; i < 3; i++)
            {
                float x = i * 32f;
                var track = CreateImage($"XP_Track_{i}", barsCol, UIKitPalette.BarTrackBg, raycast: false);
                SetAnchors(track.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(x, -63f), new Vector2(28f, 6f), new Vector2(0f, 1f));
                ctrl.xpSegments[i] = CreateFilledBar($"XP_Fill_{i}", track.transform, UIKitPalette.Gold);
            }

            var simRow = CreateRect("HudSimBar", root, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-28f, 24f), new Vector2(610f, 44f), new Vector2(1f, 0f));
            var shlg = simRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            shlg.spacing = 8f;
            shlg.childAlignment = TextAnchor.MiddleRight;
            shlg.childControlWidth = false;
            shlg.childControlHeight = false;

            ctrl.damageButton      = CreateChamferButton("Btn_Dmg",  simRow, "Dano -15",    132f, 38f, isDanger: true);
            ctrl.healButton        = CreateChamferButton("Btn_Heal", simRow, "Cura +20",    132f, 38f);
            ctrl.staminaCostButton = CreateChamferButton("Btn_Stam", simRow, "Stamina -25", 152f, 38f);
            ctrl.xpGainButton      = CreateChamferButton("Btn_Xp",   simRow, "XP +25",      120f, 38f, isPrimary: true);
        }

        /* ── 05. MAPA DO MUNDO · CARTOGRAFIA ────────────────────────────────── */
        private static void BuildWorldMap(RectTransform root)
        {
            var ctrl = root.gameObject.AddComponent<UIKitWorldMapController>();
            ctrl.solidRouteSprite = _whiteSprite;
            ctrl.dashedRouteSprite = _dashedRouteSprite;
            ctrl.panLimit = new Vector2(360f, 260f);

            AddBackdrop(root, withVeins: false, withLeftGradient: false);
            var tintTf = root.Find("Backdrop_Tint");
            if (tintTf != null)
            {
                var tintImg = tintTf.GetComponent<Image>();
                if (tintImg != null) tintImg.color = new Color(0.020f, 0.016f, 0.012f, 0.94f);
            }

            // Card full-stage com moldura dourada 1px (.hld-map-stage)
            var card = CreateRect("WorldMapCard", root, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1846f, 1028f));
            var cardBorder = card.gameObject.AddComponent<Image>();
            cardBorder.color = new Color(0.784f, 0.635f, 0.353f, 0.72f);
            cardBorder.raycastTarget = false;
            var surface = CreateImage("Surface", card, new Color(0.043f, 0.035f, 0.027f, 0.96f), raycast: false);
            SetAnchors(surface.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, new Vector2(-2f, -2f));

            // Barra de filtros (chips planos sem contorno) alinhada à esquerda
            string[] filterIds = { "Todos", "Descoberto", "Em Progresso", "Bloqueado" };
            string[] filterCaps = { "TODOS", "DESCOBERTO", "EM PROGRESSO", "BLOQUEADO" };
            float[] filterWidths = { 90f, 140f, 168f, 132f };
            var filterRow = CreateRect("FilterRow", card, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(26f, -26f), new Vector2(-610f, 34f), new Vector2(0f, 1f));
            filterRow.offsetMin = new Vector2(26f, 0f);
            filterRow.offsetMax = new Vector2(-610f, -26f);
            filterRow.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, 34f);
            var fhlg = filterRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            fhlg.spacing = 10f;
            fhlg.childControlWidth = false;
            fhlg.childControlHeight = false;

            Color chipNormBg = new Color(0.0784f, 0.0667f, 0.0549f, 0.72f);
            Color chipHoverBg = new Color(0.8745f, 0.8118f, 0.6510f, 0.14f);
            for (int i = 0; i < 4; i++)
            {
                var btn = CreateOutlineButton($"Filter_{filterIds[i]}", filterRow, filterCaps[i], filterWidths[i], 34f);
                var lbl = btn.GetComponentInChildren<TextMeshProUGUI>(true);
                if (lbl != null)
                {
                    lbl.fontSize = 15f;
                    lbl.characterSpacing = 1.4f;
                    lbl.fontStyle = i == 0 ? FontStyles.Bold : FontStyles.Normal;
                }
                var fx = btn.GetComponent<UIKitButtonFX>();
                if (fx != null)
                {
                    fx.SetColors(chipNormBg, chipHoverBg, Color.clear, Color.clear, UIKitPalette.Sand, UIKitPalette.Ivory);
                    fx.SetActiveColors(UIKitPalette.ChampagneStam, Color.clear, UIKitPalette.Obsidian);
                }
                ctrl.filterButtons[i] = btn;
            }

            // Botão ROTAS [Y] isolado à direita da barra de filtros
            ctrl.routesToggleButton = CreateOutlineButton("Btn_Routes", card, "ROTAS [Y]", 124f, 34f);
            var rLe = ctrl.routesToggleButton.GetComponent<LayoutElement>();
            if (rLe != null) Object.DestroyImmediate(rLe);
            SetAnchors((RectTransform)ctrl.routesToggleButton.transform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-475f, -26f), new Vector2(124f, 34f), new Vector2(1f, 1f));
            var rLbl = ctrl.routesToggleButton.GetComponentInChildren<TextMeshProUGUI>(true);
            if (rLbl != null) { rLbl.fontSize = 15f; rLbl.characterSpacing = 1.4f; }
            var rfx = ctrl.routesToggleButton.GetComponent<UIKitButtonFX>();
            if (rfx != null)
            {
                rfx.SetColors(chipNormBg, chipHoverBg, Color.clear, Color.clear, UIKitPalette.Sand, UIKitPalette.Ivory);
                rfx.SetActiveColors(UIKitPalette.ChampagneStam, Color.clear, UIKitPalette.Obsidian);
                rfx.SetSelected(true);
            }

            // Viewport principal de cartografia
            var vpImg = CreateImage("MapViewport", card, Color.white, raycast: true);
            vpImg.sprite = _mapRadialSprite != null ? _mapRadialSprite : _whiteSprite;
            if (_mapRadialSprite == null) vpImg.color = UIKitPalette.VoidDeep;
            vpImg.rectTransform.anchorMin = Vector2.zero;
            vpImg.rectTransform.anchorMax = Vector2.one;
            vpImg.rectTransform.offsetMin = new Vector2(26f, 88f);
            vpImg.rectTransform.offsetMax = new Vector2(-475f, -74f);
            vpImg.gameObject.AddComponent<RectMask2D>();
            ctrl.mapViewport = vpImg.rectTransform;

            if (_pixelGridSprite != null)
            {
                var gridOverlay = CreateImage("PixelGrid", vpImg.transform, new Color(1f, 1f, 1f, 0.065f), raycast: false);
                gridOverlay.sprite = _pixelGridSprite;
                gridOverlay.type = Image.Type.Tiled;
                gridOverlay.pixelsPerUnitMultiplier = 1.667f;
                SetAnchors(gridOverlay.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            }

            var canvasRt = CreateRect("MapCanvas", vpImg.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1345f, 866f));
            ctrl.mapCanvas = canvasRt;

            var routesGo = CreateRect("Routes", canvasRt, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            ctrl.routesContainer = routesGo.gameObject;

            var mapTextAsset = AssetDatabase.LoadAssetAtPath<TextAsset>(DataDir + "/map_regions.json");
            var mapDb = mapTextAsset != null ? JsonUtility.FromJson<UIKitMapDatabase>(mapTextAsset.text) : new UIKitMapDatabase();

            Vector2 ToCanvasPos(float px, float py) => new Vector2((px - 50f) * 12.8f, (50f - py) * 8.2f);
            UIKitMapRegionData FindReg(string id) => mapDb.regions.Find(r => r.id == id);

            foreach (var rt in mapDb.routes)
            {
                var a = FindReg(rt.from);
                var b = FindReg(rt.to);
                if (a == null || b == null) continue;
                Vector2 pa = ToCanvasPos(a.x, a.y);
                Vector2 pb = ToCanvasPos(b.x, b.y);
                Vector2 diff = pb - pa;
                float dist = diff.magnitude;
                float angle = Mathf.Atan2(diff.y, diff.x) * Mathf.Rad2Deg;
                bool blocked = a.state == "Bloqueado" || b.state == "Bloqueado";

                var line = CreateImage($"Route_{rt.from}_{rt.to}", routesGo,
                    blocked ? new Color(0.788f, 0.306f, 0.306f, 0.48f) : new Color(0.875f, 0.812f, 0.651f, 0.34f),
                    raycast: false);
                line.sprite = blocked && _dashedRouteSprite != null ? _dashedRouteSprite : _whiteSprite;
                line.type = blocked && _dashedRouteSprite != null ? Image.Type.Tiled : Image.Type.Simple;
                SetAnchors(line.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), (pa + pb) * 0.5f, new Vector2(dist, 4f));
                line.rectTransform.localRotation = Quaternion.Euler(0f, 0f, angle);
                ctrl.routeLines.Add(line.rectTransform);
                ctrl.routePairs.Add(rt);
            }

            foreach (var reg in mapDb.regions)
            {
                Vector2 pos = ToCanvasPos(reg.x, reg.y);
                var nodeBg = CreateImage($"Node_{reg.id}", canvasRt, new Color(0.051f, 0.043f, 0.035f, 0.72f), raycast: true);
                SetAnchors(nodeBg.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, new Vector2(88f, 72f));
                var nodeGo = nodeBg.rectTransform;
                var nodeBtn = nodeGo.gameObject.AddComponent<Button>();
                nodeBtn.targetGraphic = nodeBg;
                var fx = nodeGo.gameObject.AddComponent<UIKitButtonFX>();
                fx.animateScale = true;
                fx.hoverScale = 1.12f;
                fx.clickSound = UIKitSoundId.MapRegionSelect;
                fx.targetBackground = nodeBg;
                fx.targetBorder = null;
                fx.SetColors(
                    new Color(0.051f, 0.043f, 0.035f, 0.72f),
                    new Color(0.114f, 0.090f, 0.063f, 0.92f),
                    Color.clear, Color.clear, Color.white, Color.white);

                var diamond = CreateImage("Diamond", nodeGo, UIKitPalette.ForMapState(reg.state), raycast: false);
                SetAnchors(diamond.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 10f), new Vector2(22f, 22f));
                diamond.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f);

                bool locked = reg.state == "Bloqueado";
                var label = CreateText("Label", nodeGo, locked ? "???" : reg.code, 16, locked ? UIKitPalette.SandMuted : UIKitPalette.Ivory, TextAlignmentOptions.Center, FontStyles.Bold);
                SetAnchors(label.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -16f), new Vector2(110f, 24f));

                if (reg.isKimHere)
                {
                    var pulse = CreateImage("KimPulseRing", canvasRt, new Color(0.902f, 0.827f, 0.639f, 0.55f), raycast: false);
                    SetAnchors(pulse.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos + new Vector2(0f, 46f), new Vector2(30f, 30f));
                    pulse.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f);
                    ctrl.kimPulseRing = pulse.rectTransform;

                    var kimIcon = CreateImage("KimMarker", canvasRt, Color.white, raycast: false);
                    kimIcon.sprite = LoadSprite(ArtDir + "/Map/map_marker_kim.png");
                    kimIcon.preserveAspect = true;
                    SetAnchors(kimIcon.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos + new Vector2(0f, 46f), new Vector2(28f, 28f));
                }

                if (reg.hasObjective)
                {
                    var objIcon = CreateImage("ObjectiveMarker", canvasRt, Color.white, raycast: false);
                    objIcon.sprite = LoadSprite(ArtDir + "/Map/map_marker_objective.png");
                    objIcon.preserveAspect = true;
                    SetAnchors(objIcon.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos + new Vector2(64f, 42f), new Vector2(22f, 22f));
                }

                ctrl.nodeButtons.Add(nodeBtn);
                ctrl.nodeDiamonds.Add(diamond);
                ctrl.nodeLabels.Add(label);
                ctrl.nodeRegionIds.Add(reg.id);
            }

            var compass = CreateImage("CompassRose", vpImg.transform, new Color(1f, 1f, 1f, 0.72f), raycast: false);
            compass.sprite = LoadSprite(ArtDir + "/Map/map_compass_rose_base.png");
            compass.preserveAspect = true;
            SetAnchors(compass.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-20f, -20f), new Vector2(56f, 56f), new Vector2(1f, 1f));

            // Barra inferior de Zoom chanfrada + Dica à direita
            var zoomRow = CreateRect("ZoomRow", card, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(26f, 26f), new Vector2(-500f, 46f), new Vector2(0f, 0f));
            var zhlg = zoomRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            zhlg.spacing = 12f;
            zhlg.childControlWidth = false;
            zhlg.childControlHeight = false;
            ctrl.zoomInButton    = CreateChamferButton("Btn_ZoomIn",    zoomRow, "ZOOM +",         124f, 46f, slicePpuMultiplier: 1.4f);
            ctrl.zoomOutButton   = CreateChamferButton("Btn_ZoomOut",   zoomRow, "ZOOM −",         124f, 46f, slicePpuMultiplier: 1.4f);
            ctrl.centerKimButton = CreateChamferButton("Btn_CenterKim", zoomRow, "CENTRAR EM KIM", 212f, 46f, slicePpuMultiplier: 1.4f);
            var ckFx = ctrl.centerKimButton.GetComponent<UIKitButtonFX>();
            if (ckFx != null)
            {
                ckFx.SetColors(
                    new Color(0.043f, 0.035f, 0.027f, 0.40f),
                    new Color(0.8745f, 0.8118f, 0.6510f, 0.14f),
                    new Color(0.478f, 0.369f, 0.231f, 0.52f),
                    UIKitPalette.ChampagneBright,
                    UIKitPalette.Champagne,
                    UIKitPalette.Ivory);
            }

            var hintText = CreateText("HintText", card, "Arraste ou R-Stick: Pan · Roda: Zoom", 15, UIKitPalette.SandMuted, TextAlignmentOptions.Right);
            SetAnchors(hintText.rectTransform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-475f, 26f), new Vector2(460f, 46f), new Vector2(1f, 0f));

            // Inspetor lateral direito (toda a altura interna, alinhado no topo com os filtros)
            var insp = CreateRect("MapInspector", card, new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(-26f, 0f), new Vector2(427f, -52f), new Vector2(1f, 0.5f));
            var ivLine = CreateImage("Divider", insp, new Color(0.478f, 0.369f, 0.231f, 0.25f), raycast: false);
            SetAnchors(ivLine.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 1f), Vector2.zero, new Vector2(1f, 0f), new Vector2(0f, 0.5f));

            ctrl.inspectorCodeText = CreateText("Code", insp, "SEC-01 · POSIÇÃO ATUAL: KIM", 15, UIKitPalette.SandMuted, TextAlignmentOptions.Left);
            ctrl.inspectorCodeText.characterSpacing = 2f;
            SetAnchors(ctrl.inspectorCodeText.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(22f, 0f), new Vector2(-22f, 24f), new Vector2(0f, 1f));
            ctrl.inspectorNameText = CreateText("Name", insp, "Santuário Exterior", 25, UIKitPalette.Ivory, TextAlignmentOptions.Left, FontStyles.Bold);
            SetAnchors(ctrl.inspectorNameText.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(22f, -30f), new Vector2(-22f, 38f), new Vector2(0f, 1f));

            ctrl.inspectorStateDiamond = CreateImage("StateDiamond", insp, UIKitPalette.ChampagneStam, raycast: false);
            SetAnchors(ctrl.inspectorStateDiamond.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(29f, -82f), new Vector2(14f, 14f), new Vector2(0.5f, 0.5f));
            ctrl.inspectorStateDiamond.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f);
            ctrl.inspectorStateText = CreateText("StateText", insp, "DESCOBERTO", 17, UIKitPalette.ChampagneStam, TextAlignmentOptions.Left, FontStyles.Bold);
            ctrl.inspectorStateText.characterSpacing = 1.5f;
            SetAnchors(ctrl.inspectorStateText.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(48f, -71f), new Vector2(-48f, 26f), new Vector2(0f, 1f));

            var hl = CreateImage("Hairline", insp, new Color(0.478f, 0.369f, 0.231f, 0.22f), raycast: false);
            SetAnchors(hl.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(22f, -110f), new Vector2(-22f, 1f), new Vector2(0f, 0.5f));

            var objLbl = CreateText("ObjLabel", insp, "OBJETIVO", 15, UIKitPalette.Gold, TextAlignmentOptions.Left);
            objLbl.characterSpacing = 2.5f;
            SetAnchors(objLbl.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(22f, -126f), new Vector2(-22f, 22f), new Vector2(0f, 1f));
            ctrl.inspectorObjectiveText = CreateText("ObjText", insp, "Ativar o monólito central de Molimo", 19, UIKitPalette.Champagne, TextAlignmentOptions.TopLeft);
            SetAnchors(ctrl.inspectorObjectiveText.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(22f, -152f), new Vector2(-22f, 54f), new Vector2(0f, 1f));
            ctrl.inspectorDescText = CreateText("DescText", insp, "", 18, UIKitPalette.Parchment, TextAlignmentOptions.TopLeft);
            SetAnchors(ctrl.inspectorDescText.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(22f, -214f), new Vector2(-22f, 140f), new Vector2(0f, 1f));

            ctrl.focusRegionButton = CreateChamferButton("Btn_FocusRegion", insp, "◆ FOCAR REGIÃO [A]", 405f, 48f, isPrimary: true, slicePpuMultiplier: 1.4f);
            var focusLe = ctrl.focusRegionButton.GetComponent<LayoutElement>();
            if (focusLe != null) { focusLe.minWidth = -1f; focusLe.preferredWidth = -1f; }
            var focusRt = (RectTransform)ctrl.focusRegionButton.transform;
            focusRt.anchorMin = new Vector2(0f, 0f);
            focusRt.anchorMax = new Vector2(1f, 0f);
            focusRt.pivot = new Vector2(0.5f, 0f);
            focusRt.offsetMin = new Vector2(22f, 58f);
            focusRt.offsetMax = new Vector2(0f, 106f);
            var focusFx = ctrl.focusRegionButton.GetComponent<UIKitButtonFX>();
            if (focusFx != null)
            {
                focusFx.SetColors(
                    UIKitPalette.ChampagneStam,
                    UIKitPalette.ChampagneBright,
                    UIKitPalette.Ivory,
                    new Color(1f, 0.9725f, 0.8941f, 1f),
                    UIKitPalette.Obsidian,
                    UIKitPalette.Obsidian);
            }

            ctrl.cycleStateButton = CreateChamferButton("Btn_CycleState", insp, "ALTERNAR ESTADO [X]", 405f, 48f, slicePpuMultiplier: 1.4f);
            var cycleLe = ctrl.cycleStateButton.GetComponent<LayoutElement>();
            if (cycleLe != null) { cycleLe.minWidth = -1f; cycleLe.preferredWidth = -1f; }
            var cycleRt = (RectTransform)ctrl.cycleStateButton.transform;
            cycleRt.anchorMin = new Vector2(0f, 0f);
            cycleRt.anchorMax = new Vector2(1f, 0f);
            cycleRt.pivot = new Vector2(0.5f, 0f);
            cycleRt.offsetMin = new Vector2(22f, 0f);
            cycleRt.offsetMax = new Vector2(0f, 48f);
        }

        /* ── 06. INVENTÁRIO ─────────────────────────────────────────────────── */
        private static void BuildInventory(RectTransform root)
        {
            var ctrl = root.gameObject.AddComponent<UIKitInventoryController>();
            AddBackdrop(root, withVeins: false, withLeftGradient: false);

            var card = CreateSurfacePanel("InventoryCard", root, new Vector2(1580f, 820f));
            ctrl.slotsCountText = CreateText("SlotsCount", card, "16 / 20 espaços", 15, UIKitPalette.Gold, TextAlignmentOptions.Center);
            SetAnchors(ctrl.slotsCountText.rectTransform, new Vector2(0.35f, 1f), new Vector2(0.65f, 1f), new Vector2(0f, -24f), new Vector2(0f, 34f), new Vector2(0.5f, 1f));
            ctrl.aurumText = CreateText("AurumBalance", card, "1.450 AURUM", 18, UIKitPalette.Ivory, TextAlignmentOptions.Right, FontStyles.Bold);
            SetAnchors(ctrl.aurumText.rectTransform, new Vector2(0.6f, 1f), new Vector2(1f, 1f), new Vector2(-36f, -24f), new Vector2(0f, 34f), new Vector2(1f, 1f));

            string[] cats = { "Todos", "Armas", "Escudos", "Armaduras", "Relíquias", "Consumíveis" };
            var tabRow = CreateRect("CategoryTabs", card, new Vector2(0f, 1f), new Vector2(0.60f, 1f), new Vector2(36f, -86f), new Vector2(-24f, 40f), new Vector2(0f, 1f));
            var thlg = tabRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            thlg.spacing = 6f;
            thlg.childControlWidth = false;
            thlg.childControlHeight = false;
            for (int i = 0; i < cats.Length; i++)
            {
                ctrl.categoryButtons[i] = CreateOutlineButton($"Tab_{cats[i]}", tabRow, cats[i], 138f, 36f);
                var fx = ctrl.categoryButtons[i].GetComponent<UIKitButtonFX>();
                if (fx != null) fx.SetActiveColors(UIKitPalette.ChampagneStam, UIKitPalette.ChampagneBright, UIKitPalette.Obsidian);
            }

            var gridGo = CreateRect("ItemGrid", card, new Vector2(0f, 0f), new Vector2(0.60f, 1f), new Vector2(36f, 40f), new Vector2(-48f, -194f), new Vector2(0f, 0f));
            var glg = gridGo.gameObject.AddComponent<GridLayoutGroup>();
            glg.cellSize = new Vector2(146f, 146f);
            glg.spacing = new Vector2(12f, 12f);
            glg.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            glg.constraintCount = 5;

            var invItemsTa = AssetDatabase.LoadAssetAtPath<TextAsset>(DataDir + "/items.json");
            var invItemsDb = invItemsTa != null ? JsonUtility.FromJson<UIKitItemsDatabase>(invItemsTa.text) : new UIKitItemsDatabase();
            var invList = invItemsDb?.items ?? new List<UIKitItemData>();

            for (int i = 0; i < 20; i++)
            {
                bool hasItem = i < invList.Count;
                UIKitItemData item = hasItem ? invList[i] : null;
                Sprite itemSprite = hasItem && !string.IsNullOrEmpty(item.spritePath) ? LoadSprite(item.spritePath) : null;

                Color borderCol = hasItem
                    ? (item.rarity == "Sagrado"
                        ? new Color(0.902f, 0.827f, 0.639f, 0.78f)
                        : (item.rarity == "Nobre"
                            ? new Color(0.784f, 0.635f, 0.353f, 0.68f)
                            : new Color(0.651f, 0.525f, 0.314f, 0.55f)))
                    : new Color(0.478f, 0.369f, 0.231f, 0.30f);

                var slotBorder = CreateImage($"Slot_{i}", gridGo, borderCol, raycast: true);
                if (_chamferBorderSprite != null) { slotBorder.sprite = _chamferBorderSprite; slotBorder.type = Image.Type.Sliced; }
                var slotBg = CreateImage("Bg", slotBorder.transform, hasItem ? UIKitPalette.Stone : new Color(0.078f, 0.067f, 0.055f, 0.62f), raycast: false);
                if (_chamferFillSprite != null) { slotBg.sprite = _chamferFillSprite; slotBg.type = Image.Type.Sliced; }
                SetAnchors(slotBg.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, new Vector2(-2f, -2f));
                var btn = slotBorder.gameObject.AddComponent<Button>();
                btn.targetGraphic = slotBorder;
                btn.interactable = hasItem;
                var fx = slotBorder.gameObject.AddComponent<UIKitButtonFX>();
                fx.targetBackground = slotBg;
                fx.targetBorder = slotBorder;
                fx.hoverScale = 1.0f;
                fx.clickSound = UIKitSoundId.Select;
                if (hasItem)
                    fx.SetColors(UIKitPalette.Stone, new Color(0.184f, 0.149f, 0.114f, 1f), borderCol, new Color(0.784f, 0.635f, 0.353f, 0.82f), UIKitPalette.Ivory, UIKitPalette.Ivory);
                else
                    fx.SetColors(new Color(0.078f, 0.067f, 0.055f, 0.62f), new Color(0.078f, 0.067f, 0.055f, 0.62f), borderCol, borderCol, UIKitPalette.SandMuted, UIKitPalette.SandMuted);
                fx.SetActiveColors(new Color(0.212f, 0.176f, 0.133f, 1f), new Color(0.847f, 0.753f, 0.541f, 1f), UIKitPalette.Ivory);

                var icon = CreateImage("Icon", slotBg.transform, Color.white, raycast: false);
                icon.sprite = itemSprite;
                icon.enabled = hasItem && itemSprite != null;
                icon.preserveAspect = true;
                SetAnchors(icon.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(68f, 68f));

                var qty = CreateText("Qty", slotBg.transform, hasItem && item.quantity > 1 ? item.quantity.ToString() : "", 16, UIKitPalette.Ivory, TextAlignmentOptions.Right, FontStyles.Bold);
                SetAnchors(qty.rectTransform, new Vector2(0.5f, 0f), new Vector2(1f, 0f), new Vector2(-8f, 6f), new Vector2(0f, 24f), new Vector2(1f, 0f));

                var empty = CreateImage("EmptyDiamond", slotBg.transform, new Color(0.478f, 0.369f, 0.231f, 0.35f), raycast: false);
                SetAnchors(empty.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(10f, 10f));
                empty.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f);
                empty.gameObject.SetActive(!hasItem);

                ctrl.slotButtons.Add(btn);
                ctrl.slotBorderImages.Add(slotBorder);
                ctrl.slotIconImages.Add(icon);
                ctrl.slotQtyTexts.Add(qty);
                ctrl.slotEmptyMarkers.Add(empty);
            }

            var insp = CreateRect("Inspector", card, new Vector2(0.60f, 0f), new Vector2(1f, 1f), new Vector2(24f, 40f), new Vector2(-60f, -128f), new Vector2(0f, 0f));
            var vLine = CreateImage("VLine", insp, UIKitPalette.HairlineBronze, raycast: false);
            SetAnchors(vLine.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(-20f, 0f), new Vector2(1f, 0f), new Vector2(0f, 0.5f));

            var iconBox = CreateImage("IconBox", insp, new Color(0.784f, 0.635f, 0.353f, 0.58f), raycast: false);
            if (_chamferBorderSprite != null) { iconBox.sprite = _chamferBorderSprite; iconBox.type = Image.Type.Sliced; }
            SetAnchors(iconBox.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, -10f), new Vector2(96f, 96f), new Vector2(0f, 1f));
            var iconBoxBg = CreateImage("Bg", iconBox.transform, UIKitPalette.Stone, raycast: false);
            if (_chamferFillSprite != null) { iconBoxBg.sprite = _chamferFillSprite; iconBoxBg.type = Image.Type.Sliced; }
            SetAnchors(iconBoxBg.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, new Vector2(-2f, -2f));
            var firstItem = invList.Count > 0 ? invList[0] : null;
            var firstSprite = firstItem != null && !string.IsNullOrEmpty(firstItem.spritePath) ? LoadSprite(firstItem.spritePath) : null;
            ctrl.inspectorIcon = CreateImage("InspIcon", iconBoxBg.transform, Color.white, raycast: false);
            ctrl.inspectorIcon.sprite = firstSprite;
            ctrl.inspectorIcon.enabled = firstSprite != null;
            ctrl.inspectorIcon.preserveAspect = true;
            SetAnchors(ctrl.inspectorIcon.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, new Vector2(-18f, -18f));

            ctrl.inspectorNameText = CreateText("Name", insp, firstItem != null ? firstItem.name : "Lâmina da Aurora", 24, UIKitPalette.Ivory, TextAlignmentOptions.Left, FontStyles.Bold);
            SetAnchors(ctrl.inspectorNameText.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(114f, -10f), new Vector2(-114f, 32f), new Vector2(0f, 1f));
            ctrl.inspectorMetaText = CreateText("Meta", insp, firstItem != null ? $"{firstItem.category} · {firstItem.rarity}" : "Armas · Sagrado", 16, UIKitPalette.Gold, TextAlignmentOptions.Left);
            SetAnchors(ctrl.inspectorMetaText.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(114f, -46f), new Vector2(-114f, 24f), new Vector2(0f, 1f));
            ctrl.inspectorValueText = CreateText("Value", insp, firstItem != null ? $"Valor: {firstItem.price} Aurum" : "Valor: 680 Aurum", 15, UIKitPalette.Parchment, TextAlignmentOptions.Left);
            SetAnchors(ctrl.inspectorValueText.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(114f, -74f), new Vector2(-114f, 24f), new Vector2(0f, 1f));

            ctrl.inspectorDescText = CreateText("Desc", insp, firstItem != null ? firstItem.description : "", 16, UIKitPalette.Parchment, TextAlignmentOptions.TopLeft);
            SetAnchors(ctrl.inspectorDescText.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -128f), new Vector2(0f, 110f), new Vector2(0.5f, 1f));
            AddHairline(insp, new Vector2(0f, 1f), -250f, 0f);
            ctrl.inspectorStatsText = CreateText("Stats", insp, "", 16, UIKitPalette.Sand, TextAlignmentOptions.TopLeft);
            SetAnchors(ctrl.inspectorStatsText.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -268f), new Vector2(0f, 150f), new Vector2(0.5f, 1f));

            var actRow = CreateRect("Actions", insp, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 52f), new Vector2(0f, 48f), new Vector2(0.5f, 0f));
            var ahlg = actRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            ahlg.spacing = 10f;
            ahlg.childControlWidth = false;
            ahlg.childControlHeight = false;
            ctrl.primaryActionButton = CreateChamferButton("Btn_Equipar", actRow, "Equipar", 168f, 44f, isPrimary: true);
            ctrl.primaryActionLabel = ctrl.primaryActionButton.GetComponentInChildren<TextMeshProUGUI>();
            var eqFx = ctrl.primaryActionButton.GetComponent<UIKitButtonFX>();
            if (eqFx != null) eqFx.clickSound = UIKitSoundId.Equip;
            ctrl.detailsButton = CreateChamferButton("Btn_Detalhes", actRow, "Detalhes [Y]", 168f, 44f);
            ctrl.discardButton = CreateChamferButton("Btn_Descartar", actRow, "Descartar [X]", 176f, 44f, isDanger: true);

            ctrl.feedbackText = CreateText("Feedback", insp, "", 15, UIKitPalette.Champagne, TextAlignmentOptions.Left);
            SetAnchors(ctrl.feedbackText.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 10f), new Vector2(0f, 32f), new Vector2(0.5f, 0f));
        }

        /* ── 07. EQUIPAMENTO ────────────────────────────────────────────────── */
        private static void BuildEquipment(RectTransform root)
        {
            var ctrl = root.gameObject.AddComponent<UIKitEquipmentController>();
            AddBackdrop(root, withVeins: false, withLeftGradient: false);

            var shieldSprite = LoadSprite(ArtDir + "/Icons/icon_shield_aegis.png");
            var weaponSprite = LoadSprite(ArtDir + "/Icons/icon_sword_aurora.png");

            var card = CreateSurfacePanel("EquipmentCard", root, new Vector2(1580f, 820f));
            ctrl.hpHeaderText = CreateText("HpHeader", card, "KIM · 78/100 PV", 16, UIKitPalette.Champagne, TextAlignmentOptions.Right, FontStyles.Bold);
            SetAnchors(ctrl.hpHeaderText.rectTransform, new Vector2(0.5f, 1f), new Vector2(1f, 1f), new Vector2(-36f, -24f), new Vector2(0f, 34f), new Vector2(1f, 1f));

            var leftArea = CreateRect("LeftArea", card, new Vector2(0f, 0f), new Vector2(0.62f, 1f), new Vector2(36f, 40f), new Vector2(-48f, -120f), new Vector2(0f, 0f));

            var diagram = CreateImage("GuardianDiagram", leftArea, Color.white, raycast: false);
            diagram.sprite = LoadSprite(ArtDir + "/Ornaments/equip_guardian_diagram.png");
            diagram.preserveAspect = true;
            SetAnchors(diagram.rectTransform, new Vector2(0.5f, 0.64f), new Vector2(0.5f, 0.64f), Vector2.zero, new Vector2(250f, 290f));
            var guardianLbl = CreateText("GuardianLabel", leftArea, "KIM · GUARDIÃ", 14, UIKitPalette.Sand, TextAlignmentOptions.Center, FontStyles.Bold);
            guardianLbl.characterSpacing = 3f;
            SetAnchors(guardianLbl.rectTransform, new Vector2(0.5f, 0.64f), new Vector2(0.5f, 0.64f), new Vector2(0f, -168f), new Vector2(280f, 24f));

            ctrl.shieldSlotButton = CreateEquipSlot("Slot_Shield", leftArea, new Vector2(-270f, 98f),   "ESCUDO ANCESTRAL", shieldSprite, out ctrl.shieldBorder, out ctrl.shieldIcon, out _);
            ctrl.weaponSlotButton = CreateEquipSlot("Slot_Weapon", leftArea, new Vector2(270f, 98f),    "ARMA PRINCIPAL",   weaponSprite, out ctrl.weaponBorder, out ctrl.weaponIcon, out _);
            ctrl.bagSlotButton    = CreateEquipSlot("Slot_Bag",    leftArea, new Vector2(0f, -162f),    "SACOLA",           LoadSprite(ArtDir + "/Equipment/icon_bag_pouch.jpg"), out ctrl.bagBorder, out _, out ctrl.bagCountText);
            if (ctrl.bagCountText != null) ctrl.bagCountText.text = "2";

            var statsRow = CreateRect("StatsRow", leftArea, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 10f), new Vector2(0f, 92f), new Vector2(0.5f, 0f));
            var stgl = statsRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            stgl.spacing = 12f;
            stgl.childControlWidth = true;
            stgl.childControlHeight = true;
            stgl.childForceExpandWidth = true;
            stgl.childForceExpandHeight = true;
            ctrl.attackValueText  = CreateMetricCard("Stat_Atk",   statsRow, "Ataque",   "48",    UIKitPalette.Ivory);
            ctrl.blockValueText   = CreateMetricCard("Stat_Block", statsRow, "Bloqueio", "62",    UIKitPalette.Ivory);
            ctrl.healthValueText  = CreateMetricCard("Stat_Hp",    statsRow, "Saúde",    "78 PV", UIKitPalette.Ivory);
            ctrl.agilityValueText = CreateMetricCard("Stat_Agil",  statsRow, "Agil.",    "118%",  UIKitPalette.Champagne);

            var insp = CreateRect("Inspector", card, new Vector2(0.62f, 0f), new Vector2(1f, 1f), new Vector2(24f, 40f), new Vector2(-60f, -120f), new Vector2(0f, 0f));
            var vLine = CreateImage("VLine", insp, UIKitPalette.HairlineBronze, raycast: false);
            SetAnchors(vLine.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(-20f, 0f), new Vector2(1f, 0f), new Vector2(0f, 0.5f));

            ctrl.inspectorTitleText = CreateText("InspTitle", insp, "ENCAIXE: ARMA PRINCIPAL", 15, UIKitPalette.Gold, TextAlignmentOptions.Left, FontStyles.Bold);
            SetAnchors(ctrl.inspectorTitleText.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -8f), new Vector2(0f, 26f), new Vector2(0.5f, 1f));

            var iconBox = CreateImage("IconBox", insp, UIKitPalette.Void, raycast: false);
            SetAnchors(iconBox.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, -48f), new Vector2(82f, 82f), new Vector2(0f, 1f));
            ctrl.inspectorIcon = CreateImage("Icon", iconBox.transform, Color.white, raycast: false);
            ctrl.inspectorIcon.sprite = weaponSprite;
            ctrl.inspectorIcon.enabled = weaponSprite != null;
            ctrl.inspectorIcon.preserveAspect = true;
            SetAnchors(ctrl.inspectorIcon.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, new Vector2(-14f, -14f));

            ctrl.inspectorNameText = CreateText("Name", insp, "Lâmina da Aurora", 22, UIKitPalette.Ivory, TextAlignmentOptions.Left, FontStyles.Bold);
            SetAnchors(ctrl.inspectorNameText.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(98f, -52f), new Vector2(-98f, 30f), new Vector2(0f, 1f));
            ctrl.inspectorMetaText = CreateText("Meta", insp, "Sagrado", 15, UIKitPalette.Gold, TextAlignmentOptions.Left);
            SetAnchors(ctrl.inspectorMetaText.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(98f, -86f), new Vector2(-98f, 24f), new Vector2(0f, 1f));
            ctrl.inspectorDescText = CreateText("Desc", insp, "Espada cerimonial forjada em liga de marfim temperado com canais de bronze que amplificam o impacto cinético.", 15, UIKitPalette.Parchment, TextAlignmentOptions.TopLeft);
            SetAnchors(ctrl.inspectorDescText.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -144f), new Vector2(0f, 92f), new Vector2(0.5f, 1f));

            ctrl.quickSwapButton = CreateChamferButton("Btn_QuickSwap", insp, "Troca Rápida [X]", 224f, 42f, isPrimary: true);
            SetAnchors((RectTransform)ctrl.quickSwapButton.transform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, -244f), new Vector2(224f, 42f), new Vector2(0f, 1f));
            var qFx = ctrl.quickSwapButton.GetComponent<UIKitButtonFX>();
            if (qFx != null) qFx.clickSound = UIKitSoundId.Equip;

            ctrl.primaryActionButton = CreateChamferButton("Btn_BagAction", insp, "Abrir Carta", 244f, 42f, isPrimary: true);
            SetAnchors((RectTransform)ctrl.primaryActionButton.transform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, -244f), new Vector2(244f, 42f), new Vector2(0f, 1f));
            ctrl.primaryActionLabel = ctrl.primaryActionButton.GetComponentInChildren<TextMeshProUGUI>();
            ctrl.primaryActionButton.gameObject.SetActive(false);

            AddHairline(insp, new Vector2(0f, 1f), -306f, 0f);

            // Grelha 4×2 da Sacola (espelhando o GameView)
            var bagGrid = CreateRect("BagGrid", insp, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -326f), new Vector2(0f, 224f), new Vector2(0.5f, 1f));
            var bglg = bagGrid.gameObject.AddComponent<GridLayoutGroup>();
            bglg.cellSize = new Vector2(114f, 102f);
            bglg.spacing = new Vector2(10f, 10f);
            bglg.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            bglg.constraintCount = 4;
            ctrl.bagGridContainer = bagGrid.gameObject;
            bagGrid.gameObject.SetActive(false);

            for (int i = 0; i < 8; i++)
            {
                var sb = CreateImage($"BagSlot_{i}", bagGrid, UIKitPalette.HairlineBronze, raycast: true);
                var sbg = CreateImage("Bg", sb.transform, UIKitPalette.Basalt, raycast: false);
                SetAnchors(sbg.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, new Vector2(-2f, -2f));
                var bBtn = sb.gameObject.AddComponent<Button>();
                bBtn.targetGraphic = sb;
                var bFx = sb.gameObject.AddComponent<UIKitButtonFX>();
                bFx.targetBackground = sbg;
                bFx.targetBorder = sb;
                bFx.clickSound = UIKitSoundId.Select;
                bFx.SetActiveColors(UIKitPalette.Umbra, UIKitPalette.ChampagneBright, UIKitPalette.Ivory);

                var bIc = CreateImage("Icon", sbg.transform, Color.white, raycast: false);
                bIc.preserveAspect = true;
                SetAnchors(bIc.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, new Vector2(-20f, -20f));
                var bQty = CreateText("Qty", sbg.transform, "", 14, UIKitPalette.Champagne, TextAlignmentOptions.Right, FontStyles.Bold);
                SetAnchors(bQty.rectTransform, new Vector2(0.5f, 0f), new Vector2(1f, 0f), new Vector2(-6f, 4f), new Vector2(0f, 20f), new Vector2(1f, 0f));

                ctrl.bagGridButtons.Add(bBtn);
                ctrl.bagGridIcons.Add(bIc);
                ctrl.bagGridQtyTexts.Add(bQty);
            }

            // Lista de alternativas para Armas/Escudos
            var altList = CreateRect("AltList", insp, new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(0f, 46f), new Vector2(0f, -370f), new Vector2(0.5f, 0f));
            var avlg = altList.gameObject.AddComponent<VerticalLayoutGroup>();
            avlg.spacing = 10f;
            avlg.childControlWidth = true;
            avlg.childControlHeight = true;
            avlg.childForceExpandWidth = true;
            avlg.childForceExpandHeight = false;

            var altSprites = new[]
            {
                LoadSprite(ArtDir + "/Icons/icon_sword_solstice.png"),
                LoadSprite(ArtDir + "/Icons/icon_dagger_obsidian.png")
            };
            string[] altTitles = { "Espada do Solstício", "Punhal de Basalto" };
            string[] altSub = { "Corte Físico: 56", "Corte Físico: 29" };

            for (int i = 0; i < 4; i++)
            {
                var row = CreateOutlineButton($"Alt_{i}", altList, "", 480f, 62f);
                var oldLbl = row.GetComponentInChildren<TextMeshProUGUI>();
                if (oldLbl != null) Object.DestroyImmediate(oldLbl.gameObject);
                var ic = CreateImage("Icon", row.transform, Color.white, raycast: false);
                ic.preserveAspect = true;
                ic.sprite = i < altSprites.Length ? altSprites[i] : null;
                ic.enabled = ic.sprite != null;
                SetAnchors(ic.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(14f, 0f), new Vector2(36f, 36f), new Vector2(0f, 0.5f));
                var nm = CreateText("Name", row.transform, i < altTitles.Length ? altTitles[i] : "", 16, UIKitPalette.Ivory, TextAlignmentOptions.Left, FontStyles.Bold);
                SetAnchors(nm.rectTransform, new Vector2(0f, 0.5f), new Vector2(1f, 1f), new Vector2(62f, -2f), new Vector2(-74f, -4f), new Vector2(0f, 0.5f));
                var mt = CreateText("Meta", row.transform, i < altSub.Length ? altSub[i] : "", 13, UIKitPalette.Sand, TextAlignmentOptions.Left);
                SetAnchors(mt.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0.5f), new Vector2(62f, 2f), new Vector2(-74f, -4f), new Vector2(0f, 0.5f));
                var rFx = row.GetComponent<UIKitButtonFX>();
                if (rFx != null)
                {
                    rFx.targetLabel = nm;
                    rFx.extraLabels = new Graphic[] { mt };
                }
                row.gameObject.SetActive(i < 2);

                ctrl.altButtons.Add(row);
                ctrl.altIcons.Add(ic);
                ctrl.altNames.Add(nm);
                ctrl.altMetas.Add(mt);
            }

            ctrl.noticeText = CreateText("Notice", insp, "", 14, UIKitPalette.Champagne, TextAlignmentOptions.Left);
            SetAnchors(ctrl.noticeText.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 8f), new Vector2(0f, 32f), new Vector2(0.5f, 0f));

            // Modal da Carta
            ctrl.letterModal = CreateModalBackdrop("LetterModal", root, new Vector2(620f, 820f), out RectTransform letterCard);
            ctrl.letterFullImage = CreateImage("LetterImage", letterCard, Color.white, raycast: true);
            ctrl.letterFullImage.sprite = LoadSprite(ArtDir + "/Equipment/letter_for_kim.jpg");
            ctrl.letterFullImage.preserveAspect = true;
            SetAnchors(ctrl.letterFullImage.rectTransform, Vector2.zero, Vector2.one, new Vector2(0f, 24f), new Vector2(-48f, -110f));
            ctrl.letterZoomButton = ctrl.letterFullImage.gameObject.AddComponent<Button>();
            ctrl.letterZoomButton.targetGraphic = ctrl.letterFullImage;
            ctrl.letterCloseButton = CreateChamferButton("Btn_FecharCarta", letterCard, "Fechar Carta [B]", 220f, 44f);
            SetAnchors((RectTransform)ctrl.letterCloseButton.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 18f), new Vector2(220f, 44f), new Vector2(0.5f, 0f));
        }

        /* ── 08. LOJA · RELICÁRIO DO NÔMADE ─────────────────────────────────── */
        private static void BuildShop(RectTransform root)
        {
            var ctrl = root.gameObject.AddComponent<UIKitShopController>();
            AddBackdrop(root, withVeins: false, withLeftGradient: false);

            var card = CreateSurfacePanel("ShopCard", root, new Vector2(1580f, 820f));
            ctrl.balanceHeaderText = CreateText("AurumHeader", card, "1450 AURUM", 18, UIKitPalette.Ivory, TextAlignmentOptions.Right, FontStyles.Bold);
            SetAnchors(ctrl.balanceHeaderText.rectTransform, new Vector2(0.6f, 1f), new Vector2(1f, 1f), new Vector2(-36f, -24f), new Vector2(0f, 34f), new Vector2(1f, 1f));

            var merch = CreateText("Merchant", card, "Comerciante das Ruínas de Solis", 18, UIKitPalette.Ivory, TextAlignmentOptions.Left);
            SetAnchors(merch.rectTransform, new Vector2(0f, 1f), new Vector2(0.4f, 1f), new Vector2(36f, -86f), new Vector2(0f, 32f), new Vector2(0f, 1f));
            ctrl.buyTabButton  = CreateOutlineButton("Tab_Comprar", card, "Comprar", 142f, 36f);
            SetAnchors((RectTransform)ctrl.buyTabButton.transform,  new Vector2(0.58f, 1f), new Vector2(0.58f, 1f), new Vector2(-154f, -84f), new Vector2(142f, 36f), new Vector2(1f, 1f));
            ctrl.sellTabButton = CreateOutlineButton("Tab_Vender",  card, "Vender",  142f, 36f);
            SetAnchors((RectTransform)ctrl.sellTabButton.transform, new Vector2(0.58f, 1f), new Vector2(0.58f, 1f), new Vector2(0f, -84f),    new Vector2(142f, 36f), new Vector2(1f, 1f));
            var buyFx = ctrl.buyTabButton.GetComponent<UIKitButtonFX>();
            if (buyFx != null) { buyFx.clickSound = UIKitSoundId.TabSwitch; buyFx.SetActiveColors(UIKitPalette.ChampagneStam, UIKitPalette.ChampagneBright, UIKitPalette.Obsidian); }
            var sellFx = ctrl.sellTabButton.GetComponent<UIKitButtonFX>();
            if (sellFx != null) { sellFx.clickSound = UIKitSoundId.TabSwitch; sellFx.SetActiveColors(UIKitPalette.ChampagneStam, UIKitPalette.ChampagneBright, UIKitPalette.Obsidian); }

            var rowsWrap = CreateRect("CatalogRows", card, new Vector2(0f, 0f), new Vector2(0.58f, 1f), new Vector2(36f, 34f), new Vector2(-36f, -166f), new Vector2(0f, 0f));
            var rvlg = rowsWrap.gameObject.AddComponent<VerticalLayoutGroup>();
            rvlg.spacing = 8f;
            rvlg.childControlWidth = true;
            rvlg.childControlHeight = true;
            rvlg.childForceExpandWidth = true;
            rvlg.childForceExpandHeight = false;

            for (int i = 0; i < 8; i++)
            {
                var rowBorder = CreateImage($"ShopRow_{i}", rowsWrap, UIKitPalette.HairlineBronze, raycast: true);
                AddLayoutEl(rowBorder.gameObject, 70f);
                var rowBg = CreateImage("Bg", rowBorder.transform, UIKitPalette.Basalt, raycast: false);
                SetAnchors(rowBg.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, new Vector2(-2f, -2f));
                var btn = rowBorder.gameObject.AddComponent<Button>();
                btn.targetGraphic = rowBorder;
                var fx = rowBorder.gameObject.AddComponent<UIKitButtonFX>();
                fx.targetBackground = rowBg;
                fx.targetBorder = rowBorder;
                fx.animateScale = false;
                fx.clickSound = UIKitSoundId.Select;
                fx.SetActiveColors(UIKitPalette.ChampagneStam, UIKitPalette.ChampagneBright, UIKitPalette.Obsidian);

                var ic = CreateImage("Icon", rowBg.transform, Color.white, raycast: false);
                ic.preserveAspect = true;
                SetAnchors(ic.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(16f, 0f), new Vector2(40f, 40f), new Vector2(0f, 0.5f));
                var tt = CreateText("Title", rowBg.transform, "", 17, UIKitPalette.Ivory, TextAlignmentOptions.Left, FontStyles.Bold);
                tt.rectTransform.anchorMin = new Vector2(0f, 0.5f);
                tt.rectTransform.anchorMax = new Vector2(0.75f, 1f);
                tt.rectTransform.pivot = new Vector2(0f, 0.5f);
                tt.rectTransform.offsetMin = new Vector2(70f, 2f);
                tt.rectTransform.offsetMax = new Vector2(-8f, -4f);
                var mt = CreateText("Meta", rowBg.transform, "", 13, UIKitPalette.Sand, TextAlignmentOptions.Left);
                mt.rectTransform.anchorMin = new Vector2(0f, 0f);
                mt.rectTransform.anchorMax = new Vector2(0.75f, 0.5f);
                mt.rectTransform.pivot = new Vector2(0f, 0.5f);
                mt.rectTransform.offsetMin = new Vector2(70f, 4f);
                mt.rectTransform.offsetMax = new Vector2(-8f, -2f);
                var pr = CreateText("Price", rowBg.transform, "", 20, UIKitPalette.Champagne, TextAlignmentOptions.Right, FontStyles.Bold);
                pr.rectTransform.anchorMin = new Vector2(0.76f, 0f);
                pr.rectTransform.anchorMax = new Vector2(1f, 1f);
                pr.rectTransform.pivot = new Vector2(1f, 0.5f);
                pr.rectTransform.offsetMin = new Vector2(0f, 0f);
                pr.rectTransform.offsetMax = new Vector2(-24f, 0f);
                fx.targetLabel = tt;
                fx.extraLabels = new Graphic[] { mt, pr };

                ctrl.rowButtons.Add(btn);
                ctrl.rowBorders.Add(rowBorder);
                ctrl.rowIcons.Add(ic);
                ctrl.rowTitleTexts.Add(tt);
                ctrl.rowMetaTexts.Add(mt);
                ctrl.rowPriceTexts.Add(pr);
            }

            var insp = CreateRect("ShopInspector", card, new Vector2(0.58f, 0f), new Vector2(1f, 1f), new Vector2(30f, 34f), new Vector2(-66f, -124f), new Vector2(0f, 0f));
            var vLine = CreateImage("VLine", insp, UIKitPalette.HairlineBronze, raycast: false);
            SetAnchors(vLine.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(-18f, 0f), new Vector2(1f, 0f), new Vector2(0f, 0.5f));

            var shopWeaponsSprite = LoadSprite(ArtDir + "/Icons/icon_sword_aurora.png");
            var iconBox = CreateImage("IconBox", insp, UIKitPalette.Void, raycast: false);
            SetAnchors(iconBox.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, -16f), new Vector2(90f, 90f), new Vector2(0f, 1f));
            ctrl.inspectorIcon = CreateImage("Icon", iconBox.transform, Color.white, raycast: false);
            ctrl.inspectorIcon.sprite = shopWeaponsSprite;
            ctrl.inspectorIcon.enabled = shopWeaponsSprite != null;
            ctrl.inspectorIcon.preserveAspect = true;
            SetAnchors(ctrl.inspectorIcon.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, new Vector2(-16f, -16f));

            ctrl.inspectorNameText = CreateText("Name", insp, "Lâmina da Aurora", 24, UIKitPalette.Ivory, TextAlignmentOptions.Left, FontStyles.Bold);
            SetAnchors(ctrl.inspectorNameText.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(108f, -24f), new Vector2(-108f, 34f), new Vector2(0f, 1f));
            ctrl.inspectorMetaText = CreateText("Meta", insp, "Armas · Sagrado", 16, UIKitPalette.Gold, TextAlignmentOptions.Left);
            SetAnchors(ctrl.inspectorMetaText.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(108f, -62f), new Vector2(-108f, 26f), new Vector2(0f, 1f));
            ctrl.inspectorDescText = CreateText("Desc", insp, "", 16, UIKitPalette.Parchment, TextAlignmentOptions.TopLeft);
            SetAnchors(ctrl.inspectorDescText.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -130f), new Vector2(0f, 120f), new Vector2(0.5f, 1f));

            AddHairline(insp, new Vector2(0f, 1f), -268f, 0f);
            var balLbl = CreateText("BalanceAfterLbl", insp, "Saldo após operação", 16, UIKitPalette.Sand, TextAlignmentOptions.Left);
            SetAnchors(balLbl.rectTransform, new Vector2(0f, 1f), new Vector2(0.6f, 1f), new Vector2(0f, -288f), new Vector2(0f, 30f), new Vector2(0f, 1f));
            ctrl.balanceAfterText = CreateText("BalanceAfterVal", insp, "770 Aurum", 18, UIKitPalette.Champagne, TextAlignmentOptions.Right, FontStyles.Bold);
            SetAnchors(ctrl.balanceAfterText.rectTransform, new Vector2(0.55f, 1f), new Vector2(1f, 1f), new Vector2(0f, -288f), new Vector2(0f, 30f), new Vector2(1f, 1f));

            ctrl.transactButton = CreateChamferButton("Btn_Transact", insp, "Comprar (680 Aurum)", 420f, 52f, isPrimary: true);
            SetAnchors((RectTransform)ctrl.transactButton.transform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -342f), new Vector2(0f, 52f), new Vector2(0.5f, 1f));
            var trFx = ctrl.transactButton.GetComponent<UIKitButtonFX>();
            if (trFx != null) trFx.playSounds = false; // Áudio vem de Session.TryBuyItem / TrySellItem
            ctrl.transactButtonLabel = ctrl.transactButton.GetComponentInChildren<TextMeshProUGUI>();

            ctrl.noticeText = CreateText("Notice", insp, "", 15, UIKitPalette.Champagne, TextAlignmentOptions.TopLeft);
            SetAnchors(ctrl.noticeText.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -412f), new Vector2(0f, 64f), new Vector2(0.5f, 1f));
        }

        /* ── UI FACTORY HELPERS ─────────────────────────────────────────────── */
        private static void AddBackdrop(RectTransform root, bool withVeins, bool withLeftGradient)
        {
            var bg = CreateImage("Backdrop_Ruins", root, Color.white, raycast: false);
            bg.sprite = LoadSprite(ArtDir + "/Backgrounds/desolate_solar_ruins_bg.png");
            SetAnchors(bg.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            if (withLeftGradient && _backdropGradSprite != null)
            {
                var grad = CreateImage("Backdrop_Gradient", root, Color.white, raycast: false);
                grad.sprite = _backdropGradSprite;
                SetAnchors(grad.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            }
            else
            {
                var tint = CreateImage("Backdrop_Tint", root, new Color(0.043f, 0.035f, 0.027f, 0.56f), raycast: false);
                SetAnchors(tint.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            }

            if (withVeins)
            {
                var veins = CreateImage("Backdrop_Veins", root, new Color(1f, 1f, 1f, 0.055f), raycast: false);
                veins.sprite = LoadSprite(ArtDir + "/Veins/veins_kingdom_tile.png");
                veins.type = Image.Type.Tiled;
                SetAnchors(veins.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            }
        }

        private static UIKitWindowTransition CreateWindowGroup(string name, Transform parent, bool startOpen, bool playAudio)
        {
            var rt = CreateRect(name, parent, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            rt.gameObject.AddComponent<CanvasGroup>();
            var wt = rt.gameObject.AddComponent<UIKitWindowTransition>();
            wt.startOpen = startOpen;
            wt.playAudio = playAudio;
            return wt;
        }

        private static RectTransform CreateSurfacePanel(string name, Transform parent, Vector2 size)
        {
            var panel = CreateRect(name, parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, size);
            var fill = CreateImage("Surface", panel, new Color(0.078f, 0.067f, 0.055f, 0.96f), raycast: false);
            SetAnchors(fill.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            return panel;
        }

        private static TextMeshProUGUI CreatePanelHeaderTab(Transform card, string text, float width)
        {
            var tabGo = CreateRect("HeaderTab", card, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(28f, -14f), new Vector2(width, 40f), new Vector2(0f, 1f));
            if (_tabFillSprite != null && _tabBorderSprite != null)
            {
                var tFill = CreateImage("TabFill", tabGo, UIKitPalette.Umbra, raycast: false);
                tFill.sprite = _tabFillSprite;
                tFill.type = Image.Type.Sliced;
                SetAnchors(tFill.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

                var tBorder = CreateImage("TabBorder", tabGo, UIKitPalette.HairlineGold, raycast: false);
                tBorder.sprite = _tabBorderSprite;
                tBorder.type = Image.Type.Sliced;
                SetAnchors(tBorder.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            }
            var lbl = CreateText("TabLabel", tabGo, text, 17, UIKitPalette.Champagne, TextAlignmentOptions.Left, FontStyles.Bold);
            lbl.characterSpacing = 2.5f;
            SetAnchors(lbl.rectTransform, Vector2.zero, Vector2.one, new Vector2(18f, 0f), new Vector2(-36f, 0f));
            return lbl;
        }

        private static UIKitWindowTransition CreateModalBackdrop(string name, Transform parent, Vector2 cardSize, out RectTransform cardRt)
        {
            var bd = CreateImage(name, parent, UIKitPalette.ModalBackdrop, raycast: true);
            SetAnchors(bd.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            bd.gameObject.AddComponent<CanvasGroup>();
            var wt = bd.gameObject.AddComponent<UIKitWindowTransition>();
            wt.startOpen = false;
            wt.playAudio = true;
            cardRt = CreateSurfacePanel("ModalCard", bd.transform, cardSize);
            return wt;
        }

        private static void AddHairline(Transform parent, Vector2 anchorY, float yOffset, float sidePad)
        {
            var line = CreateImage("Hairline", parent, UIKitPalette.HairlineBronze, raycast: false);
            SetAnchors(line.rectTransform, new Vector2(0f, anchorY.y), new Vector2(1f, anchorY.y), new Vector2(0f, yOffset), new Vector2(-sidePad * 2f, 1f), new Vector2(0.5f, 0.5f));
        }

        private static void CreatePromptFooter(Transform parent, (string key, string label)[] prompts)
        {
            var row = CreateRect("PromptBar", parent, new Vector2(0f, 0f), new Vector2(0.6f, 0f), new Vector2(40f, 24f), new Vector2(0f, 38f), new Vector2(0f, 0f));
            var hlg = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 18f;
            hlg.childAlignment = TextAnchor.MiddleLeft;
            hlg.childControlWidth = false;
            hlg.childControlHeight = false;

            for (int i = 0; i < prompts.Length; i++)
            {
                var item = CreateRect($"Prompt_{prompts[i].key}", row, Vector2.zero, Vector2.one, Vector2.zero, new Vector2(130f, 32f));
                AddLayoutEl(item.gameObject, 32f, 130f);

                var badge = CreateImage("Badge", item, UIKitPalette.ChampagneStam, raycast: false);
                if (_circleBadgeSprite != null) badge.sprite = _circleBadgeSprite;
                float bw = prompts[i].key.Length > 2 ? 52f : 26f;
                SetAnchors(badge.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(bw * 0.5f, 0f), new Vector2(bw, 26f));

                var kt = CreateText("Key", badge.transform, prompts[i].key, 11, UIKitPalette.Obsidian, TextAlignmentOptions.Center, FontStyles.Bold);
                SetAnchors(kt.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

                var lt = CreateText("Label", item, prompts[i].label, 14, UIKitPalette.Sand, TextAlignmentOptions.Left);
                SetAnchors(lt.rectTransform, new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), new Vector2(bw + 8f, 0f), new Vector2(-(bw + 8f), 26f), new Vector2(0f, 0.5f));
            }
        }

        private static void CreateStepperRow(string name, Transform parent, string label, string defaultValue,
            out Button prevBtn, out Button nextBtn, out TextMeshProUGUI valueText)
        {
            var row = CreateRect(name, parent, new Vector2(0f, 1f), new Vector2(1f, 1f), Vector2.zero, new Vector2(0f, 48f));
            AddLayoutEl(row.gameObject, 48f, 760f, 1f);

            var lbl = CreateText("Label", row, label, 17, UIKitPalette.Parchment, TextAlignmentOptions.Left);
            SetAnchors(lbl.rectTransform, new Vector2(0f, 0f), new Vector2(0.46f, 1f), Vector2.zero, Vector2.zero);

            prevBtn = CreateOutlineButton("Prev", row, "‹", 42f, 38f);
            SetAnchors((RectTransform)prevBtn.transform, new Vector2(0.50f, 0.5f), new Vector2(0.50f, 0.5f), Vector2.zero, new Vector2(42f, 38f));

            valueText = CreateText("Value", row, defaultValue, 15, UIKitPalette.Champagne, TextAlignmentOptions.Center, FontStyles.Bold);
            SetAnchors(valueText.rectTransform, new Vector2(0.54f, 0f), new Vector2(0.92f, 1f), Vector2.zero, Vector2.zero);

            nextBtn = CreateOutlineButton("Next", row, "›", 42f, 38f);
            SetAnchors((RectTransform)nextBtn.transform, new Vector2(0.96f, 0.5f), new Vector2(0.96f, 0.5f), Vector2.zero, new Vector2(42f, 38f));
        }

        private static Button CreateMenuButton(string name, Transform parent, string label, bool isDanger, UIKitSoundId clickSound)
        {
            var btn = CreateChamferButton(name, parent, label, 420f, 56f, isDanger: isDanger);
            var fx = btn.GetComponent<UIKitButtonFX>();
            if (fx != null) fx.clickSound = clickSound;
            var txt = btn.GetComponentInChildren<TextMeshProUGUI>();
            if (txt != null)
            {
                txt.alignment = TextAlignmentOptions.Center;
                txt.fontSize = 20f;
                txt.margin = Vector4.zero;
            }
            return btn;
        }

        private static Button CreatePauseMenuButton(string name, Transform parent, string label, bool isDanger, UIKitSoundId clickSound)
        {
            var btn = CreateChamferButton(name, parent, label, 336f, 60f, isDanger: isDanger, slicePpuMultiplier: 1.4f);
            var fx = btn.GetComponent<UIKitButtonFX>();
            if (fx != null)
            {
                fx.clickSound = clickSound;
                fx.SetColors(
                    UIKitPalette.Basalt,
                    isDanger ? UIKitPalette.Ruby : UIKitPalette.ChampagneStam,
                    UIKitPalette.HairlineGold,
                    isDanger ? UIKitPalette.RubyHighlight : UIKitPalette.ChampagneBright,
                    UIKitPalette.Ivory,
                    isDanger ? UIKitPalette.Ivory : UIKitPalette.Obsidian
                );
            }
            var txt = btn.GetComponentInChildren<TextMeshProUGUI>();
            if (txt != null)
            {
                txt.alignment = TextAlignmentOptions.Center;
                txt.fontStyle = FontStyles.Normal;
                txt.fontSize = 18f;
                txt.characterSpacing = 3.0f;
                txt.margin = Vector4.zero;
            }
            return btn;
        }

        private static Button CreateChamferButton(string name, Transform parent, string label, float width, float height, bool isPrimary = false, bool isDanger = false, float slicePpuMultiplier = 1f)
        {
            if (_chamferFillSprite == null || _chamferBorderSprite == null)
                return CreateOutlineButton(name, parent, label, width, height, isPrimary, isDanger);

            Color borderNorm  = isPrimary ? UIKitPalette.Gold : UIKitPalette.HairlineGold;
            Color borderHover = isDanger ? UIKitPalette.RubyHighlight : UIKitPalette.ChampagneBright;
            Color bgNorm      = isPrimary ? new Color(0.145f, 0.114f, 0.075f, 0.96f) : new Color(0.078f, 0.067f, 0.055f, 0.94f);
            Color bgHover     = isDanger ? UIKitPalette.Ruby : UIKitPalette.ChampagneStam;
            Color txtNorm     = isPrimary ? UIKitPalette.ChampagneBright : UIKitPalette.Ivory;
            Color txtHover    = isDanger ? UIKitPalette.Ivory : UIKitPalette.Obsidian;

            var hitRt = CreateRect(name, parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(width, height));
            AddLayoutEl(hitRt.gameObject, height, width);

            var bgImg = CreateImage("Bg", hitRt, bgNorm, raycast: true);
            bgImg.sprite = _chamferFillSprite;
            bgImg.type = Image.Type.Sliced;
            bgImg.pixelsPerUnitMultiplier = slicePpuMultiplier;
            SetAnchors(bgImg.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            var borderImg = CreateImage("Border", hitRt, borderNorm, raycast: false);
            borderImg.sprite = _chamferBorderSprite;
            borderImg.type = Image.Type.Sliced;
            borderImg.pixelsPerUnitMultiplier = slicePpuMultiplier;
            SetAnchors(borderImg.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            var btn = hitRt.gameObject.AddComponent<Button>();
            btn.targetGraphic = bgImg;

            var tmp = CreateText("Label", hitRt, label, 16, txtNorm, TextAlignmentOptions.Center, FontStyles.Bold);
            SetAnchors(tmp.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            var fx = hitRt.gameObject.AddComponent<UIKitButtonFX>();
            fx.targetBackground = bgImg;
            fx.targetBorder = borderImg;
            fx.targetLabel = tmp;
            fx.SetColors(bgNorm, bgHover, borderNorm, borderHover, txtNorm, txtHover);
            fx.clickSound = isDanger ? UIKitSoundId.Exit : (isPrimary ? UIKitSoundId.Enter : UIKitSoundId.Click);
            return btn;
        }

        private static Button CreateOutlineButton(string name, Transform parent, string label, float width, float height, bool isPrimary = false, bool isDanger = false)
        {
            Color borderNorm  = isDanger ? UIKitPalette.Danger : (isPrimary ? UIKitPalette.Gold : UIKitPalette.HairlineBronze);
            Color borderHover = isDanger ? UIKitPalette.RubyHighlight : UIKitPalette.ChampagneWarm;
            Color bgNorm      = isPrimary ? new Color(0.145f, 0.114f, 0.075f, 0.96f) : UIKitPalette.Basalt;
            Color bgHover     = isDanger ? UIKitPalette.Ruby : UIKitPalette.ChampagneStam;
            Color txtNorm     = isDanger ? UIKitPalette.RubyHighlight : (isPrimary ? UIKitPalette.ChampagneBright : UIKitPalette.Ivory);
            Color txtHover    = isDanger ? UIKitPalette.Ivory : UIKitPalette.Obsidian;

            var borderImg = CreateImage(name, parent, borderNorm, raycast: true);
            SetAnchors(borderImg.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(width, height));
            AddLayoutEl(borderImg.gameObject, height, width);

            var bgImg = CreateImage("Bg", borderImg.transform, bgNorm, raycast: false);
            SetAnchors(bgImg.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, new Vector2(-2f, -2f));

            var btn = borderImg.gameObject.AddComponent<Button>();
            btn.targetGraphic = borderImg;

            var tmp = CreateText("Label", bgImg.transform, label, 16, txtNorm, TextAlignmentOptions.Center, FontStyles.Bold);
            SetAnchors(tmp.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            var fx = borderImg.gameObject.AddComponent<UIKitButtonFX>();
            fx.targetBackground = bgImg;
            fx.targetBorder = borderImg;
            fx.targetLabel = tmp;
            fx.SetColors(bgNorm, bgHover, borderNorm, borderHover, txtNorm, txtHover);
            fx.clickSound = isDanger ? UIKitSoundId.Exit : (isPrimary ? UIKitSoundId.Enter : UIKitSoundId.Click);
            return btn;
        }

        private static Button CreateEquipSlot(string name, Transform parent, Vector2 pos, string caption, Sprite initialIcon, out Image border, out Image icon, out TextMeshProUGUI badgeText)
        {
            var wrap = CreateRect(name, parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, new Vector2(120f, 134f));
            border = CreateImage("Border", wrap, UIKitPalette.Gold, raycast: true);
            SetAnchors(border.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(96f, 96f), new Vector2(0.5f, 1f));
            var bg = CreateImage("Bg", border.transform, UIKitPalette.Basalt, raycast: false);
            SetAnchors(bg.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, new Vector2(-2f, -2f));

            var btn = border.gameObject.AddComponent<Button>();
            btn.targetGraphic = border;
            var fx = border.gameObject.AddComponent<UIKitButtonFX>();
            fx.targetBackground = bg;
            fx.targetBorder = border;
            fx.clickSound = name == "Slot_Bag" ? UIKitSoundId.Enter : UIKitSoundId.Select;
            fx.SetActiveColors(UIKitPalette.Umbra, UIKitPalette.ChampagneBright, UIKitPalette.Ivory);

            icon = CreateImage("Icon", bg.transform, Color.white, raycast: false);
            icon.sprite = initialIcon;
            icon.enabled = initialIcon != null;
            icon.preserveAspect = true;
            SetAnchors(icon.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, new Vector2(-18f, -18f));

            badgeText = CreateText("Badge", bg.transform, "", 16, UIKitPalette.Champagne, TextAlignmentOptions.Right, FontStyles.Bold);
            SetAnchors(badgeText.rectTransform, new Vector2(0.5f, 0f), new Vector2(1f, 0f), new Vector2(-6f, 4f), new Vector2(0f, 22f), new Vector2(1f, 0f));

            var cap = CreateText("Caption", wrap, caption, 11, UIKitPalette.Sand, TextAlignmentOptions.Center, FontStyles.Bold);
            SetAnchors(cap.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), Vector2.zero, new Vector2(160f, 30f), new Vector2(0.5f, 0f));
            return btn;
        }

        private static TextMeshProUGUI CreateMetricCard(string name, Transform parent, string label, string value, Color valueColor)
        {
            var bg = CreateImage(name, parent, UIKitPalette.Obsidian, raycast: false);
            AddLayoutEl(bg.gameObject, 92f, 160f, 1f);
            var border = CreateImage("Border", bg.transform, UIKitPalette.HairlineBronze, raycast: false);
            SetAnchors(border.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0f), Vector2.zero, new Vector2(0f, 1f), new Vector2(0.5f, 0f));

            var l = CreateText("Label", bg.transform, label.ToUpperInvariant(), 12, UIKitPalette.Sand, TextAlignmentOptions.Center, FontStyles.Bold);
            SetAnchors(l.rectTransform, new Vector2(0f, 0.56f), new Vector2(1f, 0.92f), Vector2.zero, Vector2.zero);
            var v = CreateText("Value", bg.transform, value, 24, valueColor, TextAlignmentOptions.Center, FontStyles.Bold);
            SetAnchors(v.rectTransform, new Vector2(0f, 0.08f), new Vector2(1f, 0.56f), Vector2.zero, Vector2.zero);
            return v;
        }

        private static Slider CreateLabeledSlider(string name, Transform parent, string label, float min, float max, float defaultVal, out TextMeshProUGUI valText)
        {
            var row = CreateRect(name, parent, new Vector2(0f, 1f), new Vector2(1f, 1f), Vector2.zero, new Vector2(0f, 52f));
            AddLayoutEl(row.gameObject, 52f, 760f, 1f);

            var lbl = CreateText("Label", row, label, 17, UIKitPalette.Parchment, TextAlignmentOptions.Left);
            SetAnchors(lbl.rectTransform, new Vector2(0f, 0.5f), new Vector2(0.7f, 1f), Vector2.zero, Vector2.zero);
            string initText = max > 10f ? $"{Mathf.RoundToInt(defaultVal)}%" : (max > 1f ? $"{defaultVal:0.00}x" : $"{Mathf.RoundToInt(defaultVal * 100f)}%");
            valText = CreateText("Val", row, initText, 16, UIKitPalette.Champagne, TextAlignmentOptions.Right, FontStyles.Bold);
            SetAnchors(valText.rectTransform, new Vector2(0.7f, 0.5f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero);

            var slGo = CreateRect("Slider", row, new Vector2(0f, 0f), new Vector2(1f, 0.45f), Vector2.zero, Vector2.zero);
            var track = CreateImage("Background", slGo, UIKitPalette.Stone, raycast: false);
            SetAnchors(track.rectTransform, new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), Vector2.zero, new Vector2(0f, 6f));

            var fillArea = CreateRect("Fill Area", slGo, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var fill = CreateImage("Fill", fillArea, UIKitPalette.Gold, raycast: false);
            SetAnchors(fill.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(0f, 6f));

            var handleArea = CreateRect("Handle Slide Area", slGo, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var handle = CreateImage("Handle", handleArea, UIKitPalette.ChampagneBright, raycast: true);
            SetAnchors(handle.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(16f, 16f));

            var slider = slGo.gameObject.AddComponent<Slider>();
            slider.fillRect = fill.rectTransform;
            slider.handleRect = handle.rectTransform;
            slider.targetGraphic = handle;
            slider.minValue = min;
            slider.maxValue = max;
            slider.value = defaultVal;
            return slider;
        }

        private static Toggle CreateLabeledToggle(string name, Transform parent, string label)
        {
            var row = CreateRect(name, parent, new Vector2(0f, 1f), new Vector2(1f, 1f), Vector2.zero, new Vector2(0f, 44f));
            AddLayoutEl(row.gameObject, 44f, 760f, 1f);
            var lbl = CreateText("Label", row, label, 17, UIKitPalette.Parchment, TextAlignmentOptions.Left);
            SetAnchors(lbl.rectTransform, new Vector2(0f, 0f), new Vector2(0.8f, 1f), Vector2.zero, Vector2.zero);

            var bg = CreateImage("Background", row, UIKitPalette.Stone, raycast: true);
            SetAnchors(bg.rectTransform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-18f, 0f), new Vector2(32f, 32f), new Vector2(1f, 0.5f));
            var check = CreateImage("Checkmark", bg.transform, UIKitPalette.Gold, raycast: false);
            SetAnchors(check.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, new Vector2(-10f, -10f));

            var toggle = row.gameObject.AddComponent<Toggle>();
            toggle.targetGraphic = bg;
            toggle.graphic = check;
            return toggle;
        }

        private static TMP_InputField CreateInputField(string name, Transform parent, string defaultText, float fontSize)
        {
            var bg = CreateImage(name, parent, UIKitPalette.Void, raycast: true);
            var border = CreateImage("BottomLine", bg.transform, UIKitPalette.Gold, raycast: false);
            SetAnchors(border.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0f), Vector2.zero, new Vector2(0f, 2f), new Vector2(0.5f, 0f));

            var textArea = CreateRect("Text Area", bg.transform, Vector2.zero, Vector2.one, Vector2.zero, new Vector2(-24f, -10f));
            textArea.gameObject.AddComponent<RectMask2D>();
            var tmp = CreateText("Text", textArea, defaultText, fontSize, UIKitPalette.Ivory, TextAlignmentOptions.Left);
            SetAnchors(tmp.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            var inp = bg.gameObject.AddComponent<TMP_InputField>();
            inp.textViewport = textArea;
            inp.textComponent = tmp;
            inp.text = defaultText;
            inp.caretColor = UIKitPalette.Champagne;
            return inp;
        }

        private static Image CreateFilledBar(string name, Transform parent, Color color)
        {
            var img = CreateImage(name, parent, color, raycast: false);
            img.sprite = _whiteSprite;
            img.type = Image.Type.Filled;
            img.fillMethod = Image.FillMethod.Horizontal;
            img.fillOrigin = (int)Image.OriginHorizontal.Left;
            img.fillAmount = 1f;
            SetAnchors(img.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            return img;
        }

        private static Image CreateImage(string name, Transform parent, Color color, bool raycast = false)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            img.color = color;
            img.raycastTarget = raycast;
            return img;
        }

        private static TextMeshProUGUI CreateText(string name, Transform parent, string text, float size, Color color, TextAlignmentOptions align, FontStyles style = FontStyles.Normal)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            var tmp = go.GetComponent<TextMeshProUGUI>();
            tmp.text = text;
            tmp.fontSize = size;
            tmp.color = color;
            tmp.alignment = align;
            tmp.fontStyle = style;
            tmp.raycastTarget = false;
            tmp.textWrappingMode = TextWrappingModes.Normal;
            return tmp;
        }

        private static RectTransform CreateRect(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 anchoredPos, Vector2 sizeDelta, Vector2? pivot = null)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            SetAnchors(rt, anchorMin, anchorMax, anchoredPos, sizeDelta, pivot);
            return rt;
        }

        private static void SetAnchors(RectTransform rt, Vector2 anchorMin, Vector2 anchorMax, Vector2 anchoredPos, Vector2 sizeDelta, Vector2? pivot = null)
        {
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            if (pivot.HasValue) rt.pivot = pivot.Value;
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = sizeDelta;
        }

        private static void AddLayoutEl(GameObject go, float height, float width = -1f, float flexibleWidth = -1f)
        {
            var le = go.AddComponent<LayoutElement>();
            le.preferredHeight = height;
            le.minHeight = height;
            le.flexibleHeight = 0f;
            if (width > 0f)
            {
                le.preferredWidth = width;
                le.minWidth = width;
            }
            if (flexibleWidth >= 0f)
            {
                le.flexibleWidth = flexibleWidth;
            }
        }

        private static RectTransform CreateViewportFrame(string name, Transform parent, Vector2 size, string tabTitle, float tabWidth)
        {
            // Sem borda externa nem aba de cabeçalho (alinhado com o Preview)
            return CreateRect(name, parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, size);
        }

        private static UIKitSettingsPanelController BuildSharedSettingsPanel(Transform parent)
        {
            var backdrop = CreateImage("SettingsBackdrop", parent, new Color(0.035f, 0.027f, 0.024f, 0.82f), raycast: true);
            SetAnchors(backdrop.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            var ctrl = backdrop.gameObject.AddComponent<UIKitSettingsPanelController>();
            var inner = CreateRect("SettingsContainer", backdrop.transform, Vector2.zero, Vector2.one, Vector2.zero, new Vector2(-120f, -72f));

            ctrl.titleText = CreateText("Title", inner, "DEFINIÇÕES", 28, UIKitPalette.Ivory, TextAlignmentOptions.Left, FontStyles.Bold);
            ctrl.titleText.characterSpacing = 6f;
            SetAnchors(ctrl.titleText.rectTransform, new Vector2(0f, 1f), new Vector2(0.55f, 1f), new Vector2(0f, -6f), new Vector2(0f, 40f), new Vector2(0f, 1f));

            ctrl.metaText = CreateText("SettingsMeta", inner, "1920x1080 · Ecrã Inteiro", 15, new Color(0.784f, 0.635f, 0.353f, 0.72f), TextAlignmentOptions.Right);
            SetAnchors(ctrl.metaText.rectTransform, new Vector2(0.55f, 1f), new Vector2(1f, 1f), new Vector2(0f, -10f), new Vector2(0f, 32f), new Vector2(1f, 1f));

            string[] navNames = { "CONTROLO", "ÁUDIO", "IDIOMA", "ECRÃ" };
            var navCol = CreateRect("NavCol", inner, new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, -78f), new Vector2(260f, -176f), new Vector2(0f, 1f));
            navCol.offsetMax = new Vector2(260f, -78f);
            navCol.offsetMin = new Vector2(0f, 98f);
            var navSep = CreateImage("NavSep", inner, new Color(0.784f, 0.635f, 0.353f, 0.14f), raycast: false);
            navSep.rectTransform.anchorMin = new Vector2(0f, 0f);
            navSep.rectTransform.anchorMax = new Vector2(0f, 1f);
            navSep.rectTransform.pivot = new Vector2(1f, 0.5f);
            navSep.rectTransform.offsetMin = new Vector2(259f, 98f);
            navSep.rectTransform.offsetMax = new Vector2(260f, -78f);
            var navVlg = navCol.gameObject.AddComponent<VerticalLayoutGroup>();
            navVlg.spacing = 6f;
            navVlg.padding = new RectOffset(0, 24, 0, 0);
            navVlg.childControlWidth = true;
            navVlg.childControlHeight = true;
            navVlg.childForceExpandWidth = true;
            navVlg.childForceExpandHeight = false;

            for (int i = 0; i < 4; i++)
            {
                ctrl.navButtons[i] = CreateOutlineFreeNavButton($"Nav_{navNames[i]}", navCol, navNames[i], 236f, 44f);
                var secPanel = CreateRect($"Section_{navNames[i]}", inner, new Vector2(0f, 0f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero, new Vector2(0f, 1f));
                secPanel.offsetMin = new Vector2(304f, 98f);
                secPanel.offsetMax = new Vector2(0f, -78f);
                ctrl.sectionPanels[i] = secPanel.gameObject;
                secPanel.gameObject.SetActive(i == 0);
            }

            // Secção 0: Controlo
            var cStack = ctrl.sectionPanels[0].gameObject.AddComponent<VerticalLayoutGroup>();
            cStack.spacing = 6f;
            cStack.childControlWidth = true;
            cStack.childControlHeight = true;
            cStack.childForceExpandWidth = true;
            cStack.childForceExpandHeight = false;

            CreateOutlineFreeStepperRow("SchemeStepper", ctrl.sectionPanels[0].transform, "DISPOSITIVO DE ENTRADA", "TECLADO + RATO",
                out ctrl.schemeRowButton, out ctrl.schemePrevButton, out ctrl.schemeNextButton, out ctrl.schemeValueText);

            var gpOpts = CreateRect("GamepadOptions", ctrl.sectionPanels[0].transform, Vector2.zero, Vector2.one, Vector2.zero, new Vector2(0f, 168f));
            AddLayoutEl(gpOpts.gameObject, 168f, 900f, 1f);
            var gpVlg = gpOpts.gameObject.AddComponent<VerticalLayoutGroup>();
            gpVlg.spacing = 6f;
            gpVlg.childControlWidth = true;
            gpVlg.childControlHeight = true;
            gpVlg.childForceExpandWidth = true;
            gpVlg.childForceExpandHeight = false;
            CreateThinSliderRow("SensitivityRow", gpOpts, "SENSIBILIDADE", 0.5f, 2.0f, 1.0f, "1.00x", out ctrl.sensitivityRowButton, out ctrl.sensitivitySlider, out ctrl.sensitivityValueText);
            CreateThinSliderRow("DeadzoneRow",    gpOpts, "ZONA MORTA (DEADZONE)", 0.05f, 0.4f, 0.15f, "0.15", out ctrl.deadzoneRowButton, out ctrl.deadzoneSlider, out ctrl.deadzoneValueText);
            ctrl.vibrationToggleButton = CreateOutlineFreeToggleRow("VibrationRow", gpOpts, "VIBRAÇÃO DO COMANDO", true, out ctrl.vibrationValueText);
            ctrl.gamepadOptionsGroup = gpOpts.gameObject;

            ctrl.gamepadGuideContainer = CreateControlGuideBlock("GamepadGuide", ctrl.sectionPanels[0].transform,
                "MAPEAMENTO DE COMANDO", "D-PAD / A / B · RB / LB", _gamepadDiagramSprite,
                new[]
                {
                    ("LT",        "Defesa / Bloqueio", UIKitPalette.Gold),
                    ("LB",        "Aba Anterior",      UIKitPalette.ChampagneStam),
                    ("STICK ESQ.","Mover Kim",         UIKitPalette.ChampagneStam),
                    ("L3",        "Interagir",         UIKitPalette.ChampagneStam),
                    ("D-PAD",     "Menus / Opções",    UIKitPalette.ChampagneStam),
                    ("Y + RT",    "Habilidade Esp.",   new Color(0.886f, 0.745f, 0.408f, 1f))
                },
                new[]
                {
                    ("X",         "Ataque / Ação 2",   new Color(0.427f, 0.647f, 0.851f, 1f)),
                    ("Y",         "Detalhes / Sacola", new Color(0.886f, 0.745f, 0.408f, 1f)),
                    ("A",         "Confirmar / Pular", new Color(0.435f, 0.722f, 0.459f, 1f)),
                    ("B",         "Voltar / Desviar",  new Color(0.831f, 0.400f, 0.400f, 1f)),
                    ("STICK DIR.","Câmara / Pan Mapa", UIKitPalette.ChampagneStam),
                    ("START",     "Pausa / Menu",      UIKitPalette.Gold)
                });

            ctrl.kmGuideContainer = CreateControlGuideBlock("KeyboardMouseGuide", ctrl.sectionPanels[0].transform,
                "MAPEAMENTO TECLADO + RATO", "WASD / RATO · ESC / TAB", _kmDiagramSprite,
                new[]
                {
                    ("W A S D",      "Mover Kim",         UIKitPalette.ChampagneStam),
                    ("SPACE / SHIFT","Desviar / Pular",   UIKitPalette.ChampagneStam),
                    ("Q",            "Aba Anterior",      new Color(0.886f, 0.745f, 0.408f, 1f)),
                    ("CTRL",         "Agachar / Furtivo", UIKitPalette.ChampagneStam),
                    ("E",            "Interagir / Abrir", new Color(0.435f, 0.722f, 0.459f, 1f)),
                    ("R",            "Cura / Recarregar", new Color(0.831f, 0.400f, 0.400f, 1f))
                },
                new[]
                {
                    ("RATO",    "Câmara / Mirar",    UIKitPalette.ChampagneStam),
                    ("LMB / J", "Ataque / Confirm.", new Color(0.427f, 0.647f, 0.851f, 1f)),
                    ("RMB / K", "Defesa / Especial", UIKitPalette.ChampagneStam),
                    ("M",       "Mapa do Mundo",     UIKitPalette.Gold),
                    ("ESC",     "Pausa / Voltar",    UIKitPalette.Gold),
                    ("TAB",     "Equip. / Inv.",     UIKitPalette.ChampagneStam)
                });

            // Secção 1: Áudio
            var aStack = ctrl.sectionPanels[1].gameObject.AddComponent<VerticalLayoutGroup>();
            aStack.spacing = 6f;
            aStack.childControlWidth = true;
            aStack.childControlHeight = true;
            aStack.childForceExpandWidth = true;
            aStack.childForceExpandHeight = false;
            ctrl.mutedToggleButton = CreateOutlineFreeToggleRow("MuteRow", ctrl.sectionPanels[1].transform, "SILENCIAR ÁUDIO", false, out ctrl.mutedValueText);
            CreateThinSliderRow("MasterRow", aStack.transform, "VOLUME MASTER", 0f, 100f, 85f, "85%", out ctrl.masterRowButton, out ctrl.masterSlider, out ctrl.masterValueText);
            CreateThinSliderRow("MusicRow",  aStack.transform, "MÚSICA AMBIENTE", 0f, 100f, 75f, "75%", out ctrl.musicRowButton,  out ctrl.musicSlider,  out ctrl.musicValueText);
            CreateThinSliderRow("SfxRow",    aStack.transform, "EFEITOS SONOROS (SFX)", 0f, 100f, 85f, "85%", out ctrl.sfxRowButton,    out ctrl.sfxSlider,    out ctrl.sfxValueText);
            CreateThinSliderRow("UiRow",     aStack.transform, "INTERFACE (UI)", 0f, 100f, 85f, "85%", out ctrl.uiRowButton,     out ctrl.uiSlider,     out ctrl.uiValueText);

            // Secção 2: Idioma
            var lStack = ctrl.sectionPanels[2].gameObject.AddComponent<VerticalLayoutGroup>();
            lStack.spacing = 8f;
            lStack.childControlWidth = true;
            lStack.childControlHeight = true;
            lStack.childForceExpandWidth = true;
            lStack.childForceExpandHeight = false;
            CreateOutlineFreeStepperRow("LangStepper", ctrl.sectionPanels[2].transform, "IDIOMA DO JOGO", "PORTUGUÊS",
                out ctrl.languageRowButton, out ctrl.languagePrevButton, out ctrl.languageNextButton, out ctrl.languageValueText);

            var codeRow = CreateRect("RegionCodeRow", ctrl.sectionPanels[2].transform, Vector2.zero, Vector2.one, Vector2.zero, new Vector2(0f, 52f));
            AddLayoutEl(codeRow.gameObject, 52f, 900f, 1f);
            AddHairline(codeRow, new Vector2(0f, 0f), 0f, 0f);
            var codeLbl = CreateText("Label", codeRow, "CÓDIGO REGIONAL", 15, UIKitPalette.Parchment, TextAlignmentOptions.Left);
            SetAnchors(codeLbl.rectTransform, new Vector2(0f, 0f), new Vector2(0.55f, 1f), new Vector2(12f, 0f), new Vector2(-12f, 0f));
            ctrl.languageCodeText = CreateText("RegionCodeValue", codeRow, "pt-PT", 15, UIKitPalette.ChampagneStam, TextAlignmentOptions.Right, FontStyles.Bold);
            SetAnchors(ctrl.languageCodeText.rectTransform, new Vector2(0.6f, 0f), new Vector2(1f, 1f), new Vector2(-12f, 0f), new Vector2(-12f, 0f));

            // Secção 3: Ecrã
            var dStack = ctrl.sectionPanels[3].gameObject.AddComponent<VerticalLayoutGroup>();
            dStack.spacing = 8f;
            dStack.childControlWidth = true;
            dStack.childControlHeight = true;
            dStack.childForceExpandWidth = true;
            dStack.childForceExpandHeight = false;
            CreateOutlineFreeStepperRow("ResStepper", ctrl.sectionPanels[3].transform, "RESOLUÇÃO DE ECRÃ", "1920x1080",
                out ctrl.resRowButton, out ctrl.resPrevButton, out ctrl.resNextButton, out ctrl.resValueText);
            CreateOutlineFreeStepperRow("ModeStepper", ctrl.sectionPanels[3].transform, "MODO DE JANELA", "ECRÃ INTEIRO",
                out ctrl.modeRowButton, out ctrl.modePrevButton, out ctrl.modeNextButton, out ctrl.modeValueText);
            ctrl.vsyncToggleButton = CreateOutlineFreeToggleRow("VSyncRow", ctrl.sectionPanels[3].transform, "SINCRONIZAÇÃO VERTICAL (VSYNC)", true, out ctrl.vsyncValueText);

            // Rodapé com prompts Xbox + Botões RESTAURAR / VOLTAR
            AddHairline(inner, new Vector2(0f, 0f), 74f, 0f);
            CreatePromptFooter(inner, new[] { ("A", "Confirmar"), ("←/→", "Ajustar"), ("LB/RB", "Secção"), ("B", "Voltar") });

            ctrl.resetButton = CreateChamferButton("Btn_Restaurar", inner, "RESTAURAR", 176f, 44f);
            SetAnchors((RectTransform)ctrl.resetButton.transform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-194f, 12f), new Vector2(176f, 44f), new Vector2(1f, 0f));
            ctrl.backButton = CreateChamferButton("Btn_VoltarSet", inner, "VOLTAR", 176f, 44f, isPrimary: true);
            SetAnchors((RectTransform)ctrl.backButton.transform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(0f, 12f), new Vector2(176f, 44f), new Vector2(1f, 0f));

            return ctrl;
        }

        private static GameObject CreateControlGuideBlock(
            string name,
            Transform parent,
            string title,
            string note,
            Sprite diagramSprite,
            (string key, string action, Color keyColor)[] leftItems,
            (string key, string action, Color keyColor)[] rightItems)
        {
            var container = CreateRect(name, parent, Vector2.zero, Vector2.one, Vector2.zero, new Vector2(0f, 340f));
            AddLayoutEl(container.gameObject, 340f, 900f, 1f);

            var head = CreateText("GuideTitle", container, title, 14, UIKitPalette.Champagne, TextAlignmentOptions.Left, FontStyles.Bold);
            SetAnchors(head.rectTransform, new Vector2(0f, 1f), new Vector2(0.55f, 1f), new Vector2(8f, -4f), new Vector2(0f, 24f), new Vector2(0f, 1f));
            var n = CreateText("GuideNote", container, note, 13, new Color(0.714f, 0.659f, 0.573f, 0.68f), TextAlignmentOptions.Right);
            SetAnchors(n.rectTransform, new Vector2(0.55f, 1f), new Vector2(1f, 1f), new Vector2(-8f, -4f), new Vector2(0f, 24f), new Vector2(1f, 1f));

            var leftCol = CreateRect("LeftBindings", container, new Vector2(0f, 0f), new Vector2(0.35f, 1f), new Vector2(8f, 0f), new Vector2(-12f, -34f), new Vector2(0f, 0f));
            var lv = leftCol.gameObject.AddComponent<VerticalLayoutGroup>();
            lv.spacing = 6f;
            lv.childControlWidth = true;
            lv.childControlHeight = true;
            lv.childForceExpandWidth = true;
            lv.childForceExpandHeight = false;
            for (int i = 0; i < leftItems.Length; i++)
                CreateBindingSpecRow($"L_{i}", leftCol, leftItems[i].key, leftItems[i].action, leftItems[i].keyColor);

            var diag = CreateImage("Diagram", container, Color.white, raycast: false);
            diag.sprite = diagramSprite;
            diag.preserveAspect = true;
            diag.enabled = diagramSprite != null;
            SetAnchors(diag.rectTransform, new Vector2(0.35f, 0f), new Vector2(0.65f, 1f), Vector2.zero, new Vector2(-12f, -44f));

            var rightCol = CreateRect("RightBindings", container, new Vector2(0.65f, 0f), new Vector2(1f, 1f), new Vector2(4f, 0f), new Vector2(-12f, -34f), new Vector2(0f, 0f));
            var rv = rightCol.gameObject.AddComponent<VerticalLayoutGroup>();
            rv.spacing = 6f;
            rv.childControlWidth = true;
            rv.childControlHeight = true;
            rv.childForceExpandWidth = true;
            rv.childForceExpandHeight = false;
            for (int i = 0; i < rightItems.Length; i++)
                CreateBindingSpecRow($"R_{i}", rightCol, rightItems[i].key, rightItems[i].action, rightItems[i].keyColor);

            return container.gameObject;
        }

        private static void CreateBindingSpecRow(string name, Transform parent, string keyText, string actionText, Color keyColor)
        {
            var row = CreateRect(name, parent, new Vector2(0f, 1f), new Vector2(1f, 1f), Vector2.zero, new Vector2(0f, 40f));
            AddLayoutEl(row.gameObject, 40f, 320f, 1f);
            AddHairline(row, new Vector2(0f, 0f), 0f, 0f);

            var k = CreateText("KeyBadge", row, keyText, 13, keyColor, TextAlignmentOptions.Left, FontStyles.Bold);
            SetAnchors(k.rectTransform, new Vector2(0f, 0f), new Vector2(0.42f, 1f), Vector2.zero, Vector2.zero);

            var a = CreateText("ActionLabel", row, actionText, 13, new Color(0.898f, 0.851f, 0.765f, 0.88f), TextAlignmentOptions.Right);
            SetAnchors(a.rectTransform, new Vector2(0.42f, 0f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero);
        }

        private static Button CreateOutlineFreeNavButton(string name, Transform parent, string label, float width, float height)
        {
            var bg = CreateImage(name, parent, new Color(0f, 0f, 0f, 0f), raycast: true);
            SetAnchors(bg.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), Vector2.zero, new Vector2(0f, height), new Vector2(0.5f, 1f));
            AddLayoutEl(bg.gameObject, height, width, 1f);
            var btn = bg.gameObject.AddComponent<Button>();
            btn.targetGraphic = bg;

            var normLabel = new Color(0.714f, 0.659f, 0.573f, 0.74f);
            var tmp = CreateText("Label", bg.transform, label, 16, normLabel, TextAlignmentOptions.Left, FontStyles.Normal);
            tmp.characterSpacing = 3.5f;
            SetAnchors(tmp.rectTransform, Vector2.zero, Vector2.one, new Vector2(14f, 0f), new Vector2(-24f, 0f));

            var fx = bg.gameObject.AddComponent<UIKitButtonFX>();
            fx.targetBackground = bg;
            fx.targetLabel = tmp;
            fx.animateScale = false;
            fx.hoverScale = 1f;
            fx.pressedScale = 1f;
            fx.clickSound = UIKitSoundId.Select;
            fx.SetColors(new Color(0f, 0f, 0f, 0f), UIKitPalette.ChampagneStam, Color.clear, Color.clear, normLabel, UIKitPalette.Obsidian);
            fx.SetActiveColors(UIKitPalette.ChampagneStam, Color.clear, UIKitPalette.Obsidian);
            return btn;
        }

        private static void CreateOutlineFreeStepperRow(
            string name, Transform parent, string label, string defaultVal,
            out Button rowBtn, out Button prevBtn, out Button nextBtn, out TextMeshProUGUI valueText)
        {
            var rowBg = CreateImage(name, parent, new Color(0f, 0f, 0f, 0f), raycast: true);
            SetAnchors(rowBg.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), Vector2.zero, new Vector2(0f, 52f), new Vector2(0.5f, 1f));
            AddLayoutEl(rowBg.gameObject, 52f, 900f, 1f);
            AddHairline(rowBg.transform, new Vector2(0f, 0f), 0f, 0f);
            rowBtn = rowBg.gameObject.AddComponent<Button>();
            rowBtn.targetGraphic = rowBg;
            var rowFx = rowBg.gameObject.AddComponent<UIKitButtonFX>();
            rowFx.targetBackground = rowBg;
            rowFx.animateScale = false;
            rowFx.SetColors(Color.clear, new Color(0.875f, 0.812f, 0.651f, 0.055f), Color.clear, Color.clear, UIKitPalette.Parchment, UIKitPalette.Ivory);

            var lbl = CreateText("Label", rowBg.transform, label, 15, UIKitPalette.Parchment, TextAlignmentOptions.Left);
            lbl.characterSpacing = 2f;
            SetAnchors(lbl.rectTransform, new Vector2(0f, 0f), new Vector2(0.54f, 1f), new Vector2(12f, 0f), new Vector2(-12f, 0f));
            rowFx.targetLabel = lbl;

            prevBtn = CreateOutlineFreeArrowBtn("Prev", rowBg.transform, "<");
            SetAnchors((RectTransform)prevBtn.transform, new Vector2(0.62f, 0.5f), new Vector2(0.62f, 0.5f), Vector2.zero, new Vector2(36f, 36f));

            valueText = CreateText("Value", rowBg.transform, defaultVal, 15, UIKitPalette.Ivory, TextAlignmentOptions.Center, FontStyles.Bold);
            valueText.characterSpacing = 2f;
            SetAnchors(valueText.rectTransform, new Vector2(0.65f, 0f), new Vector2(0.94f, 1f), Vector2.zero, Vector2.zero);

            nextBtn = CreateOutlineFreeArrowBtn("Next", rowBg.transform, ">");
            SetAnchors((RectTransform)nextBtn.transform, new Vector2(0.97f, 0.5f), new Vector2(0.97f, 0.5f), Vector2.zero, new Vector2(36f, 36f));
        }

        private static Button CreateOutlineFreeArrowBtn(string name, Transform parent, string symbol)
        {
            var bg = CreateImage(name, parent, Color.clear, raycast: true);
            var btn = bg.gameObject.AddComponent<Button>();
            btn.targetGraphic = bg;
            Color norm = new Color(0.784f, 0.635f, 0.353f, 0.72f);
            var lbl = CreateText("Label", bg.transform, symbol, 18, norm, TextAlignmentOptions.Center, FontStyles.Bold);
            SetAnchors(lbl.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var fx = bg.gameObject.AddComponent<UIKitButtonFX>();
            fx.targetBackground = bg;
            fx.targetLabel = lbl;
            fx.hoverScale = 1.12f;
            fx.SetColors(Color.clear, Color.clear, Color.clear, Color.clear, norm, UIKitPalette.Ivory);
            return btn;
        }

        private static Button CreateOutlineFreeToggleRow(string name, Transform parent, string label, bool defaultOn, out TextMeshProUGUI stateText)
        {
            var rowBg = CreateImage(name, parent, Color.clear, raycast: true);
            SetAnchors(rowBg.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), Vector2.zero, new Vector2(0f, 52f), new Vector2(0.5f, 1f));
            AddLayoutEl(rowBg.gameObject, 52f, 900f, 1f);
            AddHairline(rowBg.transform, new Vector2(0f, 0f), 0f, 0f);
            var btn = rowBg.gameObject.AddComponent<Button>();
            btn.targetGraphic = rowBg;
            var rowFx = rowBg.gameObject.AddComponent<UIKitButtonFX>();
            rowFx.targetBackground = rowBg;
            rowFx.animateScale = false;
            rowFx.SetColors(Color.clear, new Color(0.875f, 0.812f, 0.651f, 0.055f), Color.clear, Color.clear, UIKitPalette.Parchment, UIKitPalette.Ivory);

            var lbl = CreateText("Label", rowBg.transform, label, 15, UIKitPalette.Parchment, TextAlignmentOptions.Left);
            lbl.characterSpacing = 2f;
            SetAnchors(lbl.rectTransform, new Vector2(0f, 0f), new Vector2(0.66f, 1f), new Vector2(12f, 0f), new Vector2(-12f, 0f));
            rowFx.targetLabel = lbl;

            stateText = CreateText("StateValue", rowBg.transform, defaultOn ? "LIGADO" : "DESATIVADO", 15,
                defaultOn ? UIKitPalette.ChampagneStam : new Color(0.651f, 0.584f, 0.471f, 0.55f),
                TextAlignmentOptions.Right, defaultOn ? FontStyles.Bold : FontStyles.Normal);
            stateText.characterSpacing = 2.5f;
            SetAnchors(stateText.rectTransform, new Vector2(0.68f, 0f), new Vector2(1f, 1f), new Vector2(-12f, 0f), new Vector2(-12f, 0f));
            return btn;
        }

        private static void CreateThinSliderRow(
            string name, Transform parent, string label, float min, float max, float defaultVal, string initText,
            out Button rowBtn, out Slider slider, out TextMeshProUGUI valText)
        {
            var rowBg = CreateImage(name, parent, Color.clear, raycast: true);
            SetAnchors(rowBg.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), Vector2.zero, new Vector2(0f, 52f), new Vector2(0.5f, 1f));
            AddLayoutEl(rowBg.gameObject, 52f, 900f, 1f);
            AddHairline(rowBg.transform, new Vector2(0f, 0f), 0f, 0f);
            rowBtn = rowBg.gameObject.AddComponent<Button>();
            rowBtn.targetGraphic = rowBg;
            var rowFx = rowBg.gameObject.AddComponent<UIKitButtonFX>();
            rowFx.targetBackground = rowBg;
            rowFx.animateScale = false;
            rowFx.SetColors(Color.clear, new Color(0.875f, 0.812f, 0.651f, 0.055f), Color.clear, Color.clear, UIKitPalette.Parchment, UIKitPalette.Ivory);

            var lbl = CreateText("Label", rowBg.transform, label, 15, UIKitPalette.Parchment, TextAlignmentOptions.Left);
            lbl.characterSpacing = 2f;
            SetAnchors(lbl.rectTransform, new Vector2(0f, 0f), new Vector2(0.56f, 1f), new Vector2(12f, 0f), new Vector2(-12f, 0f));
            rowFx.targetLabel = lbl;

            var slGo = CreateRect("Slider", rowBg.transform, new Vector2(0.58f, 0.5f), new Vector2(0.90f, 0.5f), Vector2.zero, new Vector2(0f, 24f));
            var rail = CreateImage("Background", slGo, new Color(0.875f, 0.812f, 0.651f, 0.18f), raycast: false);
            SetAnchors(rail.rectTransform, new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), Vector2.zero, new Vector2(0f, 3f));

            var fillArea = CreateRect("Fill Area", slGo, new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), Vector2.zero, new Vector2(0f, 3f));
            var fill = CreateImage("Fill", fillArea, UIKitPalette.ChampagneStam, raycast: false);
            SetAnchors(fill.rectTransform, Vector2.zero, new Vector2(0.5f, 1f), Vector2.zero, Vector2.zero);

            var handleArea = CreateRect("Handle Slide Area", slGo, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var handle = CreateImage("Handle", handleArea, UIKitPalette.Ivory, raycast: true);
            SetAnchors(handle.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(8f, 14f));

            slider = slGo.gameObject.AddComponent<Slider>();
            slider.fillRect = fill.rectTransform;
            slider.handleRect = handle.rectTransform;
            slider.targetGraphic = handle;
            slider.minValue = min;
            slider.maxValue = max;
            slider.value = defaultVal;

            valText = CreateText("Val", rowBg.transform, initText, 15, new Color(0.875f, 0.812f, 0.651f, 0.88f), TextAlignmentOptions.Right, FontStyles.Bold);
            SetAnchors(valText.rectTransform, new Vector2(0.90f, 0f), new Vector2(1f, 1f), new Vector2(-12f, 0f), new Vector2(-12f, 0f));
        }

        private static void BuildPauseMenuPanel(RectTransform root)
        {
            var ctrl = root.gameObject.AddComponent<UIKitPauseController>();
            var overlayBg = CreateImage("PauseOverlayBg", root, new Color(0.024f, 0.020f, 0.016f, 0.84f), raycast: true);
            SetAnchors(overlayBg.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            overlayBg.gameObject.AddComponent<CanvasGroup>();
            ctrl.overlayTransition = overlayBg.gameObject.AddComponent<UIKitWindowTransition>();
            ctrl.overlayTransition.startOpen = false;
            ctrl.overlayTransition.playAudio = false;

            // Card central Pause Menu (fiel ao Preview AIStudio .hld-pause-menu)
            var pauseCardWin = CreateWindowGroup("PauseMenuCard", root, startOpen: false, playAudio: false);
            ctrl.pauseMenuCard = pauseCardWin;
            var card = CreateImage("CardBg", pauseCardWin.transform, new Color(0.051f, 0.043f, 0.035f, 0.90f), raycast: true);
            SetAnchors(card.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(540f, 526f));

            var title = CreateText("Title", card.transform, "PAUSA", 27, UIKitPalette.Ivory, TextAlignmentOptions.Center, FontStyles.Bold);
            title.characterSpacing = 6.8f;
            SetAnchors(title.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -38f), new Vector2(0f, 34f), new Vector2(0.5f, 1f));

            var sub = CreateText("Subtitle", card.transform, "JOGO SUSPENSO · [START / ESC]", 14, UIKitPalette.Sand, TextAlignmentOptions.Center);
            sub.characterSpacing = 0.5f;
            SetAnchors(sub.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -74f), new Vector2(0f, 22f), new Vector2(0.5f, 1f));

            var list = CreateRect("PauseButtons", card.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -39f), new Vector2(336f, 356f));
            var vlg = list.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 14f;
            vlg.childAlignment = TextAnchor.MiddleCenter;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            ctrl.resumeButton    = CreatePauseMenuButton("Btn_Retomar",       list, "RETOMAR",        false, UIKitSoundId.Enter);
            ctrl.equipmentButton = CreatePauseMenuButton("Btn_Equipment",     list, "EQUIPMENT",      false, UIKitSoundId.Enter);
            ctrl.restartButton   = CreatePauseMenuButton("Btn_Reiniciar",     list, "REINICIAR",      false, UIKitSoundId.Enter);
            ctrl.settingsButton  = CreatePauseMenuButton("Btn_Definicoes",    list, "DEFINIÇÕES",     false, UIKitSoundId.Enter);
            ctrl.mainMenuButton  = CreatePauseMenuButton("Btn_MenuPrincipal", list, "MENU PRINCIPAL", true,  UIKitSoundId.Exit);

            // Painel Equipamento partilhado dentro do contexto de Pause
            var eqWin = CreateWindowGroup("PauseEquipmentWindow", root, startOpen: false, playAudio: false);
            ctrl.equipmentWindow = eqWin;
            var eqRoot = CreateRect("EquipmentContent", eqWin.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            BuildEquipment(eqRoot);
            ctrl.equipmentController = eqRoot.GetComponent<UIKitEquipmentController>();
            if (ctrl.equipmentController != null)
            {
                ctrl.equipmentController.allowInputWhilePaused = true;
                var backBtn = CreateChamferButton("Btn_VoltarPause", eqRoot, "‹ PAUSE [B / ESC]", 248f, 40f);
                var backLe = backBtn.GetComponent<LayoutElement>();
                if (backLe != null) Object.DestroyImmediate(backLe);
                SetAnchors((RectTransform)backBtn.transform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(170f, -64f), new Vector2(248f, 40f), new Vector2(0f, 1f));
                ctrl.equipmentController.backButton = backBtn;
            }

            // Painel Definições partilhado dentro do contexto de Pause
            var setWin = CreateWindowGroup("PauseSettingsWindow", root, startOpen: false, playAudio: false);
            ctrl.settingsWindow = setWin;
            ctrl.settingsController = BuildSharedSettingsPanel((RectTransform)setWin.transform);

            // Modal Confirmar Reiniciar
            ctrl.restartConfirmModal = CreateModalBackdrop("RestartConfirmModal", root, new Vector2(600f, 290f), out RectTransform rstCard);
            var rTitle = CreateText("Title", rstCard, "REINICIAR SESSÃO?", 22, UIKitPalette.Champagne, TextAlignmentOptions.Left, FontStyles.Bold);
            SetAnchors(rTitle.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(32f, -28f), new Vector2(-64f, 34f), new Vector2(0.5f, 1f));
            ctrl.restartBodyText = CreateText("Body", rstCard, "Reiniciar a sessão atual sem alterar nem apagar os registos guardados?", 16, UIKitPalette.Parchment, TextAlignmentOptions.TopLeft);
            SetAnchors(ctrl.restartBodyText.rectTransform, new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), new Vector2(32f, 4f), new Vector2(-64f, 80f), new Vector2(0.5f, 0.5f));
            ctrl.restartCancelButton = CreateChamferButton("Btn_CancelarRst", rstCard, "Cancelar", 160f, 44f);
            SetAnchors((RectTransform)ctrl.restartCancelButton.transform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-210f, 28f), new Vector2(160f, 44f), new Vector2(1f, 0f));
            ctrl.restartConfirmButton = CreateChamferButton("Btn_ConfirmarRst", rstCard, "Reiniciar", 164f, 44f);
            SetAnchors((RectTransform)ctrl.restartConfirmButton.transform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-32f, 28f), new Vector2(164f, 44f), new Vector2(1f, 0f));

            // Modal Confirmar Sair para Main Menu
            ctrl.quitConfirmModal = CreateModalBackdrop("QuitConfirmModal", root, new Vector2(620f, 300f), out RectTransform qtCard);
            var qTitle = CreateText("Title", qtCard, "SAIR PARA O MENU PRINCIPAL?", 22, UIKitPalette.Champagne, TextAlignmentOptions.Left, FontStyles.Bold);
            SetAnchors(qTitle.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(32f, -28f), new Vector2(-64f, 34f), new Vector2(0.5f, 1f));
            ctrl.quitBodyText = CreateText("Body", qtCard, "Sair da sessão atual e regressar ao Menu Principal?", 16, UIKitPalette.Parchment, TextAlignmentOptions.TopLeft);
            SetAnchors(ctrl.quitBodyText.rectTransform, new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), new Vector2(32f, 4f), new Vector2(-64f, 84f), new Vector2(0.5f, 0.5f));
            ctrl.quitCancelButton = CreateChamferButton("Btn_CancelarQuit", qtCard, "Cancelar", 160f, 44f);
            SetAnchors((RectTransform)ctrl.quitCancelButton.transform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-216f, 28f), new Vector2(160f, 44f), new Vector2(1f, 0f));
            ctrl.quitConfirmButton = CreateChamferButton("Btn_ConfirmarQuit", qtCard, "Sair para Menu", 172f, 44f, isDanger: true);
            SetAnchors((RectTransform)ctrl.quitConfirmButton.transform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-32f, 28f), new Vector2(172f, 44f), new Vector2(1f, 0f));
        }
    }
}
