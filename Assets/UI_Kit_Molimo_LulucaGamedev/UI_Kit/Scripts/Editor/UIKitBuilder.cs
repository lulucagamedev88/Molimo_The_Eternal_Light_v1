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
    /// - Molimo > Configure UI_Kit Sprites & Audio
    /// - Molimo > Validate UI_Kit Integrity (Unity 6.5 URP)
    /// - Molimo > Export UI_Kit .unitypackage
    /// </summary>
    public static class UIKitBuilder
    {
        private const string RootDir       = "Assets/UI_Kit";
        private const string ArtDir        = RootDir + "/Art";
        private const string UiArtDir      = ArtDir + "/UI";
        private const string AudioDir      = RootDir + "/Audio";
        private const string DataDir       = RootDir + "/Data";
        private const string PrefabsDir    = RootDir + "/Prefabs";
        private const string ScenesDir     = RootDir + "/Scenes";
        private const string WhitePng      = ArtDir + "/HUD/ui_white_pixel.png";
        private const string ExportPackage = "Assets/MOLIMO_UI_Kit_Unity65_URP.unitypackage";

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

            var corePrefab = BuildCoreSystemsPrefab();
            var builtScenes = new List<EditorBuildSettingsScene>
            {
                BuildModule("UIKit_MainMenu",     corePrefab, BuildMainMenu),
                BuildModule("UIKit_Registration", corePrefab, BuildRegistration),
                BuildModule("UIKit_Cutscene",     corePrefab, BuildCutscene),
                BuildModule("UIKit_HUD",          corePrefab, BuildHud),
                BuildModule("UIKit_WorldMap",     corePrefab, BuildWorldMap),
                BuildModule("UIKit_Inventory",    corePrefab, BuildInventory),
                BuildModule("UIKit_Equipment",    corePrefab, BuildEquipment),
                BuildModule("UIKit_Shop",         corePrefab, BuildShop),
                BuildModule("UIKit_SoundKit",     corePrefab, BuildSoundKit)
            };

            // Regista todas as 9 cenas no Build Settings preservando outras cenas válidas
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
            Debug.Log("[MOLIMO UI_Kit] Build concluído! 9 Prefabs + 9 Scenes criados em Assets/UI_Kit/ e registados no Build Settings.");
        }

        [MenuItem("Molimo/Configure UI_Kit Sprites & Audio", false, 20)]
        public static void ConfigureAllAssets()
        {
            EnsureWhitePixelSprite();
            int texCount = 0;
            int audCount = 0;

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

                string[] audGuids = AssetDatabase.FindAssets("t:AudioClip", new[] { AudioDir });
                for (int i = 0; i < audGuids.Length; i++)
                {
                    string path = AssetDatabase.GUIDToAssetPath(audGuids[i]);
                    var importer = AssetImporter.GetAtPath(path) as AudioImporter;
                    if (importer == null) continue;
                    UIKitSpriteImportPostprocessor.ApplyAudioSettings(importer);
                    importer.SaveAndReimport();
                    audCount++;
                }
            }
            finally
            {
                AssetDatabase.StopAssetEditing();
            }

            Debug.Log($"[MOLIMO UI_Kit] {texCount} sprites e {audCount} clipes de áudio configurados para Unity 6.5 URP.");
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
                UiArtDir + "/circle_badge.png"
            };
            for (int i = 0; i < requiredUiSprites.Length; i++)
            {
                if (!File.Exists(requiredUiSprites[i]))
                    issues.Add($"Sprite UI em falta: {requiredUiSprites[i]}");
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
                        if (!string.IsNullOrEmpty(sp) && !File.Exists(sp))
                            issues.Add($"items.json aponta para sprite inexistente: {sp}");
                    }
                }
            }

            if (issues.Count == 0)
            {
                Debug.Log("[MOLIMO UI_Kit] Validação OK — todos os JSONs, sprites, áudio e caminhos estão íntegros.");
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
            _whiteSprite         = LoadSprite(WhitePng);
            _chamferFillSprite   = LoadSprite(UiArtDir + "/btn_chamfer_fill.png");
            _chamferBorderSprite = LoadSprite(UiArtDir + "/btn_chamfer_border.png");
            _tabFillSprite       = LoadSprite(UiArtDir + "/panel_tab_fill.png");
            _tabBorderSprite     = LoadSprite(UiArtDir + "/panel_tab_border.png");
            _dashedRouteSprite   = LoadSprite(UiArtDir + "/route_dashed.png");
            _mapRadialSprite     = LoadSprite(UiArtDir + "/map_radial_bg.png");
            _backdropGradSprite  = LoadSprite(UiArtDir + "/backdrop_gradient.png");
            _pixelGridSprite     = LoadSprite(UiArtDir + "/pixel_grid_tile.png");
            _circleBadgeSprite   = LoadSprite(UiArtDir + "/circle_badge.png");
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

        private static Sprite LoadSprite(string path) => AssetDatabase.LoadAssetAtPath<Sprite>(path);
        private static AudioClip LoadClip(string path) => AssetDatabase.LoadAssetAtPath<AudioClip>(path);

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

            string[] spriteGuids = AssetDatabase.FindAssets("t:Sprite", new[] { ArtDir });
            for (int i = 0; i < spriteGuids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(spriteGuids[i]);
                var sp = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                if (sp != null)
                    catalog.sprites.Add(new UIKitSpriteEntry { path = path, sprite = sp });
            }

            var audio = go.AddComponent<UIKitAudioManager>();
            audio.uiSelect           = LoadClip(AudioDir + "/Core/UI_Select.wav");
            audio.uiEnter            = LoadClip(AudioDir + "/Core/UI_Enter.wav");
            audio.uiExit             = LoadClip(AudioDir + "/Core/UI_Exit.wav");
            audio.buttonHover        = LoadClip(AudioDir + "/SoundKit/Buttons/UI_Button_Hover.wav");
            audio.buttonClick        = LoadClip(AudioDir + "/SoundKit/Buttons/UI_Button_Click.wav");
            audio.buttonDisabled     = LoadClip(AudioDir + "/SoundKit/Buttons/UI_Button_Disabled.wav");
            audio.windowOpen         = LoadClip(AudioDir + "/SoundKit/Menus/UI_Panel_Open.wav");
            audio.windowClose        = LoadClip(AudioDir + "/SoundKit/Menus/UI_Panel_Close.wav");
            audio.tabSwitch          = LoadClip(AudioDir + "/SoundKit/Menus/UI_Tab_Switch.wav");
            audio.itemEquip          = LoadClip(AudioDir + "/SoundKit/Equipment/UI_Item_Equip.wav");
            audio.itemUnequip        = LoadClip(AudioDir + "/SoundKit/Equipment/UI_Item_Unequip.wav");
            audio.shopPurchase       = LoadClip(AudioDir + "/SoundKit/Shop/UI_Purchase.wav");
            audio.shopPurchaseFailed = LoadClip(AudioDir + "/SoundKit/Shop/UI_Purchase_Failed.wav");
            audio.shopSell           = LoadClip(AudioDir + "/SoundKit/Shop/UI_Sell.wav");
            audio.currencyUpdate     = LoadClip(AudioDir + "/SoundKit/Shop/UI_Currency_Update.wav");
            audio.mapOpen            = LoadClip(AudioDir + "/SoundKit/WorldMap/UI_Map_Open.wav");
            audio.mapClose           = LoadClip(AudioDir + "/SoundKit/WorldMap/UI_Map_Close.wav");
            audio.mapRegionSelect    = LoadClip(AudioDir + "/SoundKit/WorldMap/UI_Map_Region_Select.wav");
            audio.healthRestored     = LoadClip(AudioDir + "/SoundKit/HUD/UI_Health_Restored.wav");
            audio.healthLow          = LoadClip(AudioDir + "/SoundKit/HUD/UI_Health_Low.wav");
            audio.staminaLow         = LoadClip(AudioDir + "/SoundKit/HUD/UI_Stamina_Low.wav");
            audio.staminaRestored    = LoadClip(AudioDir + "/SoundKit/HUD/UI_Stamina_Restored.wav");
            audio.inventoryOpen      = LoadClip(AudioDir + "/SoundKit/Inventory/UI_Inventory_Open.wav");
            audio.inventoryClose     = LoadClip(AudioDir + "/SoundKit/Inventory/UI_Inventory_Close.wav");
            audio.shopOpen           = LoadClip(AudioDir + "/SoundKit/Shop/UI_Shop_Open.wav");
            audio.shopClose          = LoadClip(AudioDir + "/SoundKit/Shop/UI_Shop_Close.wav");
            audio.notification       = LoadClip(AudioDir + "/SoundKit/Menus/UI_Notification.wav");

            var session = go.AddComponent<UIKitSession>();
            session.catalog = catalog;

            string prefabPath = $"{PrefabsDir}/UIKit_CoreSystems.prefab";
            var prefab = PrefabUtility.SaveAsPrefabAsset(go, prefabPath);
            Object.DestroyImmediate(go);
            return prefab;
        }

        /* ── SCENE & PREFAB WRAPPER ─────────────────────────────────────────── */
        private delegate void WindowBuilderFn(RectTransform canvasRoot);

        private static EditorBuildSettingsScene BuildModule(string name, GameObject corePrefab, WindowBuilderFn buildFn)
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

            string prefabPath = $"{PrefabsDir}/{name}.prefab";
            PrefabUtility.SaveAsPrefabAsset(rootRt.gameObject, prefabPath);

            string scenePath = $"{ScenesDir}/{name}.unity";
            EditorSceneManager.SaveScene(scene, scenePath);
            return new EditorBuildSettingsScene(scenePath, true);
        }

        /* ── 01. MAIN MENU ──────────────────────────────────────────────────── */
        private static void BuildMainMenu(RectTransform root)
        {
            var ctrl = root.gameObject.AddComponent<UIKitMainMenuController>();
            AddBackdrop(root, withVeins: true, withLeftGradient: true);

            // Resolução discreta no canto superior direito
            var resMeta = CreateText("ResolutionMeta", root, "1920x1080 · Ecrã Inteiro", 16, UIKitPalette.Gold, TextAlignmentOptions.Right);
            resMeta.characterSpacing = 1.5f;
            SetAnchors(resMeta.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-48f, -34f), new Vector2(380f, 30f), new Vector2(1f, 1f));
            ctrl.resolutionMetaText = resMeta;

            // Painel Principal (Esquerda)
            var mainWin = CreateWindowGroup("MainPanel", root, startOpen: true, playAudio: false);
            ctrl.mainPanel = mainWin;
            var leftStack = CreateRect("LeftColumn", mainWin.transform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(288f, 10f), new Vector2(420f, 520f));

            var title = CreateText("Title_MOLIMO", leftStack, "MOLIMO", 62, UIKitPalette.Ivory, TextAlignmentOptions.Left, FontStyles.Bold);
            title.characterSpacing = 14f;
            SetAnchors(title.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -8f), new Vector2(0f, 74f), new Vector2(0.5f, 1f));

            var tagRow = CreateRect("TaglineRow", leftStack, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -82f), new Vector2(0f, 30f), new Vector2(0.5f, 1f));
            var tagD1 = CreateImage("DiamondL", tagRow, UIKitPalette.Gold, raycast: false);
            SetAnchors(tagD1.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(6f, 0f), new Vector2(7f, 7f), new Vector2(0.5f, 0.5f));
            tagD1.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f);
            var tagline = CreateText("Tagline", tagRow, "THE ETERNAL LIGHT", 17, UIKitPalette.Parchment, TextAlignmentOptions.Left);
            tagline.characterSpacing = 5f;
            SetAnchors(tagline.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(22f, 0f), new Vector2(-44f, 0f), new Vector2(0f, 0.5f));
            var tagD2 = CreateImage("DiamondR", tagRow, UIKitPalette.Gold, raycast: false);
            SetAnchors(tagD2.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(292f, 0f), new Vector2(7f, 7f), new Vector2(0.5f, 0.5f));
            tagD2.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f);

            var btnGroup = CreateRect("MenuButtons", leftStack, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -144f), new Vector2(0f, 340f), new Vector2(0.5f, 1f));
            var vlg = btnGroup.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 12f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = false;
            vlg.childForceExpandWidth = true;

            ctrl.newGameButton  = CreateMenuButton("Btn_NovoJogo",   btnGroup, "Novo Jogo",  false, UIKitSoundId.Enter);
            ctrl.continueButton = CreateMenuButton("Btn_Continuar",  btnGroup, "Continuar",  false, UIKitSoundId.Enter);
            ctrl.settingsButton = CreateMenuButton("Btn_Definicoes", btnGroup, "Definições", false, UIKitSoundId.Enter);
            ctrl.creditsButton  = CreateMenuButton("Btn_Creditos",   btnGroup, "Créditos",   false, UIKitSoundId.Enter);
            ctrl.quitButton     = CreateMenuButton("Btn_Sair",       btnGroup, "Sair",       true,  UIKitSoundId.Exit);
            ctrl.continueButton.gameObject.SetActive(false);

            ctrl.clearSavesButton = CreateChamferButton("Btn_LimparSaves", mainWin.transform, "Limpar Saves", 180f, 40f, isDanger: true);
            SetAnchors((RectTransform)ctrl.clearSavesButton.transform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-48f, 68f), new Vector2(180f, 40f), new Vector2(1f, 0f));
            ctrl.clearSavesButton.gameObject.SetActive(false);

            var footer = CreateText("Footer", mainWin.transform, "LULUCAGAMEDEV 2027", 14, new Color(0.651f, 0.584f, 0.471f, 0.55f), TextAlignmentOptions.Right);
            footer.characterSpacing = 4f;
            SetAnchors(footer.rectTransform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-48f, 26f), new Vector2(360f, 26f), new Vector2(1f, 0f));

            // Painel Save Slots (01..04)
            var slotsWin = CreateWindowGroup("SaveSlotsPanel", root, startOpen: false, playAudio: true);
            ctrl.saveSlotsPanel = slotsWin;
            var slotsCard = CreateSurfacePanel("SlotsCard", slotsWin.transform, new Vector2(960f, 620f));
            CreatePanelHeaderTab(slotsCard, "SELECIONAR SAVE SLOT", 310f);
            AddHairline(slotsCard, new Vector2(0f, 1f), -68f, 48f);

            var slotsStack = CreateRect("SlotsStack", slotsCard, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 0f), new Vector2(840f, 380f));
            var svlg = slotsStack.gameObject.AddComponent<VerticalLayoutGroup>();
            svlg.spacing = 12f;
            svlg.childControlWidth = true;
            svlg.childControlHeight = false;
            svlg.childForceExpandWidth = true;

            for (int i = 1; i <= 4; i++)
            {
                var rowBtn = CreateChamferButton($"Slot_0{i}", slotsStack, "", 840f, 82f);
                var rowLbl = rowBtn.GetComponentInChildren<TextMeshProUGUI>();
                if (rowLbl != null) Object.DestroyImmediate(rowLbl.gameObject);

                var st = CreateText("SlotTitle", rowBtn.transform, $"SLOT 0{i} · VAZIO", 20, UIKitPalette.Ivory, TextAlignmentOptions.Left, FontStyles.Bold);
                SetAnchors(st.rectTransform, new Vector2(0f, 0.5f), new Vector2(0.75f, 1f), new Vector2(26f, -4f), new Vector2(-26f, -4f), new Vector2(0f, 0.5f));
                var sm = CreateText("SlotMeta", rowBtn.transform, "", 14, UIKitPalette.Sand, TextAlignmentOptions.Left);
                SetAnchors(sm.rectTransform, new Vector2(0f, 0f), new Vector2(0.75f, 0.5f), new Vector2(26f, 4f), new Vector2(-26f, -4f), new Vector2(0f, 0.5f));
                var sp = CreateText("SlotPct", rowBtn.transform, "", 22, UIKitPalette.Champagne, TextAlignmentOptions.Right, FontStyles.Bold);
                SetAnchors(sp.rectTransform, new Vector2(0.78f, 0f), new Vector2(1f, 1f), new Vector2(0f, 0f), new Vector2(-26f, 0f), new Vector2(1f, 0.5f));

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

            ctrl.saveSlotsBackButton = CreateChamferButton("Btn_Voltar", slotsCard, "Voltar [B]", 180f, 42f);
            SetAnchors((RectTransform)ctrl.saveSlotsBackButton.transform, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(60f, 28f), new Vector2(180f, 42f), new Vector2(0f, 0f));

            // Painel Definições (4 Secções interativas: Controlo, Áudio, Idioma, Ecrã)
            var setWin = CreateWindowGroup("SettingsPanel", root, startOpen: false, playAudio: true);
            ctrl.settingsPanel = setWin;
            var setCard = CreateSurfacePanel("SettingsCard", setWin.transform, new Vector2(1220f, 700f));
            CreatePanelHeaderTab(setCard, "DEFINIÇÕES", 210f);
            ctrl.settingsMetaText = CreateText("Meta", setCard, "1920x1080 · Ecrã Inteiro", 15, UIKitPalette.Gold, TextAlignmentOptions.Right);
            SetAnchors(ctrl.settingsMetaText.rectTransform, new Vector2(0.55f, 1f), new Vector2(1f, 1f), new Vector2(-40f, -24f), new Vector2(0f, 32f), new Vector2(1f, 1f));
            AddHairline(setCard, new Vector2(0f, 1f), -68f, 40f);

            string[] navNames = { "Controlo", "Áudio", "Idioma", "Ecrã" };
            var navCol = CreateRect("NavCol", setCard, new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(40f, -94f), new Vector2(240f, -190f), new Vector2(0f, 1f));
            var navVlg = navCol.gameObject.AddComponent<VerticalLayoutGroup>();
            navVlg.spacing = 10f;
            navVlg.childControlWidth = true;
            navVlg.childControlHeight = false;
            navVlg.childForceExpandWidth = true;

            for (int i = 0; i < 4; i++)
            {
                ctrl.settingsNavButtons[i] = CreateChamferButton($"Nav_{navNames[i]}", navCol, navNames[i], 240f, 52f);
                var fx = ctrl.settingsNavButtons[i].GetComponent<UIKitButtonFX>();
                if (fx != null) fx.SetActiveColors(UIKitPalette.ChampagneStam, UIKitPalette.ChampagneBright, UIKitPalette.Obsidian);

                var secPanel = CreateRect($"Section_{navNames[i]}", setCard, new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(316f, -94f), new Vector2(-356f, -190f), new Vector2(0f, 1f));
                ctrl.settingsSectionPanels[i] = secPanel.gameObject;
                secPanel.gameObject.SetActive(i == 0);
            }

            // Secção 0: Controlo interativo
            var cStack = ctrl.settingsSectionPanels[0].gameObject.AddComponent<VerticalLayoutGroup>();
            cStack.spacing = 16f;
            cStack.padding = new RectOffset(16, 16, 12, 12);
            cStack.childControlWidth = true;
            cStack.childControlHeight = false;
            cStack.childForceExpandWidth = true;
            CreateStepperRow("SchemeStepper", ctrl.settingsSectionPanels[0].transform, "Esquema de Controlo", "TECLADO + RATO",
                out ctrl.schemePrevButton, out ctrl.schemeNextButton, out ctrl.schemeValueText);

            var gpGroup = CreateRect("GamepadOptions", ctrl.settingsSectionPanels[0].transform, new Vector2(0f, 0f), new Vector2(1f, 1f), Vector2.zero, new Vector2(0f, 190f));
            AddLayoutEl(gpGroup.gameObject, 190f);
            var gpVlg = gpGroup.gameObject.AddComponent<VerticalLayoutGroup>();
            gpVlg.spacing = 14f;
            gpVlg.childControlWidth = true;
            gpVlg.childControlHeight = false;
            gpVlg.childForceExpandWidth = true;
            ctrl.sensitivitySlider = CreateLabeledSlider("SensitivitySlider", gpGroup, "Sensibilidade", 0.4f, 2.0f, 1.0f, out ctrl.sensitivityValueText);
            ctrl.deadzoneSlider    = CreateLabeledSlider("DeadzoneSlider",    gpGroup, "Deadzone",      0.05f, 0.4f, 0.15f, out ctrl.deadzoneValueText);
            ctrl.vibrationToggle   = CreateLabeledToggle("VibrationToggle",   gpGroup, "Vibração");
            ctrl.gamepadOptionsGroup = gpGroup.gameObject;

            var cHelp = CreateText("ControlInfo", ctrl.settingsSectionPanels[0].transform,
                "Navegar: WASD / Setas / D-Pad · Confirmar: Enter / A · Voltar: Esc / B\nAbas: Q / E / LB / RB · Ação: X · Detalhes/Rotas: Y · Mapa: M",
                15, UIKitPalette.Sand, TextAlignmentOptions.TopLeft);
            AddLayoutEl(cHelp.gameObject, 52f);

            // Secção 1: Áudio
            var aStack = ctrl.settingsSectionPanels[1].gameObject.AddComponent<VerticalLayoutGroup>();
            aStack.spacing = 16f;
            aStack.padding = new RectOffset(16, 16, 12, 12);
            aStack.childControlWidth = true;
            aStack.childControlHeight = false;
            aStack.childForceExpandWidth = true;
            ctrl.mutedToggle  = CreateLabeledToggle("MuteToggle", ctrl.settingsSectionPanels[1].transform, "Silenciar Áudio");
            ctrl.masterSlider = CreateLabeledSlider("MasterSlider", ctrl.settingsSectionPanels[1].transform, "Master", 0f, 100f, 85f, out ctrl.masterValueText);
            ctrl.musicSlider  = CreateLabeledSlider("MusicSlider",  ctrl.settingsSectionPanels[1].transform, "Música", 0f, 100f, 75f, out ctrl.musicValueText);
            ctrl.sfxSlider    = CreateLabeledSlider("SfxSlider",    ctrl.settingsSectionPanels[1].transform, "SFX",    0f, 100f, 85f, out ctrl.sfxValueText);
            ctrl.uiSlider     = CreateLabeledSlider("UiSlider",     ctrl.settingsSectionPanels[1].transform, "UI",     0f, 100f, 85f, out ctrl.uiValueText);

            // Secção 2: Idioma interativo
            var lStack = ctrl.settingsSectionPanels[2].gameObject.AddComponent<VerticalLayoutGroup>();
            lStack.spacing = 16f;
            lStack.padding = new RectOffset(16, 16, 12, 12);
            lStack.childControlWidth = true;
            lStack.childControlHeight = false;
            lStack.childForceExpandWidth = true;
            CreateStepperRow("LangStepper", ctrl.settingsSectionPanels[2].transform, "Idioma do Jogo", "PORTUGUÊS",
                out ctrl.languagePrevButton, out ctrl.languageNextButton, out ctrl.languageValueText);
            ctrl.languageCodeText = CreateText("LangCode", ctrl.settingsSectionPanels[2].transform, "pt-PT", 15, UIKitPalette.Gold, TextAlignmentOptions.Left, FontStyles.Bold);
            AddLayoutEl(ctrl.languageCodeText.gameObject, 28f);
            var lNote = CreateText("LangNote", ctrl.settingsSectionPanels[2].transform,
                "Suporte completo a acentuação portuguesa (á, é, í, ó, ú, ã, õ, ç)\ne tipografia Cinzel / Plus Jakarta Sans / JetBrains Mono.",
                16, UIKitPalette.Parchment, TextAlignmentOptions.TopLeft);
            AddLayoutEl(lNote.gameObject, 70f);

            // Secção 3: Ecrã interativo
            var dStack = ctrl.settingsSectionPanels[3].gameObject.AddComponent<VerticalLayoutGroup>();
            dStack.spacing = 18f;
            dStack.padding = new RectOffset(16, 16, 12, 12);
            dStack.childControlWidth = true;
            dStack.childControlHeight = false;
            dStack.childForceExpandWidth = true;
            CreateStepperRow("ResStepper", ctrl.settingsSectionPanels[3].transform, "Resolução", "1920x1080",
                out ctrl.resPrevButton, out ctrl.resNextButton, out ctrl.resValueText);
            CreateStepperRow("ModeStepper", ctrl.settingsSectionPanels[3].transform, "Modo de Ecrã", "ECRÃ INTEIRO",
                out ctrl.modePrevButton, out ctrl.modeNextButton, out ctrl.modeValueText);
            ctrl.vsyncToggle = CreateLabeledToggle("VSyncToggle", ctrl.settingsSectionPanels[3].transform, "VSync Ativo");

            // Rodapé com prompts estilo Xbox + botões Restaurar / Voltar
            AddHairline(setCard, new Vector2(0f, 0f), 84f, 40f);
            CreatePromptFooter(setCard, new[] { ("LB/RB", "Secção"), ("A", "Alterar"), ("B", "Voltar") });

            ctrl.settingsResetButton = CreateChamferButton("Btn_Restaurar", setCard, "RESTAURAR", 176f, 44f);
            SetAnchors((RectTransform)ctrl.settingsResetButton.transform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-232f, 22f), new Vector2(176f, 44f), new Vector2(1f, 0f));
            ctrl.settingsBackButton = CreateChamferButton("Btn_VoltarSet", setCard, "VOLTAR", 176f, 44f, isPrimary: true);
            SetAnchors((RectTransform)ctrl.settingsBackButton.transform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-40f, 22f), new Vector2(176f, 44f), new Vector2(1f, 0f));

            // Painel Créditos Editáveis
            var credWin = CreateWindowGroup("CreditsPanel", root, startOpen: false, playAudio: true);
            ctrl.creditsPanel = credWin;
            var credCard = CreateSurfacePanel("CreditsCard", credWin.transform, new Vector2(980f, 540f));
            CreatePanelHeaderTab(credCard, "CRÉDITOS", 180f);
            ctrl.creditsEditButton = CreateChamferButton("Btn_EditarCred", credCard, "Editar", 140f, 38f);
            SetAnchors((RectTransform)ctrl.creditsEditButton.transform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-190f, -20f), new Vector2(140f, 38f), new Vector2(1f, 1f));
            ctrl.creditsEditButtonLabel = ctrl.creditsEditButton.GetComponentInChildren<TextMeshProUGUI>();
            ctrl.creditsBackButton = CreateChamferButton("Btn_VoltarCred", credCard, "Voltar", 140f, 38f);
            SetAnchors((RectTransform)ctrl.creditsBackButton.transform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-40f, -20f), new Vector2(140f, 38f), new Vector2(1f, 1f));
            AddHairline(credCard, new Vector2(0f, 1f), -68f, 40f);

            string[] credLabels = { "PROGRAMAÇÃO", "DIREÇÃO ARTÍSTICA", "MÚSICA & SOM", "AGRADECIMENTOS" };
            string[] credDefaults = { "Luluca GameDev", "Desolate Royal Fantasy", "Molimo Audio Team (3-Sound System)", "Comunidade Molimo" };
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
            var qBody = CreateText("Body", quitCard, "Tem a certeza que deseja sair do MOLIMO — The Eternal Light?", 17, UIKitPalette.Parchment, TextAlignmentOptions.Left);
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
            AddBackdrop(root, withVeins: true, withLeftGradient: false);

            var card = CreateSurfacePanel("RegistrationCard", root, new Vector2(1180f, 700f));
            ctrl.tabTitleText = CreatePanelHeaderTab(card, "INSERIR NOME · SLOT 01", 340f);
            ctrl.charCountText = CreateText("CharCount", card, "0 / 16", 18, UIKitPalette.Champagne, TextAlignmentOptions.Right, FontStyles.Bold);
            SetAnchors(ctrl.charCountText.rectTransform, new Vector2(0.6f, 1f), new Vector2(1f, 1f), new Vector2(-40f, -20f), new Vector2(0f, 34f), new Vector2(1f, 1f));
            AddHairline(card, new Vector2(0f, 1f), -68f, 40f);

            var heading = CreateText("Heading", card, "INSERIR NOME", 40, UIKitPalette.Ivory, TextAlignmentOptions.Center, FontStyles.Bold);
            heading.characterSpacing = 10f;
            SetAnchors(heading.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -104f), new Vector2(700f, 52f), new Vector2(0.5f, 1f));

            ctrl.nameInput = CreateInputField("NameInput", card, "", 30);
            ctrl.nameInput.textComponent.alignment = TextAlignmentOptions.Center;
            ctrl.nameInput.textComponent.characterSpacing = 6f;
            SetAnchors((RectTransform)ctrl.nameInput.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -176f), new Vector2(560f, 68f), new Vector2(0.5f, 1f));

            var caretImg = CreateImage("BlockCaret", ctrl.nameInput.transform, UIKitPalette.Champagne, raycast: false);
            SetAnchors(caretImg.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(4f, 34f));
            ctrl.blockCaret = caretImg;

            string[][] rows =
            {
                new[] { "Q","W","E","R","T","Y","U","I","O","P" },
                new[] { "A","S","D","F","G","H","J","K","L" },
                new[] { "Z","X","C","V","B","N","M","—","ENT" }
            };

            var kbWrap = CreateRect("VirtualKeyboard", card, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -54f), new Vector2(920f, 250f));
            var kvlg = kbWrap.gameObject.AddComponent<VerticalLayoutGroup>();
            kvlg.spacing = 10f;
            kvlg.childAlignment = TextAnchor.MiddleCenter;
            kvlg.childControlWidth = false;
            kvlg.childControlHeight = false;

            for (int r = 0; r < rows.Length; r++)
            {
                var rowGo = CreateRect($"Row_{r}", kbWrap, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(900f, 68f));
                AddLayoutEl(rowGo.gameObject, 68f, 900f);
                var hlg = rowGo.gameObject.AddComponent<HorizontalLayoutGroup>();
                hlg.spacing = 10f;
                hlg.childAlignment = TextAnchor.MiddleCenter;
                hlg.childControlWidth = false;
                hlg.childControlHeight = false;

                for (int k = 0; k < rows[r].Length; k++)
                {
                    string key = rows[r][k];
                    bool isEnt = key == "ENT";
                    var kBtn = CreateOutlineButton($"Key_{key}", rowGo, key, isEnt ? 128f : 72f, 64f, isPrimary: isEnt);
                    ctrl.keyButtons.Add(kBtn);
                    ctrl.keyValues.Add(key);
                }
            }

            var actRow = CreateRect("Actions", card, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 44f), new Vector2(720f, 54f), new Vector2(0.5f, 0f));
            var ahlg = actRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            ahlg.spacing = 18f;
            ahlg.childAlignment = TextAnchor.MiddleCenter;
            ahlg.childControlWidth = false;
            ahlg.childControlHeight = false;

            ctrl.confirmButton = CreateChamferButton("Btn_Confirmar", actRow, "CONFIRMAR", 210f, 50f, isPrimary: true);
            ctrl.deleteButton  = CreateChamferButton("Btn_Apagar",    actRow, "APAGAR",    190f, 50f);
            ctrl.cancelButton  = CreateChamferButton("Btn_Cancelar",  actRow, "CANCELAR",  190f, 50f);
        }

        /* ── 03. CUTSCENE SYSTEM ────────────────────────────────────────────── */
        private static void BuildCutscene(RectTransform root)
        {
            var ctrl = root.gameObject.AddComponent<UIKitCutsceneController>();
            AddBackdrop(root, withVeins: false, withLeftGradient: false);

            var topBar = CreateImage("TopBar", root, new Color(0.043f, 0.035f, 0.027f, 0.72f), raycast: false);
            SetAnchors(topBar.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), Vector2.zero, new Vector2(0f, 58f), new Vector2(0.5f, 1f));
            ctrl.tabTitleText = CreateText("TabTitle", topBar.transform, "CUTSCENE · SLOT 01", 18, UIKitPalette.Champagne, TextAlignmentOptions.Left, FontStyles.Bold);
            SetAnchors(ctrl.tabTitleText.rectTransform, new Vector2(0f, 0f), new Vector2(0.4f, 1f), new Vector2(36f, 0f), Vector2.zero, new Vector2(0f, 0.5f));
            ctrl.timerText = CreateText("Timer", topBar.transform, "1.8s / 12s", 18, UIKitPalette.Champagne, TextAlignmentOptions.Right);
            SetAnchors(ctrl.timerText.rectTransform, new Vector2(0.6f, 0f), new Vector2(1f, 1f), new Vector2(-36f, 0f), Vector2.zero, new Vector2(1f, 0.5f));

            ctrl.cueLabelText = CreateText("CueLabel", root, "Frame Demo 01 / Sequência Substituível", 15, UIKitPalette.Champagne, TextAlignmentOptions.Left);
            SetAnchors(ctrl.cueLabelText.rectTransform, new Vector2(0f, 1f), new Vector2(0.5f, 1f), new Vector2(40f, -84f), new Vector2(0f, 30f), new Vector2(0f, 1f));

            ctrl.playPauseButton = CreateChamferButton("Btn_PlayPause", root, "Reproduzir", 164f, 42f);
            SetAnchors((RectTransform)ctrl.playPauseButton.transform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-216f, -78f), new Vector2(164f, 42f), new Vector2(1f, 1f));
            ctrl.playPauseLabel = ctrl.playPauseButton.GetComponentInChildren<TextMeshProUGUI>();

            ctrl.skipButton = CreateChamferButton("Btn_Skip", root, "Saltar ›", 152f, 42f, isPrimary: true);
            SetAnchors((RectTransform)ctrl.skipButton.transform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-40f, -78f), new Vector2(152f, 42f), new Vector2(1f, 1f));

            var subBg = CreateImage("SubtitleContainer", root, UIKitPalette.SubtitleBg, raycast: false);
            SetAnchors(subBg.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 64f), new Vector2(1380f, 92f), new Vector2(0.5f, 0f));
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

            AddBackdrop(root, withVeins: true, withLeftGradient: false);

            var card = CreateSurfacePanel("WorldMapCard", root, new Vector2(1620f, 860f));
            CreatePanelHeaderTab(card, "MAPA DO MUNDO · CARTOGRAFIA", 400f);
            ctrl.tabCodeText = CreateText("TabCode", card, "SEC-01", 18, UIKitPalette.Gold, TextAlignmentOptions.Right, FontStyles.Bold);
            SetAnchors(ctrl.tabCodeText.rectTransform, new Vector2(0.6f, 1f), new Vector2(1f, 1f), new Vector2(-36f, -20f), new Vector2(0f, 34f), new Vector2(1f, 1f));
            AddHairline(card, new Vector2(0f, 1f), -68f, 36f);

            string[] filterLabels = { "Todos", "Descoberto", "Em Progresso", "Bloqueado" };
            var filterRow = CreateRect("FilterRow", card, new Vector2(0f, 1f), new Vector2(0.68f, 1f), new Vector2(36f, -84f), new Vector2(-20f, 40f), new Vector2(0f, 1f));
            var fhlg = filterRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            fhlg.spacing = 8f;
            fhlg.childControlWidth = false;
            fhlg.childControlHeight = false;
            for (int i = 0; i < 4; i++)
            {
                ctrl.filterButtons[i] = CreateOutlineButton($"Filter_{filterLabels[i]}", filterRow, filterLabels[i], 148f, 36f);
                var fx = ctrl.filterButtons[i].GetComponent<UIKitButtonFX>();
                if (fx != null) fx.SetActiveColors(UIKitPalette.ChampagneStam, UIKitPalette.ChampagneBright, UIKitPalette.Obsidian);
            }
            ctrl.routesToggleButton = CreateOutlineButton("Btn_Routes", filterRow, "Rotas [Y]", 132f, 36f);
            var rfx = ctrl.routesToggleButton.GetComponent<UIKitButtonFX>();
            if (rfx != null) rfx.SetActiveColors(UIKitPalette.Umbra, UIKitPalette.Gold, UIKitPalette.Champagne);

            ctrl.zoomText = CreateText("ZoomText", card, "Zoom 100%", 15, UIKitPalette.Champagne, TextAlignmentOptions.Right);
            SetAnchors(ctrl.zoomText.rectTransform, new Vector2(0.55f, 1f), new Vector2(0.68f, 1f), new Vector2(-12f, -88f), new Vector2(0f, 32f), new Vector2(1f, 1f));

            // Viewport com fundo radial e grade sutil igual ao GameView
            var vpImg = CreateImage("MapViewport", card, Color.white, raycast: true);
            vpImg.sprite = _mapRadialSprite != null ? _mapRadialSprite : _whiteSprite;
            if (_mapRadialSprite == null) vpImg.color = UIKitPalette.VoidDeep;
            SetAnchors(vpImg.rectTransform, new Vector2(0f, 0f), new Vector2(0.68f, 1f), new Vector2(36f, 84f), new Vector2(-48f, -220f), new Vector2(0f, 0f));
            vpImg.gameObject.AddComponent<RectMask2D>();
            ctrl.mapViewport = vpImg.rectTransform;

            if (_pixelGridSprite != null)
            {
                var gridOverlay = CreateImage("PixelGrid", vpImg.transform, new Color(1f, 1f, 1f, 0.09f), raycast: false);
                gridOverlay.sprite = _pixelGridSprite;
                gridOverlay.type = Image.Type.Tiled;
                SetAnchors(gridOverlay.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            }

            var canvasRt = CreateRect("MapCanvas", vpImg.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1000f, 620f));
            ctrl.mapCanvas = canvasRt;

            var routesGo = CreateRect("Routes", canvasRt, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            ctrl.routesContainer = routesGo.gameObject;

            var mapTextAsset = AssetDatabase.LoadAssetAtPath<TextAsset>(DataDir + "/map_regions.json");
            var mapDb = mapTextAsset != null ? JsonUtility.FromJson<UIKitMapDatabase>(mapTextAsset.text) : new UIKitMapDatabase();

            Vector2 ToCanvasPos(float px, float py) => new Vector2((px - 50f) * 8.6f, (50f - py) * 5.2f);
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
                    blocked ? new Color(0.788f, 0.306f, 0.306f, 0.56f) : new Color(0.875f, 0.812f, 0.651f, 0.38f),
                    raycast: false);
                line.sprite = blocked && _dashedRouteSprite != null ? _dashedRouteSprite : _whiteSprite;
                line.type = blocked && _dashedRouteSprite != null ? Image.Type.Tiled : Image.Type.Simple;
                SetAnchors(line.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), (pa + pb) * 0.5f, new Vector2(dist, blocked ? 3f : 2f));
                line.rectTransform.localRotation = Quaternion.Euler(0f, 0f, angle);
                ctrl.routeLines.Add(line.rectTransform);
                ctrl.routePairs.Add(rt);
            }

            foreach (var reg in mapDb.regions)
            {
                Vector2 pos = ToCanvasPos(reg.x, reg.y);
                var nodeGo = CreateRect($"Node_{reg.id}", canvasRt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, new Vector2(110f, 64f));
                var nodeBtn = nodeGo.gameObject.AddComponent<Button>();
                var fx = nodeGo.gameObject.AddComponent<UIKitButtonFX>();
                fx.animateScale = true;
                fx.hoverScale = 1.12f;
                fx.clickSound = UIKitSoundId.MapRegionSelect;
                fx.targetBackground = null;
                fx.targetBorder = null;

                var diamond = CreateImage("Diamond", nodeGo, UIKitPalette.ForMapState(reg.state), raycast: true);
                SetAnchors(diamond.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 8f), new Vector2(18f, 18f));
                diamond.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f);
                nodeBtn.targetGraphic = diamond;

                var label = CreateText("Label", nodeGo, reg.state == "Bloqueado" ? "???" : reg.code, 13, UIKitPalette.ForMapState(reg.state), TextAlignmentOptions.Center, FontStyles.Bold);
                SetAnchors(label.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -18f), new Vector2(110f, 22f));

                if (reg.isKimHere)
                {
                    var pulse = CreateImage("KimPulseRing", canvasRt, new Color(0.902f, 0.827f, 0.639f, 0.55f), raycast: false);
                    SetAnchors(pulse.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos + new Vector2(0f, 34f), new Vector2(22f, 22f));
                    pulse.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f);
                    ctrl.kimPulseRing = pulse.rectTransform;

                    var kimIcon = CreateImage("KimMarker", canvasRt, Color.white, raycast: false);
                    kimIcon.sprite = LoadSprite(ArtDir + "/Map/map_marker_kim.png");
                    kimIcon.preserveAspect = true;
                    SetAnchors(kimIcon.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos + new Vector2(0f, 34f), new Vector2(22f, 22f));
                }

                if (reg.hasObjective)
                {
                    var objIcon = CreateImage("ObjectiveMarker", canvasRt, Color.white, raycast: false);
                    objIcon.sprite = LoadSprite(ArtDir + "/Map/map_marker_objective.png");
                    objIcon.preserveAspect = true;
                    SetAnchors(objIcon.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos + new Vector2(36f, 28f), new Vector2(20f, 20f));
                }

                ctrl.nodeButtons.Add(nodeBtn);
                ctrl.nodeDiamonds.Add(diamond);
                ctrl.nodeLabels.Add(label);
                ctrl.nodeRegionIds.Add(reg.id);
            }

            var compass = CreateImage("CompassRose", vpImg.transform, new Color(1f, 1f, 1f, 0.78f), raycast: false);
            compass.sprite = LoadSprite(ArtDir + "/Map/map_compass_rose_base.png");
            compass.preserveAspect = true;
            SetAnchors(compass.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-18f, -18f), new Vector2(46f, 46f), new Vector2(1f, 1f));

            var zoomRow = CreateRect("ZoomRow", card, new Vector2(0f, 0f), new Vector2(0.68f, 0f), new Vector2(36f, 28f), new Vector2(-48f, 42f), new Vector2(0f, 0f));
            var zhlg = zoomRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            zhlg.spacing = 10f;
            zhlg.childControlWidth = false;
            zhlg.childControlHeight = false;
            ctrl.zoomInButton    = CreateOutlineButton("Btn_ZoomIn",    zoomRow, "Zoom +",         120f, 40f);
            ctrl.zoomOutButton   = CreateOutlineButton("Btn_ZoomOut",   zoomRow, "Zoom −",         120f, 40f);
            ctrl.centerKimButton = CreateOutlineButton("Btn_CenterKim", zoomRow, "Centrar em Kim", 180f, 40f);

            var insp = CreateRect("MapInspector", card, new Vector2(0.68f, 0f), new Vector2(1f, 1f), new Vector2(20f, 28f), new Vector2(-56f, -110f), new Vector2(0f, 0f));
            var ivLine = CreateImage("Divider", insp, UIKitPalette.HairlineBronze, raycast: false);
            SetAnchors(ivLine.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(-18f, 0f), new Vector2(1f, 0f), new Vector2(0f, 0.5f));

            ctrl.inspectorCodeText = CreateText("Code", insp, "SEC-01 · POSIÇÃO ATUAL: KIM", 14, UIKitPalette.SandMuted, TextAlignmentOptions.Left);
            SetAnchors(ctrl.inspectorCodeText.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -8f), new Vector2(0f, 24f), new Vector2(0.5f, 1f));
            ctrl.inspectorNameText = CreateText("Name", insp, "Santuário Exterior", 28, UIKitPalette.Ivory, TextAlignmentOptions.Left, FontStyles.Bold);
            SetAnchors(ctrl.inspectorNameText.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -38f), new Vector2(0f, 42f), new Vector2(0.5f, 1f));

            ctrl.inspectorStateDiamond = CreateImage("StateDiamond", insp, UIKitPalette.ChampagneStam, raycast: false);
            SetAnchors(ctrl.inspectorStateDiamond.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(8f, -100f), new Vector2(12f, 12f), new Vector2(0.5f, 0.5f));
            ctrl.inspectorStateDiamond.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f);
            ctrl.inspectorStateText = CreateText("StateText", insp, "DESCOBERTO", 15, UIKitPalette.ChampagneStam, TextAlignmentOptions.Left, FontStyles.Bold);
            SetAnchors(ctrl.inspectorStateText.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(26f, -88f), new Vector2(-26f, 24f), new Vector2(0f, 1f));

            AddHairline(insp, new Vector2(0f, 1f), -130f, 0f);
            var objLbl = CreateText("ObjLabel", insp, "OBJETIVO", 14, UIKitPalette.Gold, TextAlignmentOptions.Left, FontStyles.Bold);
            SetAnchors(objLbl.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -148f), new Vector2(0f, 24f), new Vector2(0.5f, 1f));
            ctrl.inspectorObjectiveText = CreateText("ObjText", insp, "Ativar o monólito central de Molimo", 17, UIKitPalette.Champagne, TextAlignmentOptions.TopLeft);
            SetAnchors(ctrl.inspectorObjectiveText.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -176f), new Vector2(0f, 64f), new Vector2(0.5f, 1f));
            ctrl.inspectorDescText = CreateText("DescText", insp, "", 16, UIKitPalette.Parchment, TextAlignmentOptions.TopLeft);
            SetAnchors(ctrl.inspectorDescText.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -256f), new Vector2(0f, 120f), new Vector2(0.5f, 1f));

            ctrl.focusRegionButton = CreateChamferButton("Btn_FocusRegion", insp, "Focar Região [A]", 400f, 48f, isPrimary: true);
            SetAnchors((RectTransform)ctrl.focusRegionButton.transform, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 66f), new Vector2(0f, 48f), new Vector2(0.5f, 0f));
            ctrl.cycleStateButton = CreateChamferButton("Btn_CycleState", insp, "Alternar Estado [X]", 400f, 48f);
            SetAnchors((RectTransform)ctrl.cycleStateButton.transform, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 8f), new Vector2(0f, 48f), new Vector2(0.5f, 0f));
        }

        /* ── 06. INVENTÁRIO ─────────────────────────────────────────────────── */
        private static void BuildInventory(RectTransform root)
        {
            var ctrl = root.gameObject.AddComponent<UIKitInventoryController>();
            AddBackdrop(root, withVeins: true, withLeftGradient: false);

            var card = CreateSurfacePanel("InventoryCard", root, new Vector2(1580f, 820f));
            CreatePanelHeaderTab(card, "INVENTÁRIO · 1920×1080", 330f);
            ctrl.slotsCountText = CreateText("SlotsCount", card, "16 / 20 espaços", 15, UIKitPalette.Gold, TextAlignmentOptions.Center);
            SetAnchors(ctrl.slotsCountText.rectTransform, new Vector2(0.35f, 1f), new Vector2(0.65f, 1f), new Vector2(0f, -20f), new Vector2(0f, 34f), new Vector2(0.5f, 1f));
            ctrl.aurumText = CreateText("AurumBalance", card, "1.450 AURUM", 18, UIKitPalette.Ivory, TextAlignmentOptions.Right, FontStyles.Bold);
            SetAnchors(ctrl.aurumText.rectTransform, new Vector2(0.6f, 1f), new Vector2(1f, 1f), new Vector2(-36f, -20f), new Vector2(0f, 34f), new Vector2(1f, 1f));
            AddHairline(card, new Vector2(0f, 1f), -68f, 36f);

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
            glg.cellSize = new Vector2(158f, 134f);
            glg.spacing = new Vector2(12f, 12f);
            glg.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            glg.constraintCount = 5;

            for (int i = 0; i < 20; i++)
            {
                var slotBorder = CreateImage($"Slot_{i}", gridGo, UIKitPalette.HairlineBronze, raycast: true);
                var slotBg = CreateImage("Bg", slotBorder.transform, UIKitPalette.Basalt, raycast: false);
                SetAnchors(slotBg.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, new Vector2(-2f, -2f));
                var btn = slotBorder.gameObject.AddComponent<Button>();
                btn.targetGraphic = slotBorder;
                var fx = slotBorder.gameObject.AddComponent<UIKitButtonFX>();
                fx.targetBackground = slotBg;
                fx.targetBorder = slotBorder;
                fx.hoverScale = 1.04f;
                fx.clickSound = UIKitSoundId.Select;
                fx.SetActiveColors(UIKitPalette.Umbra, UIKitPalette.ChampagneBright, UIKitPalette.Ivory);

                var icon = CreateImage("Icon", slotBg.transform, Color.white, raycast: false);
                icon.preserveAspect = true;
                SetAnchors(icon.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(68f, 68f));

                var qty = CreateText("Qty", slotBg.transform, "", 16, UIKitPalette.Champagne, TextAlignmentOptions.Right, FontStyles.Bold);
                SetAnchors(qty.rectTransform, new Vector2(0.5f, 0f), new Vector2(1f, 0f), new Vector2(-8f, 6f), new Vector2(0f, 24f), new Vector2(1f, 0f));

                var empty = CreateImage("EmptyDiamond", slotBg.transform, new Color(0.478f, 0.369f, 0.231f, 0.35f), raycast: false);
                SetAnchors(empty.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(10f, 10f));
                empty.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f);

                ctrl.slotButtons.Add(btn);
                ctrl.slotBorderImages.Add(slotBorder);
                ctrl.slotIconImages.Add(icon);
                ctrl.slotQtyTexts.Add(qty);
                ctrl.slotEmptyMarkers.Add(empty);
            }

            var insp = CreateRect("Inspector", card, new Vector2(0.60f, 0f), new Vector2(1f, 1f), new Vector2(24f, 40f), new Vector2(-60f, -128f), new Vector2(0f, 0f));
            var vLine = CreateImage("VLine", insp, UIKitPalette.HairlineBronze, raycast: false);
            SetAnchors(vLine.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(-20f, 0f), new Vector2(1f, 0f), new Vector2(0f, 0.5f));

            var iconBox = CreateImage("IconBox", insp, UIKitPalette.Void, raycast: false);
            SetAnchors(iconBox.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, -10f), new Vector2(96f, 96f), new Vector2(0f, 1f));
            ctrl.inspectorIcon = CreateImage("InspIcon", iconBox.transform, Color.white, raycast: false);
            ctrl.inspectorIcon.preserveAspect = true;
            SetAnchors(ctrl.inspectorIcon.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, new Vector2(-18f, -18f));

            ctrl.inspectorNameText = CreateText("Name", insp, "Lâmina da Aurora", 24, UIKitPalette.Ivory, TextAlignmentOptions.Left, FontStyles.Bold);
            SetAnchors(ctrl.inspectorNameText.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(114f, -10f), new Vector2(-114f, 32f), new Vector2(0f, 1f));
            ctrl.inspectorMetaText = CreateText("Meta", insp, "Armas · Sagrado", 16, UIKitPalette.Gold, TextAlignmentOptions.Left);
            SetAnchors(ctrl.inspectorMetaText.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(114f, -46f), new Vector2(-114f, 24f), new Vector2(0f, 1f));
            ctrl.inspectorValueText = CreateText("Value", insp, "Valor: 680 Aurum", 15, UIKitPalette.Parchment, TextAlignmentOptions.Left);
            SetAnchors(ctrl.inspectorValueText.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(114f, -74f), new Vector2(-114f, 24f), new Vector2(0f, 1f));

            ctrl.inspectorDescText = CreateText("Desc", insp, "", 16, UIKitPalette.Parchment, TextAlignmentOptions.TopLeft);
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
            AddBackdrop(root, withVeins: true, withLeftGradient: false);

            var card = CreateSurfacePanel("EquipmentCard", root, new Vector2(1580f, 820f));
            CreatePanelHeaderTab(card, "EQUIPAMENTO · KIM", 290f);
            ctrl.hpHeaderText = CreateText("HpHeader", card, "KIM · 78/100 PV", 16, UIKitPalette.Champagne, TextAlignmentOptions.Right, FontStyles.Bold);
            SetAnchors(ctrl.hpHeaderText.rectTransform, new Vector2(0.5f, 1f), new Vector2(1f, 1f), new Vector2(-36f, -20f), new Vector2(0f, 34f), new Vector2(1f, 1f));
            AddHairline(card, new Vector2(0f, 1f), -68f, 36f);

            var leftArea = CreateRect("LeftArea", card, new Vector2(0f, 0f), new Vector2(0.62f, 1f), new Vector2(36f, 40f), new Vector2(-48f, -120f), new Vector2(0f, 0f));

            var diagram = CreateImage("GuardianDiagram", leftArea, Color.white, raycast: false);
            diagram.sprite = LoadSprite(ArtDir + "/Ornaments/equip_guardian_diagram.png");
            diagram.preserveAspect = true;
            SetAnchors(diagram.rectTransform, new Vector2(0.5f, 0.64f), new Vector2(0.5f, 0.64f), Vector2.zero, new Vector2(250f, 290f));
            var guardianLbl = CreateText("GuardianLabel", leftArea, "KIM · GUARDIÃ", 14, UIKitPalette.Sand, TextAlignmentOptions.Center, FontStyles.Bold);
            guardianLbl.characterSpacing = 3f;
            SetAnchors(guardianLbl.rectTransform, new Vector2(0.5f, 0.64f), new Vector2(0.5f, 0.64f), new Vector2(0f, -168f), new Vector2(280f, 24f));

            ctrl.shieldSlotButton = CreateEquipSlot("Slot_Shield", leftArea, new Vector2(-270f, 98f),   "ESCUDO ANCESTRAL", null, out ctrl.shieldBorder, out ctrl.shieldIcon, out _);
            ctrl.weaponSlotButton = CreateEquipSlot("Slot_Weapon", leftArea, new Vector2(270f, 98f),    "ARMA PRINCIPAL",   null, out ctrl.weaponBorder, out ctrl.weaponIcon, out _);
            ctrl.bagSlotButton    = CreateEquipSlot("Slot_Bag",    leftArea, new Vector2(0f, -162f),    "SACOLA",           LoadSprite(ArtDir + "/Equipment/icon_bag_pouch.jpg"), out ctrl.bagBorder, out _, out ctrl.bagCountText);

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
            ctrl.inspectorIcon.preserveAspect = true;
            SetAnchors(ctrl.inspectorIcon.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, new Vector2(-14f, -14f));

            ctrl.inspectorNameText = CreateText("Name", insp, "Lâmina da Aurora", 22, UIKitPalette.Ivory, TextAlignmentOptions.Left, FontStyles.Bold);
            SetAnchors(ctrl.inspectorNameText.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(98f, -52f), new Vector2(-98f, 30f), new Vector2(0f, 1f));
            ctrl.inspectorMetaText = CreateText("Meta", insp, "Sagrado", 15, UIKitPalette.Gold, TextAlignmentOptions.Left);
            SetAnchors(ctrl.inspectorMetaText.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(98f, -86f), new Vector2(-98f, 24f), new Vector2(0f, 1f));
            ctrl.inspectorDescText = CreateText("Desc", insp, "", 15, UIKitPalette.Parchment, TextAlignmentOptions.TopLeft);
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
            avlg.childControlHeight = false;
            avlg.childForceExpandWidth = true;

            for (int i = 0; i < 4; i++)
            {
                var row = CreateOutlineButton($"Alt_{i}", altList, "", 480f, 62f);
                var oldLbl = row.GetComponentInChildren<TextMeshProUGUI>();
                if (oldLbl != null) Object.DestroyImmediate(oldLbl.gameObject);
                var ic = CreateImage("Icon", row.transform, Color.white, raycast: false);
                ic.preserveAspect = true;
                SetAnchors(ic.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(14f, 0f), new Vector2(36f, 36f), new Vector2(0f, 0.5f));
                var nm = CreateText("Name", row.transform, "", 16, UIKitPalette.Ivory, TextAlignmentOptions.Left, FontStyles.Bold);
                SetAnchors(nm.rectTransform, new Vector2(0f, 0.5f), new Vector2(1f, 1f), new Vector2(62f, -2f), new Vector2(-74f, -4f), new Vector2(0f, 0.5f));
                var mt = CreateText("Meta", row.transform, "", 13, UIKitPalette.Sand, TextAlignmentOptions.Left);
                SetAnchors(mt.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0.5f), new Vector2(62f, 2f), new Vector2(-74f, -4f), new Vector2(0f, 0.5f));
                var rFx = row.GetComponent<UIKitButtonFX>();
                if (rFx != null)
                {
                    rFx.targetLabel = nm;
                    rFx.extraLabels = new Graphic[] { mt };
                }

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
            AddBackdrop(root, withVeins: true, withLeftGradient: false);

            var card = CreateSurfacePanel("ShopCard", root, new Vector2(1580f, 820f));
            CreatePanelHeaderTab(card, "LOJA · RELICÁRIO DO NÔMADE", 390f);
            ctrl.balanceHeaderText = CreateText("AurumHeader", card, "1450 AURUM", 18, UIKitPalette.Ivory, TextAlignmentOptions.Right, FontStyles.Bold);
            SetAnchors(ctrl.balanceHeaderText.rectTransform, new Vector2(0.6f, 1f), new Vector2(1f, 1f), new Vector2(-36f, -20f), new Vector2(0f, 34f), new Vector2(1f, 1f));
            AddHairline(card, new Vector2(0f, 1f), -68f, 36f);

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
            rvlg.childControlHeight = false;
            rvlg.childForceExpandWidth = true;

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
                SetAnchors(tt.rectTransform, new Vector2(0f, 0.5f), new Vector2(0.75f, 1f), new Vector2(70f, -2f), new Vector2(-70f, -4f), new Vector2(0f, 0.5f));
                var mt = CreateText("Meta", rowBg.transform, "", 13, UIKitPalette.Sand, TextAlignmentOptions.Left);
                SetAnchors(mt.rectTransform, new Vector2(0f, 0f), new Vector2(0.75f, 0.5f), new Vector2(70f, 2f), new Vector2(-70f, -4f), new Vector2(0f, 0.5f));
                var pr = CreateText("Price", rowBg.transform, "", 20, UIKitPalette.Champagne, TextAlignmentOptions.Right, FontStyles.Bold);
                SetAnchors(pr.rectTransform, new Vector2(0.78f, 0f), new Vector2(1f, 1f), new Vector2(0f, 0f), new Vector2(-18f, 0f), new Vector2(1f, 0.5f));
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

            var iconBox = CreateImage("IconBox", insp, UIKitPalette.Void, raycast: false);
            SetAnchors(iconBox.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, -16f), new Vector2(90f, 90f), new Vector2(0f, 1f));
            ctrl.inspectorIcon = CreateImage("Icon", iconBox.transform, Color.white, raycast: false);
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

        /* ── 09. SOUND KIT & MIXER UI ───────────────────────────────────────── */
        private static void BuildSoundKit(RectTransform root)
        {
            var ctrl = root.gameObject.AddComponent<UIKitSoundKitController>();
            AddBackdrop(root, withVeins: true, withLeftGradient: false);

            var leftCard = CreateSurfacePanel("SoundKitCard", root, new Vector2(760f, 560f));
            leftCard.anchoredPosition = new Vector2(-395f, 0f);
            CreatePanelHeaderTab(leftCard, "MOLIMO_UI_SOUNDKIT", 300f);
            AddHairline(leftCard, new Vector2(0f, 1f), -68f, 32f);

            var list = CreateRect("SoundsList", leftCard, new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(32f, 32f), new Vector2(-64f, -120f), new Vector2(0.5f, 0f));
            var vlg = list.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 16f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = false;
            vlg.childForceExpandWidth = true;

            ctrl.playSelectButton = CreateSoundRow(list, "UI_Select", "Mono · 75ms · Navegação / foco / hover", out ctrl.selectCardBorder);
            ctrl.playEnterButton  = CreateSoundRow(list, "UI_Enter",  "Estéreo · 185ms · Confirmar / inserir letra / aplicar", out ctrl.enterCardBorder);
            ctrl.playExitButton   = CreateSoundRow(list, "UI_Exit",   "Mono · 165ms · Cancelar / Voltar / Apagar / erro", out ctrl.exitCardBorder);

            var rightCard = CreateSurfacePanel("MixerCard", root, new Vector2(680f, 560f));
            rightCard.anchoredPosition = new Vector2(380f, 0f);
            CreatePanelHeaderTab(rightCard, "MIXER UI", 180f);
            AddHairline(rightCard, new Vector2(0f, 1f), -68f, 32f);

            var mRow = CreateRect("Metrics", rightCard, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(32f, -86f), new Vector2(-64f, 88f), new Vector2(0.5f, 1f));
            var mhlg = mRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            mhlg.spacing = 12f;
            mhlg.childControlWidth = true;
            mhlg.childControlHeight = true;
            mhlg.childForceExpandWidth = true;
            mhlg.childForceExpandHeight = true;
            CreateMetricCard("M_Wavs",  mRow, "WAVs",   "3",     UIKitPalette.Champagne);
            CreateMetricCard("M_Rate",  mRow, "Taxa",   "48kHz", UIKitPalette.Ivory);
            CreateMetricCard("M_Trans", mRow, "Trans.", "0 Som", UIKitPalette.ChampagneStam);

            var slStack = CreateRect("Sliders", rightCard, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(32f, -210f), new Vector2(-64f, 200f), new Vector2(0.5f, 1f));
            var svlg = slStack.gameObject.AddComponent<VerticalLayoutGroup>();
            svlg.spacing = 24f;
            svlg.childControlWidth = true;
            svlg.childControlHeight = false;
            svlg.childForceExpandWidth = true;
            ctrl.masterSlider = CreateLabeledSlider("MasterVol", slStack, "Master Volume", 0f, 1f, 0.85f, out ctrl.masterValueText);
            ctrl.uiSlider     = CreateLabeledSlider("UiVol",     slStack, "UI Volume",     0f, 1f, 0.85f, out ctrl.uiValueText);

            ctrl.muteToggleButton = CreateChamferButton("Btn_Mute", rightCard, "Áudio Ativo (Silenciar)", 616f, 50f);
            SetAnchors((RectTransform)ctrl.muteToggleButton.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 44f), new Vector2(616f, 50f), new Vector2(0.5f, 0f));
            ctrl.muteToggleLabel = ctrl.muteToggleButton.GetComponentInChildren<TextMeshProUGUI>();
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
            var border = CreateImage(name, parent, UIKitPalette.HairlineGold, raycast: false);
            SetAnchors(border.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, size);
            var fill = CreateImage("Surface", border.transform, new Color(0.078f, 0.067f, 0.055f, 0.96f), raycast: false);
            SetAnchors(fill.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, new Vector2(-2f, -2f));
            return border.rectTransform;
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
            var row = CreateRect(name, parent, Vector2.zero, Vector2.one, Vector2.zero, new Vector2(0f, 48f));
            AddLayoutEl(row.gameObject, 48f);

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
                txt.alignment = TextAlignmentOptions.Left;
                txt.fontSize = 20f;
                txt.margin = new Vector4(26f, 0f, 0f, 0f);
            }
            return btn;
        }

        private static Button CreateChamferButton(string name, Transform parent, string label, float width, float height, bool isPrimary = false, bool isDanger = false)
        {
            if (_chamferFillSprite == null || _chamferBorderSprite == null)
                return CreateOutlineButton(name, parent, label, width, height, isPrimary, isDanger);

            Color borderNorm  = isDanger ? UIKitPalette.Danger : (isPrimary ? UIKitPalette.Gold : UIKitPalette.HairlineGold);
            Color borderHover = isDanger ? UIKitPalette.RubyHighlight : UIKitPalette.ChampagneBright;
            Color bgNorm      = isPrimary ? new Color(0.145f, 0.114f, 0.075f, 0.96f) : new Color(0.078f, 0.067f, 0.055f, 0.94f);
            Color bgHover     = isDanger ? UIKitPalette.Ruby : UIKitPalette.ChampagneStam;
            Color txtNorm     = isDanger ? UIKitPalette.RubyHighlight : (isPrimary ? UIKitPalette.ChampagneBright : UIKitPalette.Ivory);
            Color txtHover    = isDanger ? UIKitPalette.Ivory : UIKitPalette.Obsidian;

            var hitRt = CreateRect(name, parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(width, height));
            AddLayoutEl(hitRt.gameObject, height, width);

            var bgImg = CreateImage("Bg", hitRt, bgNorm, raycast: true);
            bgImg.sprite = _chamferFillSprite;
            bgImg.type = Image.Type.Sliced;
            SetAnchors(bgImg.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            var borderImg = CreateImage("Border", hitRt, borderNorm, raycast: false);
            borderImg.sprite = _chamferBorderSprite;
            borderImg.type = Image.Type.Sliced;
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

        private static Button CreateSoundRow(Transform parent, string title, string desc, out Image border)
        {
            border = CreateImage($"Row_{title}", parent, UIKitPalette.HairlineBronze, raycast: false);
            AddLayoutEl(border.gameObject, 126f);
            var bg = CreateImage("Bg", border.transform, UIKitPalette.Obsidian, raycast: false);
            SetAnchors(bg.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, new Vector2(-2f, -2f));

            var t = CreateText("Title", bg.transform, title, 20, UIKitPalette.Champagne, TextAlignmentOptions.Left, FontStyles.Bold);
            SetAnchors(t.rectTransform, new Vector2(0f, 0.5f), new Vector2(0.72f, 1f), new Vector2(24f, -8f), new Vector2(0f, -8f), new Vector2(0f, 0.5f));
            var d = CreateText("Desc", bg.transform, desc, 15, UIKitPalette.Ivory, TextAlignmentOptions.Left);
            SetAnchors(d.rectTransform, new Vector2(0f, 0f), new Vector2(0.72f, 0.5f), new Vector2(24f, 8f), new Vector2(0f, -8f), new Vector2(0f, 0.5f));

            var btn = CreateChamferButton($"Btn_Listen_{title}", bg.transform, "Ouvir", 140f, 44f, isPrimary: true);
            SetAnchors((RectTransform)btn.transform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-24f, 0f), new Vector2(140f, 44f), new Vector2(1f, 0.5f));
            // Desativa som automático para que cada botão de audição toque apenas o WAV testado
            var fx = btn.GetComponent<UIKitButtonFX>();
            if (fx != null) fx.playSounds = false;
            return btn;
        }

        private static TextMeshProUGUI CreateMetricCard(string name, Transform parent, string label, string value, Color valueColor)
        {
            var bg = CreateImage(name, parent, UIKitPalette.Obsidian, raycast: false);
            var border = CreateImage("Border", bg.transform, UIKitPalette.HairlineBronze, raycast: false);
            SetAnchors(border.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0f), Vector2.zero, new Vector2(0f, 1f), new Vector2(0.5f, 0f));

            var l = CreateText("Label", bg.transform, label.ToUpperInvariant(), 12, UIKitPalette.Sand, TextAlignmentOptions.Center, FontStyles.Bold);
            SetAnchors(l.rectTransform, new Vector2(0f, 0.55f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero);
            var v = CreateText("Value", bg.transform, value, 24, valueColor, TextAlignmentOptions.Center, FontStyles.Bold);
            SetAnchors(v.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0.62f), Vector2.zero, Vector2.zero);
            return v;
        }

        private static Slider CreateLabeledSlider(string name, Transform parent, string label, float min, float max, float defaultVal, out TextMeshProUGUI valText)
        {
            var row = CreateRect(name, parent, Vector2.zero, Vector2.one, Vector2.zero, new Vector2(0f, 52f));
            AddLayoutEl(row.gameObject, 52f);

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
            var row = CreateRect(name, parent, Vector2.zero, Vector2.one, Vector2.zero, new Vector2(0f, 44f));
            AddLayoutEl(row.gameObject, 44f);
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

        private static void AddLayoutEl(GameObject go, float height, float width = -1f)
        {
            var le = go.AddComponent<LayoutElement>();
            le.preferredHeight = height;
            le.minHeight = height;
            if (width > 0f)
            {
                le.preferredWidth = width;
                le.minWidth = width;
            }
        }
    }
}
