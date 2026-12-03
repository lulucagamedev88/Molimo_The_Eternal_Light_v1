#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace MolimoByLulucaGameDev.Editor
{
    /// <summary>
    /// Construtor e validador oficial do fluxo completo de Scenes, Prefabs, AudioLibrary,
    /// Player Registration (com Teclado Virtual) e Build Profiles para Unity 6.5.
    /// </summary>
    public static class MolimoKitPaths
    {
        private const string MarkerScript = "MolimoUIManager";
        private const string FallbackRoot = "Assets/MolimoByLulucaGameDev";

        public static string Root
        {
            get
            {
                string[] guids = AssetDatabase.FindAssets($"t:MonoScript {MarkerScript}");
                foreach (string guid in guids)
                {
                    string path = AssetDatabase.GUIDToAssetPath(guid);
                    if (string.IsNullOrEmpty(path) || !path.EndsWith($"/{MarkerScript}.cs")) continue;

                    int scriptsIndex = path.LastIndexOf("/Scripts/");
                    if (scriptsIndex > 0) return path.Substring(0, scriptsIndex);
                }
                return FallbackRoot;
            }
        }
    }

    public static class MolimoGameFlowBuilder
    {
        private static string RootPath => MolimoKitPaths.Root;

        [MenuItem("Molimo/Build Flow/1. Validar Assets, Audio e Metas")]
        public static void ValidateAssetsAndAudio()
        {
            MolimoPackageBuilder.EnforcePixelArtImportSettings();
            MolimoAudioSetupWindow.ConfigureAudioImportSettings();
            AssetDatabase.Refresh();
            Debug.Log("[Molimo Build Flow] Assets Pixel Art e 46 clips WAV validados.");
        }

        [MenuItem("Molimo/Build Flow/2. Construir Todos os Prefabs do Fluxo")]
        public static void BuildAllFlowPrefabs()
        {
            EnsureFlowDirectories();
            MolimoPackageBuilder.BuildPrefabsAndDemoScene();
            MolimoAudioSetupWindow.CreateAudioManagerPrefab();

            BuildSessionManagerPrefab();
            BuildTransitionCanvasPrefab();
            BuildMainMenuPrefab();
            BuildVirtualKeyboardPrefab();
            BuildPlayerRegistrationPrefab();
            BuildLoadingScreenPrefab();
            BuildWorldMapPrefab();
            BuildPauseMenuPrefab();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[Molimo Build Flow] Todos os prefabs do fluxo foram reconstruídos em {RootPath}/Prefabs/.");
        }

        [MenuItem("Molimo/Build Flow/3. Construir Scenes e Registar Build Profiles")]
        public static void BuildAllScenesAndRegisterBuildProfiles()
        {
            BuildAllFlowPrefabs();

            string mainMenuPath = $"{RootPath}/Scenes/MainMenu.unity";
            string registrationPath = $"{RootPath}/Scenes/PlayerRegistration.unity";
            string loadingPath = $"{RootPath}/Scenes/Loading.unity";
            string gameplayPath = $"{RootPath}/Scenes/GameplayUI.unity";

            BuildMainMenuScene(mainMenuPath);
            BuildPlayerRegistrationScene(registrationPath);
            BuildLoadingScene(loadingPath);
            BuildGameplayUIScene(gameplayPath);

            RegisterScenesInBuildSettings(new[]
            {
                mainMenuPath,
                registrationPath,
                loadingPath,
                gameplayPath
            });

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[Molimo Build Flow] 4 Scenes oficiais geradas e registadas nos Build Profiles (EditorBuildSettings).");
        }

        private static void EnsureFlowDirectories()
        {
            string[] dirs =
            {
                $"{RootPath}/Scenes",
                $"{RootPath}/Prefabs/Session",
                $"{RootPath}/Prefabs/Transitions",
                $"{RootPath}/Prefabs/Audio",
                $"{RootPath}/Prefabs/MainMenu",
                $"{RootPath}/Prefabs/PlayerRegistration",
                $"{RootPath}/Prefabs/LoadingScreen",
                $"{RootPath}/Prefabs/WorldMap",
                $"{RootPath}/Prefabs/Gameplay",
                $"{RootPath}/ScriptableObjects/Audio"
            };

            foreach (string d in dirs)
            {
                if (!AssetDatabase.IsValidFolder(d))
                {
                    Directory.CreateDirectory(d);
                }
            }
            AssetDatabase.Refresh();
        }

        private static GameObject BuildSessionManagerPrefab()
        {
            GameObject go = new GameObject("Molimo_GameSessionManager");
            GameSessionManager mgr = go.AddComponent<GameSessionManager>();

            SerializedObject so = new SerializedObject(mgr);
            so.FindProperty("mainMenuSceneName").stringValue = "MainMenu";
            so.FindProperty("playerRegistrationSceneName").stringValue = "PlayerRegistration";
            so.FindProperty("loadingSceneName").stringValue = "Loading";
            so.FindProperty("gameplaySceneName").stringValue = "GameplayUI";
            so.FindProperty("firstLevelSceneName").stringValue = "GameplayUI";

            GameObject transitionPrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{RootPath}/Prefabs/Transitions/Molimo_TransitionCanvas.prefab");
            GameObject audioPrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{RootPath}/Prefabs/Audio/Molimo_UIAudioManager.prefab");
            if (transitionPrefab != null)
            {
                so.FindProperty("transitionCanvasPrefab").objectReferenceValue = transitionPrefab.GetComponent<MolimoTransitionCanvasController>();
            }
            if (audioPrefab != null)
            {
                so.FindProperty("audioManagerPrefab").objectReferenceValue = audioPrefab.GetComponent<UIAudioManager>();
            }
            so.ApplyModifiedPropertiesWithoutUndo();

            string path = $"{RootPath}/Prefabs/Session/Molimo_GameSessionManager.prefab";
            GameObject saved = PrefabUtility.SaveAsPrefabAsset(go, path);
            UnityEngine.Object.DestroyImmediate(go);
            return saved;
        }

        private static GameObject BuildTransitionCanvasPrefab()
        {
            GameObject root = new GameObject("Molimo_TransitionCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(CanvasGroup));
            Canvas canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 32000;

            CanvasScaler scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            GameObject curtainGo = CreateUI("DarkCurtain", root.transform);
            StretchFull(curtainGo);
            Image curtainImg = curtainGo.AddComponent<Image>();
            curtainImg.color = new Color(0.067f, 0.059f, 0.051f, 0f);
            curtainImg.raycastTarget = true;

            Texture2D veinsTex = LoadTexture("UI/Veins/veins_kingdom_tile.png");

            GameObject primaryGo = CreateUI("Veins_Primary", root.transform);
            StretchFull(primaryGo);
            RawImage primaryRaw = primaryGo.AddComponent<RawImage>();
            primaryRaw.texture = veinsTex;
            primaryRaw.color = new Color(0.788f, 0.620f, 0.298f, 0f);
            primaryRaw.raycastTarget = false;

            GameObject secondaryGo = CreateUI("Veins_SecondaryDensity", root.transform);
            StretchFull(secondaryGo);
            RawImage secondaryRaw = secondaryGo.AddComponent<RawImage>();
            secondaryRaw.texture = veinsTex;
            secondaryRaw.color = new Color(0.910f, 0.804f, 0.541f, 0f);
            secondaryRaw.raycastTarget = false;

            MolimoTransitionCanvasController ctrl = root.AddComponent<MolimoTransitionCanvasController>();
            SerializedObject so = new SerializedObject(ctrl);
            so.FindProperty("transitionCanvas").objectReferenceValue = canvas;
            so.FindProperty("darkCurtainImage").objectReferenceValue = curtainImg;
            so.FindProperty("primaryVeinsLayer").objectReferenceValue = primaryRaw;
            so.FindProperty("secondaryDensityLayer").objectReferenceValue = secondaryRaw;
            so.FindProperty("approvedVeinsTexture").objectReferenceValue = veinsTex;
            so.FindProperty("raycastBlockerGroup").objectReferenceValue = root.GetComponent<CanvasGroup>();
            so.ApplyModifiedPropertiesWithoutUndo();

            string path = $"{RootPath}/Prefabs/Transitions/Molimo_TransitionCanvas.prefab";
            GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, path);
            UnityEngine.Object.DestroyImmediate(root);
            return saved;
        }

        private static GameObject BuildMainMenuPrefab()
        {
            GameObject root = new GameObject("Molimo_MainMenu", typeof(RectTransform));
            StretchFull(root);

            // Obsidian background + Veins of the Kingdom
            Image bg = root.AddComponent<Image>();
            bg.color = MolimoPalette.ObsidianVoid;
            AddVeinsLayer(root.transform, 0.10f, new Vector2(24f, 16f));

            // Logo lockup
            GameObject logoBox = CreateUI("LogoLockup", root.transform);
            logoBox.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, 220f);
            logoBox.GetComponent<RectTransform>().sizeDelta = new Vector2(680f, 210f);

            GameObject crestGo = CreateUI("MenuLogoCrest", logoBox.transform);
            crestGo.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, 68f);
            crestGo.GetComponent<RectTransform>().sizeDelta = new Vector2(144f, 96f);
            Image crestImg = crestGo.AddComponent<Image>();
            crestImg.sprite = LoadSprite("UI/MainMenu/menu_logo_crest.png");
            crestImg.preserveAspect = true;

            TMP_Text titleTxt = CreateTMP("Title_MOLIMO", logoBox.transform, "MOLIMO", 64f, MolimoPalette.RoyalIvory, TextAlignmentOptions.Center);
            titleTxt.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, -6f);
            titleTxt.GetComponent<RectTransform>().sizeDelta = new Vector2(600f, 72f);

            TMP_Text subtitleTxt = CreateTMP("Subtitle_LuzEterna", logoBox.transform, "A LUZ ETERNA", 22f, MolimoPalette.ChampagneGold, TextAlignmentOptions.Center);
            subtitleTxt.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, -54f);
            subtitleTxt.GetComponent<RectTransform>().sizeDelta = new Vector2(520f, 32f);

            GameObject divGo = CreateUI("TitleDivider", logoBox.transform);
            divGo.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, -86f);
            divGo.GetComponent<RectTransform>().sizeDelta = new Vector2(360f, 28f);
            Image divImg = divGo.AddComponent<Image>();
            divImg.sprite = LoadSprite("UI/MainMenu/menu_title_divider.png");
            divImg.type = Image.Type.Sliced;

            // Main Buttons Container (Simple & Elegant: NEW GAME, CONTINUE, SETTINGS, QUIT GAME)
            GameObject btnsBox = CreateUI("MainButtonsContainer", root.transform);
            btnsBox.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, -110f);
            btnsBox.GetComponent<RectTransform>().sizeDelta = new Vector2(360f, 300f);
            AddSliced(btnsBox, LoadSprite("UI/MainMenu/menu_panel_bg.png"), new Color(1f, 1f, 1f, 0.92f));
            AddVeinsLayer(btnsBox.transform, 0.07f, new Vector2(14f, 20f));

            VerticalLayoutGroup vlg = btnsBox.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(28, 28, 24, 24);
            vlg.spacing = 14f;
            vlg.childAlignment = TextAnchor.MiddleCenter;
            vlg.childControlWidth = false;
            vlg.childControlHeight = false;

            Button bNewGame = CreateMenuButton("Btn_NewGame", btnsBox.transform, "NEW GAME");
            Button bContinue = CreateMenuButton("Btn_Continue", btnsBox.transform, "CONTINUE");
            Button bSettings = CreateMenuButton("Btn_Settings", btnsBox.transform, "SETTINGS");
            Button bQuit = CreateMenuButton("Btn_QuitGame", btnsBox.transform, "QUIT GAME");

            // Settings Panel
            GameObject settingsObj = BuildSettingsSubpanel(root.transform);
            settingsObj.SetActive(false);

            // Quit Confirm Modal
            GameObject quitObj = BuildQuitModalSubpanel(root.transform);
            quitObj.SetActive(false);

            MolimoMainMenuController ctrl = root.AddComponent<MolimoMainMenuController>();
            SerializedObject so = new SerializedObject(ctrl);
            so.FindProperty("newGameButton").objectReferenceValue = bNewGame;
            so.FindProperty("continueButton").objectReferenceValue = bContinue;
            so.FindProperty("settingsButton").objectReferenceValue = bSettings;
            so.FindProperty("quitGameButton").objectReferenceValue = bQuit;
            so.FindProperty("mainButtonsContainer").objectReferenceValue = btnsBox;
            so.FindProperty("settingsPanel").objectReferenceValue = settingsObj.GetComponent<MolimoSettingsPanel>();
            so.FindProperty("quitConfirmModal").objectReferenceValue = quitObj.GetComponent<MolimoQuitConfirmModal>();
            so.FindProperty("autoNavigateWithSessionManager").boolValue = true;
            so.ApplyModifiedPropertiesWithoutUndo();

            string path = $"{RootPath}/Prefabs/MainMenu/Molimo_MainMenu.prefab";
            GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, path);
            UnityEngine.Object.DestroyImmediate(root);
            return saved;
        }

        private static GameObject BuildVirtualKeyboardPrefab()
        {
            GameObject root = new GameObject("Molimo_VirtualKeyboard", typeof(RectTransform));
            root.GetComponent<RectTransform>().sizeDelta = new Vector2(880f, 310f);
            AddSliced(root, LoadSprite("UI/Components/panel_chamber_dark.png"), Color.white);
            AddVeinsLayer(root.transform, 0.055f, new Vector2(18f, 36f));

            VerticalLayoutGroup vlg = root.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(18, 18, 16, 16);
            vlg.spacing = 8f;
            vlg.childAlignment = TextAnchor.MiddleCenter;
            vlg.childControlWidth = true;
            vlg.childControlHeight = false;

            Sprite keyNormal = LoadSprite("UI/Components/btn_secondary_normal.png");
            Sprite keyPressed = LoadSprite("UI/Components/btn_secondary_pressed.png");
            Sprite confirmNormal = LoadSprite("UI/Components/btn_primary_normal.png");
            Sprite confirmPressed = LoadSprite("UI/Components/btn_primary_pressed.png");

            List<VirtualKeyBinding> bindings = new List<VirtualKeyBinding>();

            string[] rows = { "1234567890", "QWERTYUIOP", "ASDFGHJKL", "ZXCVBNM" };
            for (int r = 0; r < rows.Length; r++)
            {
                GameObject rowGo = CreateUI($"KeyRow_{r}", root.transform);
                rowGo.GetComponent<RectTransform>().sizeDelta = new Vector2(840f, 48f);
                HorizontalLayoutGroup hlg = rowGo.AddComponent<HorizontalLayoutGroup>();
                hlg.spacing = 6f;
                hlg.childAlignment = TextAnchor.MiddleCenter;
                hlg.childControlWidth = false;
                hlg.childControlHeight = false;

                foreach (char ch in rows[r])
                {
                    VirtualKeyBinding b = CreateVirtualKeyButton(
                        $"Key_{ch}",
                        rowGo.transform,
                        ch.ToString(),
                        VirtualKeyAction.Character,
                        keyNormal,
                        MolimoPalette.RoyalIvory,
                        new Vector2(64f, 46f));
                    bindings.Add(b);
                }
            }

            // Bottom action row: CLEAR, SPACE, BACKSPACE, CONFIRM
            GameObject actionRow = CreateUI("KeyRow_Actions", root.transform);
            actionRow.GetComponent<RectTransform>().sizeDelta = new Vector2(840f, 52f);
            HorizontalLayoutGroup actionHlg = actionRow.AddComponent<HorizontalLayoutGroup>();
            actionHlg.spacing = 10f;
            actionHlg.childAlignment = TextAnchor.MiddleCenter;
            actionHlg.childControlWidth = false;
            actionHlg.childControlHeight = false;

            bindings.Add(CreateVirtualKeyButton("Key_CLEAR", actionRow.transform, "CLEAR", VirtualKeyAction.Clear, keyNormal, MolimoPalette.AgedParchment, new Vector2(124f, 48f)));
            bindings.Add(CreateVirtualKeyButton("Key_SPACE", actionRow.transform, "SPACE", VirtualKeyAction.Space, keyNormal, MolimoPalette.RoyalIvory, new Vector2(280f, 48f)));
            bindings.Add(CreateVirtualKeyButton("Key_BACKSPACE", actionRow.transform, "BACKSPACE", VirtualKeyAction.Backspace, keyNormal, MolimoPalette.ChampagneGold, new Vector2(160f, 48f)));
            bindings.Add(CreateVirtualKeyButton("Key_CONFIRM", actionRow.transform, "CONFIRM", VirtualKeyAction.Confirm, confirmNormal, MolimoPalette.ObsidianVoid, new Vector2(168f, 48f)));

            VirtualKeyboardController vkb = root.AddComponent<VirtualKeyboardController>();
            SerializedObject so = new SerializedObject(vkb);
            so.FindProperty("normalKeySprite").objectReferenceValue = keyNormal;
            so.FindProperty("pressedKeySprite").objectReferenceValue = keyPressed;
            so.FindProperty("confirmNormalSprite").objectReferenceValue = confirmNormal;
            so.FindProperty("confirmPressedSprite").objectReferenceValue = confirmPressed;

            SerializedProperty listProp = so.FindProperty("keyBindings");
            listProp.arraySize = bindings.Count;
            for (int i = 0; i < bindings.Count; i++)
            {
                SerializedProperty el = listProp.GetArrayElementAtIndex(i);
                el.FindPropertyRelative("keyLabel").stringValue = bindings[i].keyLabel;
                el.FindPropertyRelative("action").enumValueIndex = (int)bindings[i].action;
                el.FindPropertyRelative("button").objectReferenceValue = bindings[i].button;
                el.FindPropertyRelative("backgroundImage").objectReferenceValue = bindings[i].backgroundImage;
                el.FindPropertyRelative("labelText").objectReferenceValue = bindings[i].labelText;
            }
            so.ApplyModifiedPropertiesWithoutUndo();

            string path = $"{RootPath}/Prefabs/PlayerRegistration/Molimo_VirtualKeyboard.prefab";
            GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, path);
            UnityEngine.Object.DestroyImmediate(root);
            return saved;
        }

        private static GameObject BuildPlayerRegistrationPrefab()
        {
            GameObject root = new GameObject("Molimo_PlayerRegistration", typeof(RectTransform));
            StretchFull(root);

            Image bg = root.AddComponent<Image>();
            bg.color = MolimoPalette.ObsidianVoid;
            AddVeinsLayer(root.transform, 0.095f, new Vector2(16f, 24f));

            // Main Royal Registration Frame
            GameObject panel = CreateUI("RegistrationPanel", root.transform);
            panel.GetComponent<RectTransform>().sizeDelta = new Vector2(980f, 680f);
            AddSliced(panel, LoadSprite("UI/Components/panel_ancestral_bg.png"), Color.white);
            AddVeinsLayer(panel.transform, 0.075f, new Vector2(36f, 18f));

            TMP_Text title = CreateTMP("TitleText", panel.transform, "PLAYER REGISTRATION", 32f, MolimoPalette.ChampagneGold, TextAlignmentOptions.Center);
            title.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, 286f);
            title.GetComponent<RectTransform>().sizeDelta = new Vector2(760f, 44f);

            GameObject dividerGo = CreateUI("TitleDivider", panel.transform);
            dividerGo.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, 248f);
            dividerGo.GetComponent<RectTransform>().sizeDelta = new Vector2(360f, 22f);
            Image divImg = dividerGo.AddComponent<Image>();
            divImg.sprite = LoadSprite("UI/MainMenu/menu_title_divider.png");
            divImg.type = Image.Type.Sliced;

            TMP_Text prompt = CreateTMP("InstructionText", panel.transform, "ENTER YOUR NAME", 18f, MolimoPalette.AgedParchment, TextAlignmentOptions.Center);
            prompt.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, 212f);
            prompt.GetComponent<RectTransform>().sizeDelta = new Vector2(640f, 28f);

            // Name Display Box + Counter
            GameObject nameBox = CreateUI("NameInputFrame", panel.transform);
            nameBox.GetComponent<RectTransform>().anchoredPosition = new Vector2(-58f, 154f);
            nameBox.GetComponent<RectTransform>().sizeDelta = new Vector2(660f, 64f);
            AddSliced(nameBox, LoadSprite("UI/Components/panel_inspector_inset.png"), Color.white);

            TMP_Text nameDisplay = CreateTMP("NameDisplayText", nameBox.transform, "_", 28f, MolimoPalette.RoyalIvory, TextAlignmentOptions.Left);
            nameDisplay.GetComponent<RectTransform>().anchoredPosition = new Vector2(-42f, 0f);
            nameDisplay.GetComponent<RectTransform>().sizeDelta = new Vector2(520f, 44f);

            TMP_Text counterTxt = CreateTMP("CharacterCounter", nameBox.transform, "0 / 16", 18f, MolimoPalette.ChampagneGold, TextAlignmentOptions.Right);
            counterTxt.GetComponent<RectTransform>().anchoredPosition = new Vector2(252f, 0f);
            counterTxt.GetComponent<RectTransform>().sizeDelta = new Vector2(110f, 34f);

            Button clearBtn = CreatePixelButton("Btn_Clear", panel.transform, "CLEAR", LoadSprite("UI/Components/btn_secondary_normal.png"), MolimoPalette.RoyalIvory, new Vector2(128f, 64f));
            clearBtn.GetComponent<RectTransform>().anchoredPosition = new Vector2(354f, 154f);

            TMP_Text feedback = CreateTMP("ValidationFeedback", panel.transform, "Utilize o teclado MOLIMO ou o teclado físico.", 15f, MolimoPalette.AgedParchment, TextAlignmentOptions.Center);
            feedback.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, 98f);
            feedback.GetComponent<RectTransform>().sizeDelta = new Vector2(840f, 26f);

            // Instantiate Virtual Keyboard
            GameObject vkbPrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{RootPath}/Prefabs/PlayerRegistration/Molimo_VirtualKeyboard.prefab");
            GameObject vkbInst = (GameObject)PrefabUtility.InstantiatePrefab(vkbPrefab, panel.transform);
            vkbInst.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, -86f);

            // Bottom Action Row: BACK + NEW GAME
            Button backBtn = CreatePixelButton("Btn_Back", panel.transform, "BACK", LoadSprite("UI/Components/btn_secondary_normal.png"), MolimoPalette.AgedParchment, new Vector2(200f, 52f));
            backBtn.GetComponent<RectTransform>().anchoredPosition = new Vector2(-280f, -286f);

            Button newGameBtn = CreatePixelButton("Btn_NewGame", panel.transform, "NEW GAME", LoadSprite("UI/Components/btn_primary_normal.png"), MolimoPalette.ObsidianVoid, new Vector2(300f, 54f));
            newGameBtn.GetComponent<RectTransform>().anchoredPosition = new Vector2(230f, -286f);

            PlayerRegistrationController ctrl = root.AddComponent<PlayerRegistrationController>();
            SerializedObject so = new SerializedObject(ctrl);
            so.FindProperty("titleText").objectReferenceValue = title;
            so.FindProperty("instructionText").objectReferenceValue = prompt;
            so.FindProperty("nameDisplayText").objectReferenceValue = nameDisplay;
            so.FindProperty("characterCounterText").objectReferenceValue = counterTxt;
            so.FindProperty("validationFeedbackText").objectReferenceValue = feedback;
            so.FindProperty("clearButton").objectReferenceValue = clearBtn;
            so.FindProperty("backButton").objectReferenceValue = backBtn;
            so.FindProperty("newGameButton").objectReferenceValue = newGameBtn;
            so.FindProperty("newGameButtonLabel").objectReferenceValue = newGameBtn.GetComponentInChildren<TMP_Text>();
            so.FindProperty("virtualKeyboard").objectReferenceValue = vkbInst.GetComponent<VirtualKeyboardController>();
            so.ApplyModifiedPropertiesWithoutUndo();

            string path = $"{RootPath}/Prefabs/PlayerRegistration/Molimo_PlayerRegistration.prefab";
            GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, path);
            UnityEngine.Object.DestroyImmediate(root);
            return saved;
        }

        private static GameObject BuildLoadingScreenPrefab()
        {
            GameObject root = new GameObject("Molimo_LoadingScreen", typeof(RectTransform));
            StretchFull(root);

            Image bg = root.AddComponent<Image>();
            bg.color = MolimoPalette.ObsidianVoid;
            AddVeinsLayer(root.transform, 0.085f, new Vector2(20f, 12f));

            // Crest
            GameObject crest = CreateUI("LoadingCrest", root.transform);
            crest.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, 150f);
            crest.GetComponent<RectTransform>().sizeDelta = new Vector2(120f, 80f);
            Image crestImg = crest.AddComponent<Image>();
            crestImg.sprite = LoadSprite("UI/MainMenu/menu_logo_crest.png");
            crestImg.preserveAspect = true;

            TMP_Text loadingTxt = CreateTMP("LoadingIndicator", root.transform, "LOADING...", 24f, MolimoPalette.ChampagneGold, TextAlignmentOptions.Center);
            loadingTxt.GetComponent<RectTransform>().anchoredPosition = new Vector2(-120f, 24f);
            loadingTxt.GetComponent<RectTransform>().sizeDelta = new Vector2(360f, 36f);

            TMP_Text pctTxt = CreateTMP("PercentageText", root.transform, "0%", 24f, MolimoPalette.RoyalIvory, TextAlignmentOptions.Right);
            pctTxt.GetComponent<RectTransform>().anchoredPosition = new Vector2(220f, 24f);
            pctTxt.GetComponent<RectTransform>().sizeDelta = new Vector2(120f, 36f);

            // Progress Bar
            GameObject barFrame = CreateUI("LoadingBarFrame", root.transform);
            barFrame.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, -24f);
            barFrame.GetComponent<RectTransform>().sizeDelta = new Vector2(640f, 44f);
            AddSliced(barFrame, LoadSprite("UI/LoadingScreen/loading_bar_frame.png"), Color.white);

            GameObject segRow = CreateUI("Segments", barFrame.transform);
            StretchFull(segRow, 10f);
            HorizontalLayoutGroup hlg = segRow.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 4f;
            hlg.childForceExpandWidth = true;
            hlg.childForceExpandHeight = true;

            Sprite emptySeg = LoadSprite("UI/LoadingScreen/loading_bar_segment_bg.png");
            Sprite fillSeg = LoadSprite("UI/LoadingScreen/loading_bar_fill_champagne.png");
            List<Image> segImages = new List<Image>();
            for (int i = 0; i < 12; i++)
            {
                GameObject seg = CreateUI($"Seg_{i:00}", segRow.transform);
                Image segImg = AddSliced(seg, emptySeg, Color.white);
                segImages.Add(segImg);
            }

            // Tip Box
            GameObject tipBox = CreateUI("TipBox", root.transform);
            tipBox.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, -148f);
            tipBox.GetComponent<RectTransform>().sizeDelta = new Vector2(680f, 76f);
            AddSliced(tipBox, LoadSprite("UI/LoadingScreen/loading_tip_bg.png"), Color.white);

            TMP_Text tipTxt = CreateTMP("TipText", tipBox.transform, "Explore o reino e descubra os segredos esquecidos.", 16f, MolimoPalette.AgedParchment, TextAlignmentOptions.Center);
            tipTxt.GetComponent<RectTransform>().sizeDelta = new Vector2(620f, 54f);

            MolimoLoadingScreenController ctrl = root.AddComponent<MolimoLoadingScreenController>();
            SerializedObject so = new SerializedObject(ctrl);
            SerializedProperty segProp = so.FindProperty("segments");
            segProp.arraySize = segImages.Count;
            for (int i = 0; i < segImages.Count; i++)
            {
                segProp.GetArrayElementAtIndex(i).objectReferenceValue = segImages[i];
            }
            so.FindProperty("champagneSegmentSprite").objectReferenceValue = fillSeg;
            so.FindProperty("emptySegmentSprite").objectReferenceValue = emptySeg;
            so.FindProperty("percentageText").objectReferenceValue = pctTxt;
            so.FindProperty("loadingIndicatorText").objectReferenceValue = loadingTxt;
            so.FindProperty("tipContainer").objectReferenceValue = tipBox;
            so.FindProperty("tipText").objectReferenceValue = tipTxt;
            so.FindProperty("autoLoadPendingFromSession").boolValue = true;
            so.FindProperty("fallbackTargetScene").stringValue = "GameplayUI";
            so.ApplyModifiedPropertiesWithoutUndo();

            string path = $"{RootPath}/Prefabs/LoadingScreen/Molimo_LoadingScreen.prefab";
            GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, path);
            UnityEngine.Object.DestroyImmediate(root);
            return saved;
        }

        private static GameObject BuildWorldMapPrefab()
        {
            GameObject root = new GameObject("Molimo_WorldMap", typeof(RectTransform));
            root.GetComponent<RectTransform>().sizeDelta = new Vector2(1140f, 640f);
            AddSliced(root, LoadSprite("UI/WorldMap/map_main_frame.png"), Color.white);
            AddVeinsLayer(root.transform, 0.065f, new Vector2(28f, 14f));

            TMP_Text header = CreateTMP("WorldMapTitle", root.transform, "MAPA DO REINO DE MOLIMO", 24f, MolimoPalette.ChampagneGold, TextAlignmentOptions.Left);
            header.GetComponent<RectTransform>().anchoredPosition = new Vector2(-280f, 276f);
            header.GetComponent<RectTransform>().sizeDelta = new Vector2(480f, 36f);

            // Viewport
            GameObject viewport = CreateUI("MapViewport", root.transform);
            viewport.GetComponent<RectTransform>().anchoredPosition = new Vector2(-150f, -18f);
            viewport.GetComponent<RectTransform>().sizeDelta = new Vector2(740f, 510f);
            viewport.AddComponent<RectMask2D>();
            AddSliced(viewport, LoadSprite("UI/Components/panel_chamber_dark.png"), Color.white);

            GameObject content = CreateUI("MapContent", viewport.transform);
            content.GetComponent<RectTransform>().sizeDelta = new Vector2(1024f, 768f);
            Image cartography = content.AddComponent<Image>();
            cartography.sprite = LoadSprite("UI/WorldMap/map_canvas_placeholder_bg.png");
            cartography.type = Image.Type.Tiled;

            // Kim Marker
            GameObject kimMarker = CreateUI("KimMarker", content.transform);
            kimMarker.GetComponent<RectTransform>().sizeDelta = new Vector2(36f, 36f);
            Image kimImg = kimMarker.AddComponent<Image>();
            kimImg.sprite = LoadSprite("UI/WorldMap/map_marker_kim.png");
            kimImg.preserveAspect = true;

            // Compass Rose + Directions
            GameObject compass = CreateUI("CompassRose", viewport.transform);
            compass.GetComponent<RectTransform>().anchoredPosition = new Vector2(268f, -165f);
            compass.GetComponent<RectTransform>().sizeDelta = new Vector2(128f, 128f);
            Image compassImg = compass.AddComponent<Image>();
            compassImg.sprite = LoadSprite("UI/WorldMap/map_compass_rose_base.png");

            Sprite dirNormal = LoadSprite("UI/WorldMap/map_dir_btn_normal.png");
            Button nBtn = CreatePixelButton("Btn_North", compass.transform, "N", dirNormal, MolimoPalette.RoyalIvory, new Vector2(34f, 34f));
            nBtn.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, 54f);
            Button sBtn = CreatePixelButton("Btn_South", compass.transform, "S", dirNormal, MolimoPalette.RoyalIvory, new Vector2(34f, 34f));
            sBtn.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, -54f);
            Button eBtn = CreatePixelButton("Btn_East", compass.transform, "E", dirNormal, MolimoPalette.RoyalIvory, new Vector2(34f, 34f));
            eBtn.GetComponent<RectTransform>().anchoredPosition = new Vector2(54f, 0f);
            Button wBtn = CreatePixelButton("Btn_West", compass.transform, "O", dirNormal, MolimoPalette.RoyalIvory, new Vector2(34f, 34f));
            wBtn.GetComponent<RectTransform>().anchoredPosition = new Vector2(-54f, 0f);

            // Info Panel
            GameObject infoObj = CreateUI("MapInfoPanel", root.transform);
            infoObj.GetComponent<RectTransform>().anchoredPosition = new Vector2(390f, 70f);
            infoObj.GetComponent<RectTransform>().sizeDelta = new Vector2(290f, 330f);
            AddSliced(infoObj, LoadSprite("UI/WorldMap/map_info_panel_bg.png"), Color.white);

            TMP_Text rName = CreateTMP("RegionName", infoObj.transform, "Santuário de Solis", 20f, MolimoPalette.RoyalIvory);
            rName.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, 118f);
            rName.GetComponent<RectTransform>().sizeDelta = new Vector2(246f, 32f);

            TMP_Text rState = CreateTMP("ExplorationState", infoObj.transform, "EXPLORADA · EXPLORED", 13f, MolimoPalette.ChampagneGold);
            rState.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, 84f);
            rState.GetComponent<RectTransform>().sizeDelta = new Vector2(246f, 22f);

            TMP_Text rDesc = CreateTMP("Description", infoObj.transform, "Área cartográfica preparada para receber a ilustração definitiva.", 14f, MolimoPalette.AgedParchment);
            rDesc.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, -14f);
            rDesc.GetComponent<RectTransform>().sizeDelta = new Vector2(246f, 150f);

            MolimoWorldMapInfoPanel infoComp = infoObj.AddComponent<MolimoWorldMapInfoPanel>();
            SerializedObject infoSo = new SerializedObject(infoComp);
            infoSo.FindProperty("regionNameText").objectReferenceValue = rName;
            infoSo.FindProperty("explorationStateText").objectReferenceValue = rState;
            infoSo.FindProperty("descriptionText").objectReferenceValue = rDesc;
            infoSo.ApplyModifiedPropertiesWithoutUndo();

            MolimoWorldMapController mapCtrl = root.AddComponent<MolimoWorldMapController>();
            SerializedObject mapSo = new SerializedObject(mapCtrl);
            mapSo.FindProperty("mapViewportRect").objectReferenceValue = viewport.GetComponent<RectTransform>();
            mapSo.FindProperty("mapContentRect").objectReferenceValue = content.GetComponent<RectTransform>();
            mapSo.FindProperty("cartographyArtworkImage").objectReferenceValue = cartography;
            mapSo.FindProperty("northButton").objectReferenceValue = nBtn;
            mapSo.FindProperty("southButton").objectReferenceValue = sBtn;
            mapSo.FindProperty("eastButton").objectReferenceValue = eBtn;
            mapSo.FindProperty("westButton").objectReferenceValue = wBtn;
            mapSo.FindProperty("dirNormalSprite").objectReferenceValue = dirNormal;
            mapSo.FindProperty("dirActiveSprite").objectReferenceValue = LoadSprite("UI/WorldMap/map_dir_btn_active.png");
            mapSo.FindProperty("dirDisabledSprite").objectReferenceValue = LoadSprite("UI/WorldMap/map_dir_btn_disabled.png");
            mapSo.FindProperty("kimMarkerRect").objectReferenceValue = kimMarker.GetComponent<RectTransform>();
            mapSo.FindProperty("infoPanel").objectReferenceValue = infoComp;
            mapSo.ApplyModifiedPropertiesWithoutUndo();

            string path = $"{RootPath}/Prefabs/WorldMap/Molimo_WorldMap.prefab";
            GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, path);
            UnityEngine.Object.DestroyImmediate(root);
            return saved;
        }

        private static GameObject BuildPauseMenuPrefab()
        {
            GameObject root = new GameObject("Molimo_PauseMenu", typeof(RectTransform));
            StretchFull(root);
            Image overlay = root.AddComponent<Image>();
            overlay.color = new Color(0.039f, 0.031f, 0.027f, 0.86f);

            GameObject card = CreateUI("PauseCard", root.transform);
            card.GetComponent<RectTransform>().sizeDelta = new Vector2(420f, 440f);
            AddSliced(card, LoadSprite("UI/MainMenu/menu_panel_bg.png"), Color.white);
            AddVeinsLayer(card.transform, 0.08f, new Vector2(18f, 28f));

            TMP_Text title = CreateTMP("PauseTitle", card.transform, "PAUSED", 30f, MolimoPalette.ChampagneGold, TextAlignmentOptions.Center);
            title.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, 166f);
            title.GetComponent<RectTransform>().sizeDelta = new Vector2(340f, 40f);

            TMP_Text playerLbl = CreateTMP("PlayerSessionLabel", card.transform, "Guardiã Ativa: Guardiã", 15f, MolimoPalette.AgedParchment, TextAlignmentOptions.Center);
            playerLbl.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, 128f);
            playerLbl.GetComponent<RectTransform>().sizeDelta = new Vector2(340f, 26f);

            GameObject btnBox = CreateUI("PauseButtonsContainer", card.transform);
            btnBox.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, -38f);
            btnBox.GetComponent<RectTransform>().sizeDelta = new Vector2(320f, 260f);
            VerticalLayoutGroup vlg = btnBox.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 12f;
            vlg.childAlignment = TextAnchor.MiddleCenter;
            vlg.childControlWidth = false;
            vlg.childControlHeight = false;

            Button bResume = CreateMenuButton("Btn_Resume", btnBox.transform, "RESUME");
            Button bSettings = CreateMenuButton("Btn_Settings", btnBox.transform, "SETTINGS");
            Button bMainMenu = CreateMenuButton("Btn_MainMenu", btnBox.transform, "MAIN MENU");
            Button bQuit = CreateMenuButton("Btn_Quit", btnBox.transform, "QUIT GAME");

            GameObject settingsObj = BuildSettingsSubpanel(root.transform);
            settingsObj.SetActive(false);

            GameObject quitObj = BuildQuitModalSubpanel(root.transform);
            quitObj.SetActive(false);

            MolimoPauseMenuController ctrl = root.AddComponent<MolimoPauseMenuController>();
            SerializedObject so = new SerializedObject(ctrl);
            so.FindProperty("pauseTitleText").objectReferenceValue = title;
            so.FindProperty("playerSessionLabel").objectReferenceValue = playerLbl;
            so.FindProperty("resumeButton").objectReferenceValue = bResume;
            so.FindProperty("settingsButton").objectReferenceValue = bSettings;
            so.FindProperty("mainMenuButton").objectReferenceValue = bMainMenu;
            so.FindProperty("quitGameButton").objectReferenceValue = bQuit;
            so.FindProperty("pauseButtonsContainer").objectReferenceValue = btnBox;
            so.FindProperty("settingsPanel").objectReferenceValue = settingsObj.GetComponent<MolimoSettingsPanel>();
            so.FindProperty("quitConfirmModal").objectReferenceValue = quitObj.GetComponent<MolimoQuitConfirmModal>();
            so.ApplyModifiedPropertiesWithoutUndo();

            string path = $"{RootPath}/Prefabs/Gameplay/Molimo_PauseMenu.prefab";
            GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, path);
            UnityEngine.Object.DestroyImmediate(root);
            return saved;
        }

        private static void BuildMainMenuScene(string scenePath)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            CreateEventSystem();
            EnsureSceneManagers();

            Canvas canvas = CreateRootCanvas("Molimo_MainMenu_Canvas");
            GameObject menuPrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{RootPath}/Prefabs/MainMenu/Molimo_MainMenu.prefab");
            PrefabUtility.InstantiatePrefab(menuPrefab, canvas.transform);

            EditorSceneManager.SaveScene(scene, scenePath);
        }

        private static void BuildPlayerRegistrationScene(string scenePath)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            CreateEventSystem();
            EnsureSceneManagers();

            Canvas canvas = CreateRootCanvas("Molimo_Registration_Canvas");
            GameObject regPrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{RootPath}/Prefabs/PlayerRegistration/Molimo_PlayerRegistration.prefab");
            PrefabUtility.InstantiatePrefab(regPrefab, canvas.transform);

            EditorSceneManager.SaveScene(scene, scenePath);
        }

        private static void BuildLoadingScene(string scenePath)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            CreateEventSystem();
            EnsureSceneManagers();

            Canvas canvas = CreateRootCanvas("Molimo_Loading_Canvas");
            GameObject loadPrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{RootPath}/Prefabs/LoadingScreen/Molimo_LoadingScreen.prefab");
            PrefabUtility.InstantiatePrefab(loadPrefab, canvas.transform);

            EditorSceneManager.SaveScene(scene, scenePath);
        }

        private static void BuildGameplayUIScene(string scenePath)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            CreateEventSystem();
            EnsureSceneManagers();

            Canvas canvas = CreateRootCanvas("Molimo_GameplayUI_Canvas");

            // Ruins backdrop for standalone UI preview
            GameObject bgGo = CreateUI("GameplayBackdrop", canvas.transform);
            StretchFull(bgGo);
            Image bgImg = bgGo.AddComponent<Image>();
            bgImg.sprite = LoadSprite("UI/HUD/hud_ruins_backdrop.png");
            bgImg.color = new Color(0.85f, 0.85f, 0.85f, 1f);

            GameObject hud = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>($"{RootPath}/Prefabs/HUD/Molimo_HUD.prefab"), canvas.transform);
            GameObject inv = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>($"{RootPath}/Prefabs/Inventory/Molimo_Inventory.prefab"), canvas.transform);
            GameObject equip = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>($"{RootPath}/Prefabs/Equipment/Molimo_Equipment.prefab"), canvas.transform);
            GameObject shop = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>($"{RootPath}/Prefabs/Shop/Molimo_Shop.prefab"), canvas.transform);
            GameObject map = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>($"{RootPath}/Prefabs/WorldMap/Molimo_WorldMap.prefab"), canvas.transform);
            GameObject pause = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>($"{RootPath}/Prefabs/Gameplay/Molimo_PauseMenu.prefab"), canvas.transform);
            GameObject modal = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>($"{RootPath}/Prefabs/Common/Molimo_ConfirmationModal.prefab"), canvas.transform);
            GameObject tooltip = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>($"{RootPath}/Prefabs/Common/Molimo_Tooltip.prefab"), canvas.transform);

            inv.SetActive(false);
            equip.SetActive(false);
            shop.SetActive(false);
            map.SetActive(false);
            pause.SetActive(false);

            MolimoDemoDatabaseSO db = AssetDatabase.LoadAssetAtPath<MolimoDemoDatabaseSO>($"{RootPath}/ScriptableObjects/MolimoDemoDatabase.asset");
            MolimoUIManager mgr = canvas.gameObject.AddComponent<MolimoUIManager>();
            SerializedObject mgrSo = new SerializedObject(mgr);
            mgrSo.FindProperty("demoDatabase").objectReferenceValue = db;
            mgrSo.FindProperty("hudController").objectReferenceValue = hud.GetComponent<MolimoHudController>();
            mgrSo.FindProperty("inventoryController").objectReferenceValue = inv.GetComponent<MolimoInventoryController>();
            mgrSo.FindProperty("equipmentController").objectReferenceValue = equip.GetComponent<MolimoEquipmentController>();
            mgrSo.FindProperty("shopController").objectReferenceValue = shop.GetComponent<MolimoShopController>();
            mgrSo.FindProperty("mapController").objectReferenceValue = map.GetComponent<MolimoWorldMapController>();
            mgrSo.FindProperty("pauseMenuController").objectReferenceValue = pause.GetComponent<MolimoPauseMenuController>();
            mgrSo.FindProperty("hudRoot").objectReferenceValue = hud;
            mgrSo.FindProperty("inventoryRoot").objectReferenceValue = inv;
            mgrSo.FindProperty("equipmentRoot").objectReferenceValue = equip;
            mgrSo.FindProperty("shopRoot").objectReferenceValue = shop;
            mgrSo.FindProperty("mapRoot").objectReferenceValue = map;
            mgrSo.FindProperty("pauseMenuRoot").objectReferenceValue = pause;
            mgrSo.ApplyModifiedPropertiesWithoutUndo();

            // Cross-wire modals & tooltips
            SerializedObject invSo = new SerializedObject(inv.GetComponent<MolimoInventoryController>());
            invSo.FindProperty("confirmationModal").objectReferenceValue = modal.GetComponent<MolimoConfirmationModal>();
            invSo.FindProperty("tooltipController").objectReferenceValue = tooltip.GetComponent<MolimoTooltipController>();
            invSo.ApplyModifiedPropertiesWithoutUndo();

            SerializedObject equipSo = new SerializedObject(equip.GetComponent<MolimoEquipmentController>());
            equipSo.FindProperty("inventoryController").objectReferenceValue = inv.GetComponent<MolimoInventoryController>();
            equipSo.ApplyModifiedPropertiesWithoutUndo();

            SerializedObject shopSo = new SerializedObject(shop.GetComponent<MolimoShopController>());
            shopSo.FindProperty("uiManager").objectReferenceValue = mgr;
            shopSo.FindProperty("inventoryController").objectReferenceValue = inv.GetComponent<MolimoInventoryController>();
            shopSo.FindProperty("confirmationModal").objectReferenceValue = modal.GetComponent<MolimoConfirmationModal>();
            shopSo.ApplyModifiedPropertiesWithoutUndo();

            // Compact top shortcut bar for quick panel testing ([M] Map, [I] Inv, [E] Equip, [B] Shop, [ESC] Pause)
            BuildGameplayShortcutStrip(canvas.transform, mgr);

            EditorSceneManager.SaveScene(scene, scenePath);
        }

        private static void BuildGameplayShortcutStrip(Transform parent, MolimoUIManager mgr)
        {
            GameObject strip = CreateUI("GameplayPanelsToolbar", parent);
            RectTransform rt = strip.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 1f);
            rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2(0f, -14f);
            rt.sizeDelta = new Vector2(680f, 48f);
            AddSliced(strip, LoadSprite("UI/Components/panel_simple_bg.png"), Color.white);

            HorizontalLayoutGroup hlg = strip.AddComponent<HorizontalLayoutGroup>();
            hlg.padding = new RectOffset(8, 8, 6, 6);
            hlg.spacing = 6f;
            hlg.childAlignment = TextAnchor.MiddleCenter;

            Sprite btn = LoadSprite("UI/Components/btn_secondary_normal.png");
            Button bHud = CreatePixelButton("Btn_HUD", strip.transform, "HUD", btn, MolimoPalette.RoyalIvory, new Vector2(96f, 34f));
            Button bMap = CreatePixelButton("Btn_Map", strip.transform, "Mapa [M]", btn, MolimoPalette.RoyalIvory, new Vector2(106f, 34f));
            Button bInv = CreatePixelButton("Btn_Inv", strip.transform, "Mochila [I]", btn, MolimoPalette.RoyalIvory, new Vector2(114f, 34f));
            Button bEq = CreatePixelButton("Btn_Equip", strip.transform, "Equip. [E]", btn, MolimoPalette.RoyalIvory, new Vector2(110f, 34f));
            Button bShop = CreatePixelButton("Btn_Shop", strip.transform, "Loja [B]", btn, MolimoPalette.RoyalIvory, new Vector2(96f, 34f));
            Button bPause = CreatePixelButton("Btn_Pause", strip.transform, "Pausa [ESC]", btn, MolimoPalette.ChampagneGold, new Vector2(116f, 34f));

            MolimoDemoControls controls = strip.AddComponent<MolimoDemoControls>();
            SerializedObject so = new SerializedObject(controls);
            so.FindProperty("uiManager").objectReferenceValue = mgr;
            so.FindProperty("showHudButton").objectReferenceValue = bHud;
            so.FindProperty("toggleMapButton").objectReferenceValue = bMap;
            so.FindProperty("toggleInventoryButton").objectReferenceValue = bInv;
            so.FindProperty("toggleEquipmentButton").objectReferenceValue = bEq;
            so.FindProperty("toggleShopButton").objectReferenceValue = bShop;
            so.FindProperty("togglePauseButton").objectReferenceValue = bPause;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void EnsureSceneManagers()
        {
            GameObject sessionPrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{RootPath}/Prefabs/Session/Molimo_GameSessionManager.prefab");
            if (sessionPrefab != null) PrefabUtility.InstantiatePrefab(sessionPrefab);

            GameObject transitionPrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{RootPath}/Prefabs/Transitions/Molimo_TransitionCanvas.prefab");
            if (transitionPrefab != null) PrefabUtility.InstantiatePrefab(transitionPrefab);

            GameObject audioPrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{RootPath}/Prefabs/Audio/Molimo_UIAudioManager.prefab");
            if (audioPrefab != null) PrefabUtility.InstantiatePrefab(audioPrefab);
        }

        private static void RegisterScenesInBuildSettings(string[] scenePaths)
        {
            var scenes = new List<EditorBuildSettingsScene>();
            foreach (string p in scenePaths)
            {
                if (File.Exists(p))
                {
                    scenes.Add(new EditorBuildSettingsScene(p, true));
                }
            }
            EditorBuildSettings.scenes = scenes.ToArray();
        }

        private static GameObject BuildSettingsSubpanel(Transform parent)
        {
            GameObject panel = CreateUI("SettingsPanel", parent);
            panel.GetComponent<RectTransform>().sizeDelta = new Vector2(560f, 440f);
            AddSliced(panel, LoadSprite("UI/MainMenu/menu_panel_bg.png"), Color.white);
            AddVeinsLayer(panel.transform, 0.07f, new Vector2(10f, 16f));

            TMP_Text header = CreateTMP("SettingsTitle", panel.transform, "SETTINGS", 26f, MolimoPalette.ChampagneGold, TextAlignmentOptions.Center);
            header.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, 174f);
            header.GetComponent<RectTransform>().sizeDelta = new Vector2(400f, 36f);

            Button applyBtn = CreatePixelButton("Btn_Apply", panel.transform, "APPLY", LoadSprite("UI/Components/btn_primary_normal.png"), MolimoPalette.ObsidianVoid, new Vector2(180f, 46f));
            applyBtn.GetComponent<RectTransform>().anchoredPosition = new Vector2(110f, -166f);

            Button backBtn = CreatePixelButton("Btn_Back", panel.transform, "BACK", LoadSprite("UI/Components/btn_secondary_normal.png"), MolimoPalette.RoyalIvory, new Vector2(180f, 46f));
            backBtn.GetComponent<RectTransform>().anchoredPosition = new Vector2(-110f, -166f);

            MolimoSettingsPanel settings = panel.AddComponent<MolimoSettingsPanel>();
            SerializedObject so = new SerializedObject(settings);
            so.FindProperty("applyButton").objectReferenceValue = applyBtn;
            so.FindProperty("backButton").objectReferenceValue = backBtn;
            so.ApplyModifiedPropertiesWithoutUndo();
            return panel;
        }

        private static GameObject BuildQuitModalSubpanel(Transform parent)
        {
            GameObject modal = CreateUI("QuitConfirmModal", parent);
            modal.GetComponent<RectTransform>().sizeDelta = new Vector2(460f, 230f);
            AddSliced(modal, LoadSprite("UI/Components/window_confirm_bg.png"), Color.white);

            TMP_Text msg = CreateTMP("QuitMessage", modal.transform, "Are you sure you want to quit?", 20f, MolimoPalette.RoyalIvory, TextAlignmentOptions.Center);
            msg.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, 42f);
            msg.GetComponent<RectTransform>().sizeDelta = new Vector2(400f, 52f);

            Button yesBtn = CreatePixelButton("Btn_Yes", modal.transform, "YES", LoadSprite("UI/Components/btn_danger_normal.png"), MolimoPalette.RoyalIvory, new Vector2(150f, 44f));
            yesBtn.GetComponent<RectTransform>().anchoredPosition = new Vector2(-90f, -54f);

            Button noBtn = CreatePixelButton("Btn_No", modal.transform, "NO", LoadSprite("UI/Components/btn_secondary_normal.png"), MolimoPalette.RoyalIvory, new Vector2(150f, 44f));
            noBtn.GetComponent<RectTransform>().anchoredPosition = new Vector2(90f, -54f);

            MolimoQuitConfirmModal comp = modal.AddComponent<MolimoQuitConfirmModal>();
            SerializedObject so = new SerializedObject(comp);
            so.FindProperty("messageText").objectReferenceValue = msg;
            so.FindProperty("yesButton").objectReferenceValue = yesBtn;
            so.FindProperty("noButton").objectReferenceValue = noBtn;
            so.ApplyModifiedPropertiesWithoutUndo();
            return modal;
        }

        private static Canvas CreateRootCanvas(string name)
        {
            GameObject canvasGo = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            Canvas canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.referencePixelsPerUnit = 64f;

            CanvasScaler scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            scaler.referencePixelsPerUnit = 64f;
            return canvas;
        }

        private static void CreateEventSystem()
        {
            if (UnityEngine.Object.FindAnyObjectByType<EventSystem>() != null) return;
            GameObject eventSys = new GameObject("EventSystem");
            eventSys.AddComponent<EventSystem>();
            Type inputSysType = Type.GetType("UnityEngine.InputSystem.UI.InputSystemUIInputModule, Unity.InputSystem");
            if (inputSysType != null) eventSys.AddComponent(inputSysType);
            else eventSys.AddComponent<StandaloneInputModule>();
        }

        private static Button CreateMenuButton(string name, Transform parent, string label)
        {
            Sprite normal = LoadSprite("UI/MainMenu/menu_btn_normal.png");
            Sprite hover = LoadSprite("UI/MainMenu/menu_btn_hover.png");
            Sprite pressed = LoadSprite("UI/MainMenu/menu_btn_pressed.png");
            Sprite disabled = LoadSprite("UI/MainMenu/menu_btn_disabled.png");

            Button btn = CreatePixelButton(name, parent, label, normal, MolimoPalette.RoyalIvory, new Vector2(280f, 48f));
            btn.transition = Selectable.Transition.SpriteSwap;
            SpriteState state = new SpriteState
            {
                highlightedSprite = hover,
                selectedSprite = hover,
                pressedSprite = pressed,
                disabledSprite = disabled
            };
            btn.spriteState = state;
            return btn;
        }

        private static VirtualKeyBinding CreateVirtualKeyButton(
            string name,
            Transform parent,
            string label,
            VirtualKeyAction action,
            Sprite sprite,
            Color textColor,
            Vector2 size)
        {
            GameObject go = CreateUI(name, parent);
            go.GetComponent<RectTransform>().sizeDelta = size;
            Image bg = AddSliced(go, sprite, Color.white);
            Button btn = go.AddComponent<Button>();
            go.AddComponent<UIAudioButtonBinder>();

            TMP_Text txt = CreateTMP("Label", go.transform, label, 18f, textColor, TextAlignmentOptions.Center);
            StretchFull(txt.gameObject);

            return new VirtualKeyBinding
            {
                keyLabel = label,
                action = action,
                button = btn,
                backgroundImage = bg,
                labelText = txt
            };
        }

        private static Button CreatePixelButton(string name, Transform parent, string label, Sprite normalSprite, Color labelColor, Vector2 size)
        {
            GameObject go = CreateUI(name, parent);
            go.GetComponent<RectTransform>().sizeDelta = size;
            AddSliced(go, normalSprite, Color.white);
            Button btn = go.AddComponent<Button>();
            go.AddComponent<UIAudioButtonBinder>();

            TMP_Text txt = CreateTMP("Label", go.transform, label, 18f, labelColor, TextAlignmentOptions.Center);
            StretchFull(txt.gameObject);

            PixelButtonVisuals visuals = go.AddComponent<PixelButtonVisuals>();
            SerializedObject vSo = new SerializedObject(visuals);
            vSo.FindProperty("contentTarget").objectReferenceValue = txt.GetComponent<RectTransform>();
            vSo.FindProperty("labelText").objectReferenceValue = txt;
            vSo.ApplyModifiedPropertiesWithoutUndo();
            return btn;
        }

        private static GameObject CreateUI(string name, Transform parent)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return go;
        }

        private static void StretchFull(GameObject go, float padding = 0f)
        {
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(padding, padding);
            rt.offsetMax = new Vector2(-padding, -padding);
        }

        private static Image AddSliced(GameObject go, Sprite sprite, Color tint)
        {
            Image img = go.AddComponent<Image>();
            img.sprite = sprite;
            img.type = Image.Type.Sliced;
            img.color = tint;
            return img;
        }

        private static void AddVeinsLayer(Transform parent, float opacity, Vector2 offset)
        {
            GameObject veinsGo = CreateUI("VeinsOfTheKingdom", parent);
            StretchFull(veinsGo, 6f);
            VeinsPatternController veins = veinsGo.AddComponent<VeinsPatternController>();
            veins.SetTexture(LoadTexture("UI/Veins/veins_kingdom_tile.png"));
            veins.SetOpacity(opacity);
            veins.SetTileOffset(offset);
            veins.SetPatternActive(true);
            veinsGo.transform.SetAsFirstSibling();
        }

        private static TMP_Text CreateTMP(string name, Transform parent, string text, float size, Color color, TextAlignmentOptions align = TextAlignmentOptions.Left)
        {
            GameObject go = CreateUI(name, parent);
            TextMeshProUGUI tmp = go.AddComponent<TextMeshProUGUI>();
            tmp.text = text;
            tmp.fontSize = size;
            tmp.color = color;
            tmp.alignment = align;
            tmp.raycastTarget = false;
            return tmp;
        }

        private static Sprite LoadSprite(string rel) => AssetDatabase.LoadAssetAtPath<Sprite>($"{RootPath}/Art/{rel}");
        private static Texture2D LoadTexture(string rel) => AssetDatabase.LoadAssetAtPath<Texture2D>($"{RootPath}/Art/{rel}");
    }
}
#endif
