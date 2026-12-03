#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using TMPro;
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
    /// Construtor e validador oficial do fluxo completo de Scenes, Prefabs, AudioLibrary,
    /// Player Registration (com Teclado Virtual) e Build Profiles para Unity 6.5 em Assets/Molimo/UI.
    /// </summary>
    public static class MolimoGameFlowBuilder
    {
        public const string RootPath = "Assets/Molimo/UI";

        [MenuItem("Molimo/Build Flow/1. Validar Assets, Audio e Metas")]
        public static void ValidateAssetsAndAudio()
        {
            MolimoPackageBuilder.EnforcePixelArtImportSettings();
            MolimoAudioSetupWindow.ConfigureAudioImportSettings();
            AssetDatabase.Refresh();
            Debug.Log("[Molimo Build Flow] Assets Pixel Art e 46 clips WAV validados em Assets/Molimo/UI.");
        }

        [MenuItem("Molimo/Build Flow/2. Construir Todos os Prefabs do Fluxo")]
        public static void BuildAllFlowPrefabs()
        {
            EnsureFlowDirectories();
            MolimoPackageBuilder.BuildCoreModulePrefabs();
            MolimoAudioSetupWindow.CreateAudioManagerPrefab();

            BuildTransitionCanvasPrefab();
            BuildInputManagerPrefab();
            BuildSessionManagerPrefab();
            BuildMainMenuPrefab();
            BuildVirtualKeyboardPrefab();
            BuildPlayerRegistrationPrefab();
            BuildLoadingScreenPrefab();
            BuildWorldMapPrefab();
            BuildPauseMenuPrefab();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[Molimo Build Flow] Todos os 15 prefabs oficiais foram reconstruídos em Assets/Molimo/UI/Prefabs/.");
        }

        [MenuItem("Molimo/Build Flow/3. Construir Scenes e Registar Build Profiles")]
        public static void BuildAllScenesAndRegisterBuildProfiles()
        {
            BuildAllFlowPrefabs();

            string mainMenuPath = $"{RootPath}/Scenes/MainMenu/MainMenu.unity";
            string registrationPath = $"{RootPath}/Scenes/PlayerRegistration/PlayerRegistration.unity";
            string loadingPath = $"{RootPath}/Scenes/Loading/Loading.unity";
            string gameplayPath = $"{RootPath}/Scenes/GameplayUI/GameplayUI.unity";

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
                $"{RootPath}/Scenes/MainMenu",
                $"{RootPath}/Scenes/PlayerRegistration",
                $"{RootPath}/Scenes/Loading",
                $"{RootPath}/Scenes/GameplayUI",
                $"{RootPath}/Prefabs/Common",
                $"{RootPath}/Prefabs/Transitions",
                $"{RootPath}/Prefabs/MainMenu",
                $"{RootPath}/Prefabs/Registration",
                $"{RootPath}/Prefabs/Loading",
                $"{RootPath}/Prefabs/Map",
                $"{RootPath}/Prefabs/HUD",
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

        private static GameObject BuildInputManagerPrefab()
        {
            GameObject go = new GameObject("Molimo_InputManager");
            MolimoInputStateManager stateMgr = go.AddComponent<MolimoInputStateManager>();
            MolimoGamepadHandler padHandler = go.AddComponent<MolimoGamepadHandler>();
            MolimoUIInputController uiCtrl = go.AddComponent<MolimoUIInputController>();
            MolimoInputManager inputMgr = go.AddComponent<MolimoInputManager>();

            InputActionAsset actionsAsset = AssetDatabase.LoadAssetAtPath<InputActionAsset>($"{RootPath}/Settings/Molimo_InputActions.inputactions");
            MolimoInputSettings settingsAsset = AssetDatabase.LoadAssetAtPath<MolimoInputSettings>($"{RootPath}/Settings/MolimoInputSettings.asset");

            SerializedObject padSo = new SerializedObject(padHandler);
            padSo.FindProperty("inputSettings").objectReferenceValue = settingsAsset;
            padSo.ApplyModifiedPropertiesWithoutUndo();

            SerializedObject uiSo = new SerializedObject(uiCtrl);
            uiSo.FindProperty("inputManager").objectReferenceValue = inputMgr;
            uiSo.ApplyModifiedPropertiesWithoutUndo();

            SerializedObject so = new SerializedObject(inputMgr);
            so.FindProperty("inputActionsAsset").objectReferenceValue = actionsAsset;
            so.FindProperty("inputSettings").objectReferenceValue = settingsAsset;
            so.FindProperty("stateManager").objectReferenceValue = stateMgr;
            so.FindProperty("gamepadHandler").objectReferenceValue = padHandler;
            so.FindProperty("uiInputController").objectReferenceValue = uiCtrl;
            so.ApplyModifiedPropertiesWithoutUndo();

            string path = $"{RootPath}/Prefabs/Common/Molimo_InputManager.prefab";
            GameObject saved = PrefabUtility.SaveAsPrefabAsset(go, path);
            UnityEngine.Object.DestroyImmediate(go);
            return saved;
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
            GameObject audioPrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{RootPath}/Prefabs/Common/Molimo_UIAudioManager.prefab");
            GameObject inputPrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{RootPath}/Prefabs/Common/Molimo_InputManager.prefab");
            if (transitionPrefab != null)
            {
                so.FindProperty("transitionCanvasPrefab").objectReferenceValue = transitionPrefab.GetComponent<MolimoTransitionCanvasController>();
            }
            if (audioPrefab != null)
            {
                so.FindProperty("audioManagerPrefab").objectReferenceValue = audioPrefab.GetComponent<UIAudioManager>();
            }
            if (inputPrefab != null)
            {
                so.FindProperty("inputManagerPrefab").objectReferenceValue = inputPrefab.GetComponent<MolimoInputManager>();
            }
            so.ApplyModifiedPropertiesWithoutUndo();

            string path = $"{RootPath}/Prefabs/Common/Molimo_GameSessionManager.prefab";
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
            canvas.referencePixelsPerUnit = 64f;

            CanvasScaler scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            scaler.referencePixelsPerUnit = 64f;

            root.AddComponent<UIResolutionManager>();

            GameObject curtainGo = CreateUI("DarkCurtain", root.transform);
            StretchFull(curtainGo);
            Image curtainImg = curtainGo.AddComponent<Image>();
            curtainImg.color = new Color(0.067f, 0.059f, 0.051f, 0f);
            curtainImg.raycastTarget = true;

            Texture2D veinsTex = LoadTexture("Veins/veins_kingdom_tile.png");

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

            Image bg = root.AddComponent<Image>();
            bg.color = MolimoPalette.ObsidianVoid;
            AddVeinsLayer(root.transform, 0.10f, new Vector2(24f, 16f));

            // Logo lockup
            GameObject logoBox = CreateUI("LogoLockup", root.transform);
            logoBox.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, 238f);
            logoBox.GetComponent<RectTransform>().sizeDelta = new Vector2(680f, 210f);

            GameObject crestGo = CreateUI("MenuLogoCrest", logoBox.transform);
            crestGo.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, 68f);
            crestGo.GetComponent<RectTransform>().sizeDelta = new Vector2(144f, 96f);
            Image crestImg = crestGo.AddComponent<Image>();
            crestImg.sprite = LoadSprite("Ornaments/menu_logo_crest.png");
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
            divImg.sprite = LoadSprite("Ornaments/menu_title_divider.png");
            divImg.type = Image.Type.Sliced;

            // Main Buttons Container (5 Official Buttons: NEW GAME, CONTINUE, SETTINGS, CREDITS, QUIT GAME)
            GameObject btnsBox = CreateUI("MainButtonsContainer", root.transform);
            btnsBox.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, -118f);
            btnsBox.GetComponent<RectTransform>().sizeDelta = new Vector2(360f, 344f);
            AddSliced(btnsBox, LoadSprite("Panels/menu_panel_bg.png"), new Color(1f, 1f, 1f, 0.92f));
            AddVeinsLayer(btnsBox.transform, 0.075f, new Vector2(14f, 20f));

            VerticalLayoutGroup vlg = btnsBox.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(28, 28, 24, 24);
            vlg.spacing = 12f;
            vlg.childAlignment = TextAnchor.MiddleCenter;
            vlg.childControlWidth = false;
            vlg.childControlHeight = false;

            Button bNewGame = CreateMenuButton("Btn_NewGame", btnsBox.transform, "NEW GAME");
            Button bContinue = CreateMenuButton("Btn_Continue", btnsBox.transform, "CONTINUE");
            Button bSettings = CreateMenuButton("Btn_Settings", btnsBox.transform, "SETTINGS");
            Button bCredits = CreateMenuButton("Btn_Credits", btnsBox.transform, "CREDITS");
            Button bQuit = CreateMenuButton("Btn_QuitGame", btnsBox.transform, "QUIT GAME");

            // Quiet developer attribution in bottom-left corner
            TMP_Text devAttribution = CreateTMP("DeveloperAttribution", root.transform, "Luluca GameDev", 15f, MolimoPalette.SandDust, TextAlignmentOptions.Left);
            RectTransform devRt = devAttribution.GetComponent<RectTransform>();
            devRt.anchorMin = new Vector2(0f, 0f);
            devRt.anchorMax = new Vector2(0f, 0f);
            devRt.pivot = new Vector2(0f, 0f);
            devRt.anchoredPosition = new Vector2(36f, 28f);
            devRt.sizeDelta = new Vector2(260f, 28f);

            // Settings, Credits & Quit Confirm Modals
            GameObject settingsObj = BuildSettingsSubpanel(root.transform);
            settingsObj.SetActive(false);

            GameObject creditsObj = BuildCreditsSubpanel(root.transform);
            creditsObj.SetActive(false);

            GameObject quitObj = BuildQuitModalSubpanel(root.transform);
            quitObj.SetActive(false);

            MolimoMainMenuController ctrl = root.AddComponent<MolimoMainMenuController>();
            SerializedObject so = new SerializedObject(ctrl);
            so.FindProperty("newGameButton").objectReferenceValue = bNewGame;
            so.FindProperty("continueButton").objectReferenceValue = bContinue;
            so.FindProperty("settingsButton").objectReferenceValue = bSettings;
            so.FindProperty("creditsButton").objectReferenceValue = bCredits;
            so.FindProperty("quitGameButton").objectReferenceValue = bQuit;
            so.FindProperty("mainButtonsContainer").objectReferenceValue = btnsBox;
            so.FindProperty("settingsPanel").objectReferenceValue = settingsObj.GetComponent<MolimoSettingsPanel>();
            so.FindProperty("creditsPanel").objectReferenceValue = creditsObj.GetComponent<MolimoCreditsPanel>();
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
            AddSliced(root, LoadSprite("Panels/panel_chamber_dark.png"), Color.white);
            AddVeinsLayer(root.transform, 0.055f, new Vector2(18f, 36f));

            VerticalLayoutGroup vlg = root.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(18, 18, 16, 16);
            vlg.spacing = 8f;
            vlg.childAlignment = TextAnchor.MiddleCenter;
            vlg.childControlWidth = true;
            vlg.childControlHeight = false;

            Sprite keyNormal = LoadSprite("Buttons/btn_secondary_normal.png");
            Sprite keyPressed = LoadSprite("Buttons/btn_secondary_pressed.png");
            Sprite confirmNormal = LoadSprite("Buttons/btn_primary_normal.png");
            Sprite confirmPressed = LoadSprite("Buttons/btn_primary_pressed.png");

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

            MolimoVirtualKeyboardInput vkbGamepad = root.AddComponent<MolimoVirtualKeyboardInput>();
            SerializedObject vkbPadSo = new SerializedObject(vkbGamepad);
            vkbPadSo.FindProperty("virtualKeyboard").objectReferenceValue = vkb;
            vkbPadSo.ApplyModifiedPropertiesWithoutUndo();

            string path = $"{RootPath}/Prefabs/Registration/Molimo_VirtualKeyboard.prefab";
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

            GameObject panel = CreateUI("RegistrationPanel", root.transform);
            panel.GetComponent<RectTransform>().sizeDelta = new Vector2(980f, 680f);
            AddSliced(panel, LoadSprite("Panels/panel_ancestral_bg.png"), Color.white);
            AddVeinsLayer(panel.transform, 0.075f, new Vector2(36f, 18f));
            AddCornerOrnaments(panel.transform, 10f, 16f);

            TMP_Text title = CreateTMP("TitleText", panel.transform, "PLAYER REGISTRATION", 32f, MolimoPalette.ChampagneGold, TextAlignmentOptions.Center);
            title.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, 286f);
            title.GetComponent<RectTransform>().sizeDelta = new Vector2(760f, 44f);

            GameObject dividerGo = CreateUI("TitleDivider", panel.transform);
            dividerGo.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, 248f);
            dividerGo.GetComponent<RectTransform>().sizeDelta = new Vector2(360f, 22f);
            Image divImg = dividerGo.AddComponent<Image>();
            divImg.sprite = LoadSprite("Ornaments/menu_title_divider.png");
            divImg.type = Image.Type.Sliced;

            TMP_Text prompt = CreateTMP("InstructionText", panel.transform, "ENTER YOUR NAME", 18f, MolimoPalette.AgedParchment, TextAlignmentOptions.Center);
            prompt.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, 212f);
            prompt.GetComponent<RectTransform>().sizeDelta = new Vector2(640f, 28f);

            GameObject nameBox = CreateUI("NameInputFrame", panel.transform);
            nameBox.GetComponent<RectTransform>().anchoredPosition = new Vector2(-58f, 154f);
            nameBox.GetComponent<RectTransform>().sizeDelta = new Vector2(660f, 64f);
            AddSliced(nameBox, LoadSprite("Panels/panel_inspector_inset.png"), Color.white);

            TMP_Text nameDisplay = CreateTMP("NameDisplayText", nameBox.transform, "_", 28f, MolimoPalette.RoyalIvory, TextAlignmentOptions.Left);
            nameDisplay.GetComponent<RectTransform>().anchoredPosition = new Vector2(-42f, 0f);
            nameDisplay.GetComponent<RectTransform>().sizeDelta = new Vector2(520f, 44f);

            // Blinking pixel caret matching Preview
            GameObject caretGo = CreateUI("Caret", nameBox.transform);
            caretGo.GetComponent<RectTransform>().anchoredPosition = new Vector2(180f, 0f);
            caretGo.GetComponent<RectTransform>().sizeDelta = new Vector2(10f, 28f);
            Image caretImg = caretGo.AddComponent<Image>();
            caretImg.color = MolimoPalette.ChampagneGold;
            caretImg.raycastTarget = false;
            CanvasGroup caretCg = caretGo.AddComponent<CanvasGroup>();
            UIAnimationController caretAnim = caretGo.AddComponent<UIAnimationController>();
            SerializedObject caretSo = new SerializedObject(caretAnim);
            caretSo.FindProperty("mode").enumValueIndex = (int)UIAnimationController.PresetMode.CaretBlink;
            caretSo.FindProperty("targetCanvasGroup").objectReferenceValue = caretCg;
            caretSo.ApplyModifiedPropertiesWithoutUndo();

            TMP_Text counterTxt = CreateTMP("CharacterCounter", nameBox.transform, "0 / 16", 18f, MolimoPalette.ChampagneGold, TextAlignmentOptions.Right);
            counterTxt.GetComponent<RectTransform>().anchoredPosition = new Vector2(252f, 0f);
            counterTxt.GetComponent<RectTransform>().sizeDelta = new Vector2(110f, 34f);

            Button clearBtn = CreatePixelButton("Btn_Clear", panel.transform, "CLEAR", LoadSprite("Buttons/btn_secondary_normal.png"), MolimoPalette.RoyalIvory, new Vector2(128f, 64f));
            clearBtn.GetComponent<RectTransform>().anchoredPosition = new Vector2(354f, 154f);

            TMP_Text feedback = CreateTMP("ValidationFeedback", panel.transform, "Use o D-Pad / Analógico · [A] Selecionar · [B] Apagar · [RB] Confirmar", 15f, MolimoPalette.AgedParchment, TextAlignmentOptions.Center);
            feedback.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, 98f);
            feedback.GetComponent<RectTransform>().sizeDelta = new Vector2(840f, 26f);

            GameObject vkbPrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{RootPath}/Prefabs/Registration/Molimo_VirtualKeyboard.prefab");
            GameObject vkbInst = (GameObject)PrefabUtility.InstantiatePrefab(vkbPrefab, panel.transform);
            vkbInst.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, -86f);

            Button backBtn = CreatePixelButton("Btn_Back", panel.transform, "BACK TO MAIN MENU", LoadSprite("Buttons/btn_secondary_normal.png"), MolimoPalette.AgedParchment, new Vector2(240f, 52f));
            backBtn.GetComponent<RectTransform>().anchoredPosition = new Vector2(-260f, -286f);

            Button newGameBtn = CreatePixelButton("Btn_NewGame", panel.transform, "NEW GAME", LoadSprite("Buttons/btn_primary_normal.png"), MolimoPalette.ObsidianVoid, new Vector2(300f, 54f));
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

            MolimoVirtualKeyboardInput vkbPad = vkbInst.GetComponent<MolimoVirtualKeyboardInput>();
            if (vkbPad != null)
            {
                SerializedObject vkbPadSo = new SerializedObject(vkbPad);
                vkbPadSo.FindProperty("registrationController").objectReferenceValue = ctrl;
                vkbPadSo.ApplyModifiedPropertiesWithoutUndo();
            }

            string path = $"{RootPath}/Prefabs/Registration/Molimo_PlayerRegistration.prefab";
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
            AddVeinsLayer(root.transform, 0.10f, new Vector2(18f, 14f));

            // Full Preview Logo Lockup (Crest + MOLIMO + A LUZ ETERNA + Divider)
            GameObject logoBox = CreateUI("LogoLockup", root.transform);
            logoBox.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, 224f);
            logoBox.GetComponent<RectTransform>().sizeDelta = new Vector2(640f, 200f);

            GameObject crest = CreateUI("LoadingCrest", logoBox.transform);
            crest.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, 66f);
            crest.GetComponent<RectTransform>().sizeDelta = new Vector2(124f, 84f);
            Image crestImg = crest.AddComponent<Image>();
            crestImg.sprite = LoadSprite("Ornaments/menu_logo_crest.png");
            crestImg.preserveAspect = true;

            TMP_Text logoTitle = CreateTMP("Title_MOLIMO", logoBox.transform, "MOLIMO", 56f, MolimoPalette.RoyalIvory, TextAlignmentOptions.Center);
            logoTitle.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, -6f);
            logoTitle.GetComponent<RectTransform>().sizeDelta = new Vector2(560f, 66f);

            TMP_Text logoSub = CreateTMP("Subtitle_LuzEterna", logoBox.transform, "A LUZ ETERNA", 20f, MolimoPalette.ChampagneGold, TextAlignmentOptions.Center);
            logoSub.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, -50f);
            logoSub.GetComponent<RectTransform>().sizeDelta = new Vector2(480f, 28f);

            GameObject divGo = CreateUI("TitleDivider", logoBox.transform);
            divGo.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, -80f);
            divGo.GetComponent<RectTransform>().sizeDelta = new Vector2(320f, 24f);
            Image divImg = divGo.AddComponent<Image>();
            divImg.sprite = LoadSprite("Ornaments/menu_title_divider.png");
            divImg.type = Image.Type.Sliced;

            TMP_Text loadingTxt = CreateTMP("LoadingIndicator", root.transform, "LOADING...", 24f, MolimoPalette.ChampagneGold, TextAlignmentOptions.Left);
            loadingTxt.GetComponent<RectTransform>().anchoredPosition = new Vector2(-170f, 22f);
            loadingTxt.GetComponent<RectTransform>().sizeDelta = new Vector2(340f, 36f);

            TMP_Text pctTxt = CreateTMP("PercentageText", root.transform, "0%", 24f, MolimoPalette.RoyalIvory, TextAlignmentOptions.Right);
            pctTxt.GetComponent<RectTransform>().anchoredPosition = new Vector2(260f, 22f);
            pctTxt.GetComponent<RectTransform>().sizeDelta = new Vector2(140f, 36f);

            // 20-segment Progress Bar matching Preview
            GameObject barFrame = CreateUI("LoadingBarFrame", root.transform);
            barFrame.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, -24f);
            barFrame.GetComponent<RectTransform>().sizeDelta = new Vector2(680f, 44f);
            AddSliced(barFrame, LoadSprite("Borders/loading_bar_frame.png"), Color.white);

            GameObject segRow = CreateUI("Segments", barFrame.transform);
            StretchFull(segRow, 8f);
            HorizontalLayoutGroup hlg = segRow.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 4f;
            hlg.childForceExpandWidth = true;
            hlg.childForceExpandHeight = true;

            Sprite emptySeg = LoadSprite("Textures/loading_bar_segment_bg.png");
            Sprite fillSeg = LoadSprite("Textures/loading_bar_fill_champagne.png");
            List<Image> segImages = new List<Image>();
            for (int i = 0; i < 20; i++)
            {
                GameObject seg = CreateUI($"Seg_{i:00}", segRow.transform);
                Image segImg = AddSliced(seg, emptySeg, Color.white);
                segImages.Add(segImg);
            }

            // Tip Box
            GameObject tipBox = CreateUI("TipBox", root.transform);
            tipBox.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, -200f);
            tipBox.GetComponent<RectTransform>().sizeDelta = new Vector2(720f, 92f);
            AddSliced(tipBox, LoadSprite("Panels/loading_tip_bg.png"), Color.white);
            AddVeinsLayer(tipBox.transform, 0.06f, new Vector2(40f, 20f));
            AddCornerOrnaments(tipBox.transform, 6f, 10f);

            TMP_Text tipHeader = CreateTMP("TipHeader", tipBox.transform, "CONSELHO DE LUZ", 12f, MolimoPalette.ChampagneGold, TextAlignmentOptions.Center);
            tipHeader.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, 22f);
            tipHeader.GetComponent<RectTransform>().sizeDelta = new Vector2(640f, 20f);

            TMP_Text tipTxt = CreateTMP("TipText", tipBox.transform, "Explore o reino e descubra os segredos esquecidos.", 17f, MolimoPalette.AgedParchment, TextAlignmentOptions.Center);
            tipTxt.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, -10f);
            tipTxt.GetComponent<RectTransform>().sizeDelta = new Vector2(640f, 44f);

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

            string path = $"{RootPath}/Prefabs/Loading/Molimo_LoadingScreen.prefab";
            GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, path);
            UnityEngine.Object.DestroyImmediate(root);
            return saved;
        }

        private static GameObject BuildWorldMapPrefab()
        {
            GameObject root = new GameObject("Molimo_WorldMap", typeof(RectTransform));
            root.GetComponent<RectTransform>().sizeDelta = new Vector2(1280f, 700f);
            AddSliced(root, LoadSprite("Borders/map_main_frame.png"), Color.white);
            AddVeinsLayer(root.transform, 0.08f, new Vector2(12f, 16f));
            AddCornerOrnaments(root.transform, 10f, 16f);

            GameObject headerIcon = CreateUI("HeaderIcon", root.transform);
            headerIcon.GetComponent<RectTransform>().anchoredPosition = new Vector2(-566f, 304f);
            headerIcon.GetComponent<RectTransform>().sizeDelta = new Vector2(22f, 22f);
            Image hIconImg = headerIcon.AddComponent<Image>();
            hIconImg.sprite = LoadSprite("Icons/map_marker_important.png");
            hIconImg.preserveAspect = true;

            TMP_Text header = CreateTMP("WorldMapTitle", root.transform, "MAPA DO REINO — ARTEFACTO CARTOGRÁFICO", 22f, MolimoPalette.ChampagneGold, TextAlignmentOptions.Left);
            header.GetComponent<RectTransform>().anchoredPosition = new Vector2(-280f, 304f);
            header.GetComponent<RectTransform>().sizeDelta = new Vector2(530f, 32f);

            GameObject viewport = CreateUI("MapViewport", root.transform);
            viewport.GetComponent<RectTransform>().anchoredPosition = new Vector2(-150f, -20f);
            viewport.GetComponent<RectTransform>().sizeDelta = new Vector2(880f, 560f);
            viewport.AddComponent<RectMask2D>();
            AddSliced(viewport, LoadSprite("Panels/panel_chamber_dark.png"), Color.white);

            GameObject content = CreateUI("MapContent", viewport.transform);
            content.GetComponent<RectTransform>().sizeDelta = new Vector2(1580f, 1020f);
            Image cartography = content.AddComponent<Image>();
            cartography.sprite = LoadSprite("Backgrounds/map_canvas_placeholder_bg.png");
            cartography.type = Image.Type.Tiled;

            // Sample Regions (matching Preview 5 sectors)
            Sprite exploredFrame = LoadSprite("Borders/map_region_explored_frame.png");
            Sprite discoveredFrame = LoadSprite("Borders/map_region_discovered_frame.png");
            Sprite unknownVeil = LoadSprite("Borders/map_region_unknown_veil.png");

            CreateVisualMapRegion(content.transform, "Region_Central", "SEC-01 · Setor Central", "EXPLORADA", exploredFrame, new Vector2(0f, 0f), new Vector2(320f, 220f));
            CreateVisualMapRegion(content.transform, "Region_North", "SEC-02 · Setor Norte", "DESCOBERTA", discoveredFrame, new Vector2(0f, 250f), new Vector2(300f, 190f));
            CreateVisualMapRegion(content.transform, "Region_East", "SEC-03 · Setor Este", "EXPLORADA", exploredFrame, new Vector2(350f, 0f), new Vector2(290f, 220f));
            CreateVisualMapRegion(content.transform, "Region_West", "SEC-04 · Área Não Revelada", "DESCONHECIDA", unknownVeil, new Vector2(-350f, 0f), new Vector2(290f, 230f));
            CreateVisualMapRegion(content.transform, "Region_South", "SEC-05 · Setor Sul", "DESCOBERTA", discoveredFrame, new Vector2(0f, -250f), new Vector2(300f, 190f));

            // Sample Configurable Markers
            CreateVisualMapMarker(content.transform, "Marker_Objective", LoadSprite("Icons/map_marker_objective.png"), "Objetivo Principal", new Vector2(0f, 260f));
            CreateVisualMapMarker(content.transform, "Marker_Important", LoadSprite("Icons/map_marker_important.png"), "Área Importante", new Vector2(-80f, 25f));
            CreateVisualMapMarker(content.transform, "Marker_POI_East", LoadSprite("Icons/map_marker_poi.png"), "Ponto de Interesse A", new Vector2(360f, 10f));
            CreateVisualMapMarker(content.transform, "Marker_Locked", LoadSprite("Icons/map_marker_locked.png"), "Região Bloqueada", new Vector2(10f, -245f));

            // Kim Marker
            GameObject kimMarker = CreateUI("KimMarker", content.transform);
            kimMarker.GetComponent<RectTransform>().sizeDelta = new Vector2(40f, 40f);
            Image kimImg = kimMarker.AddComponent<Image>();
            kimImg.sprite = LoadSprite("Icons/map_marker_kim.png");
            kimImg.preserveAspect = true;

            // Overlay Top-Left: MapLegend
            GameObject legendObj = CreateUI("MapLegend", viewport.transform);
            RectTransform legRt = legendObj.GetComponent<RectTransform>();
            legRt.anchorMin = new Vector2(0f, 1f);
            legRt.anchorMax = new Vector2(0f, 1f);
            legRt.pivot = new Vector2(0f, 1f);
            legRt.anchoredPosition = new Vector2(14f, -14f);
            legRt.sizeDelta = new Vector2(236f, 232f);
            AddSliced(legendObj, LoadSprite("Panels/map_legend_bg.png"), Color.white);
            AddVeinsLayer(legendObj.transform, 0.07f, new Vector2(8f, 12f));

            TMP_Text legHeader = CreateTMP("LegendHeader", legendObj.transform, "LEGENDA", 14f, MolimoPalette.ChampagneGold);
            legHeader.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, 94f);
            legHeader.GetComponent<RectTransform>().sizeDelta = new Vector2(204f, 22f);

            GameObject legContent = CreateUI("LegendRows", legendObj.transform);
            legContent.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, -14f);
            legContent.GetComponent<RectTransform>().sizeDelta = new Vector2(210f, 186f);
            VerticalLayoutGroup legVlg = legContent.AddComponent<VerticalLayoutGroup>();
            legVlg.spacing = 4f;
            legVlg.childControlWidth = true;
            legVlg.childControlHeight = false;

            var legendRows = new List<MolimoWorldMapLegendView.LegendItemRow>
            {
                BuildLegendRow(legContent.transform, "kim", "Kim — Posição atual", LoadSprite("Icons/map_marker_kim.png")),
                BuildLegendRow(legContent.transform, "objective", "Objetivo principal", LoadSprite("Icons/map_marker_objective.png")),
                BuildLegendRow(legContent.transform, "poi", "Ponto de interesse", LoadSprite("Icons/map_marker_poi.png")),
                BuildLegendRow(legContent.transform, "important", "Área importante", LoadSprite("Icons/map_marker_important.png")),
                BuildLegendRow(legContent.transform, "locked", "Região bloqueada", LoadSprite("Icons/map_marker_locked.png")),
                BuildLegendRow(legContent.transform, "explored", "Região explorada", exploredFrame),
                BuildLegendRow(legContent.transform, "unknown", "Região desconhecida", unknownVeil)
            };

            MolimoWorldMapLegendView legendComp = legendObj.AddComponent<MolimoWorldMapLegendView>();
            SerializedObject legSo = new SerializedObject(legendComp);
            legSo.FindProperty("legendContainer").objectReferenceValue = legContent;
            SerializedProperty entriesProp = legSo.FindProperty("entries");
            entriesProp.arraySize = legendRows.Count;
            for (int i = 0; i < legendRows.Count; i++)
            {
                SerializedProperty el = entriesProp.GetArrayElementAtIndex(i);
                el.FindPropertyRelative("itemId").stringValue = legendRows[i].itemId;
                el.FindPropertyRelative("label").stringValue = legendRows[i].label;
                el.FindPropertyRelative("symbolSprite").objectReferenceValue = legendRows[i].symbolSprite;
                el.FindPropertyRelative("visible").boolValue = true;
                el.FindPropertyRelative("rowRoot").objectReferenceValue = legendRows[i].rowRoot;
                el.FindPropertyRelative("iconImage").objectReferenceValue = legendRows[i].iconImage;
                el.FindPropertyRelative("labelText").objectReferenceValue = legendRows[i].labelText;
            }
            legSo.ApplyModifiedPropertiesWithoutUndo();

            // Compass Rose + N/S/E/O Controls bottom-left of viewport
            GameObject compass = CreateUI("CompassRose", viewport.transform);
            RectTransform cmpRt = compass.GetComponent<RectTransform>();
            cmpRt.anchorMin = new Vector2(0f, 0f);
            cmpRt.anchorMax = new Vector2(0f, 0f);
            cmpRt.pivot = new Vector2(0f, 0f);
            cmpRt.anchoredPosition = new Vector2(20f, 20f);
            cmpRt.sizeDelta = new Vector2(142f, 142f);
            Image compassImg = compass.AddComponent<Image>();
            compassImg.sprite = LoadSprite("Ornaments/map_compass_rose_base.png");

            Sprite dirNormal = LoadSprite("Buttons/map_dir_btn_normal.png");
            Button nBtn = CreatePixelButton("Btn_North", compass.transform, "N", dirNormal, MolimoPalette.RoyalIvory, new Vector2(36f, 36f));
            nBtn.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, 52f);
            Button sBtn = CreatePixelButton("Btn_South", compass.transform, "S", dirNormal, MolimoPalette.RoyalIvory, new Vector2(36f, 36f));
            sBtn.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, -52f);
            Button eBtn = CreatePixelButton("Btn_East", compass.transform, "E", dirNormal, MolimoPalette.RoyalIvory, new Vector2(36f, 36f));
            eBtn.GetComponent<RectTransform>().anchoredPosition = new Vector2(52f, 0f);
            Button wBtn = CreatePixelButton("Btn_West", compass.transform, "O", dirNormal, MolimoPalette.RoyalIvory, new Vector2(36f, 36f));
            wBtn.GetComponent<RectTransform>().anchoredPosition = new Vector2(-52f, 0f);

            // Right Info Panel
            GameObject infoObj = CreateUI("MapInfoPanel", root.transform);
            infoObj.GetComponent<RectTransform>().anchoredPosition = new Vector2(455f, -20f);
            infoObj.GetComponent<RectTransform>().sizeDelta = new Vector2(310f, 560f);
            AddSliced(infoObj, LoadSprite("Panels/map_info_panel_bg.png"), Color.white);
            AddVeinsLayer(infoObj.transform, 0.065f, new Vector2(18f, 24f));

            TMP_Text rName = CreateTMP("RegionName", infoObj.transform, "Setor Cartográfico 01", 21f, MolimoPalette.RoyalIvory);
            rName.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, 224f);
            rName.GetComponent<RectTransform>().sizeDelta = new Vector2(264f, 44f);

            TMP_Text rState = CreateTMP("ExplorationState", infoObj.transform, "EXPLORADA · EXPLORED", 13f, MolimoPalette.ChampagneGold);
            rState.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, 182f);
            rState.GetComponent<RectTransform>().sizeDelta = new Vector2(264f, 22f);

            TMP_Text rDesc = CreateTMP("Description", infoObj.transform, "Área demonstrativa explorada. Pronta para receber a cartografia definitiva.", 15f, MolimoPalette.AgedParchment);
            rDesc.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, 40f);
            rDesc.GetComponent<RectTransform>().sizeDelta = new Vector2(264f, 200f);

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
            mapSo.FindProperty("dirActiveSprite").objectReferenceValue = LoadSprite("Buttons/map_dir_btn_active.png");
            mapSo.FindProperty("dirDisabledSprite").objectReferenceValue = LoadSprite("Buttons/map_dir_btn_disabled.png");
            mapSo.FindProperty("kimMarkerRect").objectReferenceValue = kimMarker.GetComponent<RectTransform>();
            mapSo.FindProperty("infoPanel").objectReferenceValue = infoComp;
            mapSo.FindProperty("legendView").objectReferenceValue = legendComp;
            mapSo.ApplyModifiedPropertiesWithoutUndo();

            string path = $"{RootPath}/Prefabs/Map/Molimo_WorldMap.prefab";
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
            AddSliced(card, LoadSprite("Panels/menu_panel_bg.png"), Color.white);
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

            string path = $"{RootPath}/Prefabs/HUD/Molimo_PauseMenu.prefab";
            GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, path);
            UnityEngine.Object.DestroyImmediate(root);
            return saved;
        }

        private static void BuildMainMenuScene(string scenePath)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            CreateEventSystem();
            EnsureSceneManagers();

            Canvas canvas = CreateRootCanvas("Molimo_MainMenu_Canvas", out Transform safeRoot);
            GameObject menuPrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{RootPath}/Prefabs/MainMenu/Molimo_MainMenu.prefab");
            GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(menuPrefab, safeRoot);
            AttachNavigator(canvas.gameObject, inst);

            EditorSceneManager.SaveScene(scene, scenePath);
        }

        private static void BuildPlayerRegistrationScene(string scenePath)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            CreateEventSystem();
            EnsureSceneManagers();

            Canvas canvas = CreateRootCanvas("Molimo_Registration_Canvas", out Transform safeRoot);
            GameObject regPrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{RootPath}/Prefabs/Registration/Molimo_PlayerRegistration.prefab");
            GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(regPrefab, safeRoot);
            AttachNavigator(canvas.gameObject, inst);

            EditorSceneManager.SaveScene(scene, scenePath);
        }

        private static void BuildLoadingScene(string scenePath)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            CreateEventSystem();
            EnsureSceneManagers();

            Canvas canvas = CreateRootCanvas("Molimo_Loading_Canvas", out Transform safeRoot);
            GameObject loadPrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{RootPath}/Prefabs/Loading/Molimo_LoadingScreen.prefab");
            PrefabUtility.InstantiatePrefab(loadPrefab, safeRoot);

            EditorSceneManager.SaveScene(scene, scenePath);
        }

        private static void BuildGameplayUIScene(string scenePath)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            CreateEventSystem();
            EnsureSceneManagers();

            Canvas canvas = CreateRootCanvas("Molimo_GameplayUI_Canvas", out Transform safeRoot);

            GameObject bgGo = CreateUI("GameplayBackdrop", canvas.transform);
            StretchFull(bgGo);
            bgGo.transform.SetAsFirstSibling();
            Image bgImg = bgGo.AddComponent<Image>();
            bgImg.sprite = LoadSprite("Backgrounds/hud_ruins_backdrop.png");
            bgImg.color = new Color(0.85f, 0.85f, 0.85f, 1f);

            GameObject hud = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>($"{RootPath}/Prefabs/HUD/Molimo_HUD.prefab"), safeRoot);
            GameObject inv = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>($"{RootPath}/Prefabs/Inventory/Molimo_Inventory.prefab"), safeRoot);
            GameObject equip = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>($"{RootPath}/Prefabs/Equipment/Molimo_Equipment.prefab"), safeRoot);
            GameObject shop = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>($"{RootPath}/Prefabs/Shop/Molimo_Shop.prefab"), safeRoot);
            GameObject map = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>($"{RootPath}/Prefabs/Map/Molimo_WorldMap.prefab"), safeRoot);
            GameObject pause = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>($"{RootPath}/Prefabs/HUD/Molimo_PauseMenu.prefab"), safeRoot);
            GameObject modal = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>($"{RootPath}/Prefabs/Common/Molimo_ConfirmationModal.prefab"), safeRoot);
            GameObject tooltip = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>($"{RootPath}/Prefabs/Common/Molimo_Tooltip.prefab"), safeRoot);

            inv.SetActive(false);
            equip.SetActive(false);
            shop.SetActive(false);
            map.SetActive(false);
            pause.SetActive(false);
            modal.SetActive(false);
            tooltip.SetActive(false);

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

            BuildGameplayShortcutStrip(safeRoot, mgr);

            GameObject playerInputGo = new GameObject("Molimo_PlayerInput");
            MolimoPlayerInputController playerInput = playerInputGo.AddComponent<MolimoPlayerInputController>();
            SerializedObject pSo = new SerializedObject(playerInput);
            pSo.FindProperty("hudController").objectReferenceValue = hud.GetComponent<MolimoHudController>();
            pSo.FindProperty("inputSettings").objectReferenceValue = AssetDatabase.LoadAssetAtPath<MolimoInputSettings>($"{RootPath}/Settings/MolimoInputSettings.asset");
            pSo.ApplyModifiedPropertiesWithoutUndo();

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
            AddSliced(strip, LoadSprite("Panels/panel_simple_bg.png"), Color.white);

            HorizontalLayoutGroup hlg = strip.AddComponent<HorizontalLayoutGroup>();
            hlg.padding = new RectOffset(8, 8, 6, 6);
            hlg.spacing = 6f;
            hlg.childAlignment = TextAnchor.MiddleCenter;

            Sprite btn = LoadSprite("Buttons/btn_secondary_normal.png");
            Button bHud = CreatePixelButton("Btn_HUD", strip.transform, "HUD", btn, MolimoPalette.RoyalIvory, new Vector2(90f, 34f));
            Button bMap = CreatePixelButton("Btn_Map", strip.transform, "Mapa [View]", btn, MolimoPalette.RoyalIvory, new Vector2(118f, 34f));
            Button bInv = CreatePixelButton("Btn_Inv", strip.transform, "Mochila", btn, MolimoPalette.RoyalIvory, new Vector2(102f, 34f));
            Button bEq = CreatePixelButton("Btn_Equip", strip.transform, "Equip.", btn, MolimoPalette.RoyalIvory, new Vector2(96f, 34f));
            Button bShop = CreatePixelButton("Btn_Shop", strip.transform, "Loja", btn, MolimoPalette.RoyalIvory, new Vector2(88f, 34f));
            Button bPause = CreatePixelButton("Btn_Pause", strip.transform, "Pausa [Start]", btn, MolimoPalette.ChampagneGold, new Vector2(130f, 34f));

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
            GameObject inputPrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{RootPath}/Prefabs/Common/Molimo_InputManager.prefab");
            if (inputPrefab != null) PrefabUtility.InstantiatePrefab(inputPrefab);

            GameObject sessionPrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{RootPath}/Prefabs/Common/Molimo_GameSessionManager.prefab");
            if (sessionPrefab != null) PrefabUtility.InstantiatePrefab(sessionPrefab);

            GameObject transitionPrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{RootPath}/Prefabs/Transitions/Molimo_TransitionCanvas.prefab");
            if (transitionPrefab != null) PrefabUtility.InstantiatePrefab(transitionPrefab);

            GameObject audioPrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{RootPath}/Prefabs/Common/Molimo_UIAudioManager.prefab");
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
            panel.GetComponent<RectTransform>().sizeDelta = new Vector2(620f, 440f);
            AddSliced(panel, LoadSprite("Panels/menu_panel_bg.png"), Color.white);
            AddVeinsLayer(panel.transform, 0.08f, new Vector2(36f, 14f));

            TMP_Text header = CreateTMP("SettingsTitle", panel.transform, "SETTINGS", 26f, MolimoPalette.ChampagneGold, TextAlignmentOptions.Left);
            header.GetComponent<RectTransform>().anchoredPosition = new Vector2(-180f, 178f);
            header.GetComponent<RectTransform>().sizeDelta = new Vector2(220f, 36f);

            // Audio Sliders matching Preview
            Slider masterSlider = CreatePixelSlider("MasterVolumeSlider", panel.transform, "Master Volume", 0.85f, new Vector2(140f, 100f));
            Slider musicSlider = CreatePixelSlider("MusicVolumeSlider", panel.transform, "Music Volume", 0.75f, new Vector2(140f, 40f));
            Slider sfxSlider = CreatePixelSlider("SfxVolumeSlider", panel.transform, "SFX Volume", 0.85f, new Vector2(140f, -20f));

            // Toggles
            Toggle fullscreenToggle = CreatePixelToggle("FullscreenToggle", panel.transform, "Fullscreen", true, new Vector2(-140f, 90f));
            Toggle vsyncToggle = CreatePixelToggle("VSyncToggle", panel.transform, "VSync", true, new Vector2(-140f, 40f));

            Button applyBtn = CreatePixelButton("Btn_Apply", panel.transform, "APPLY", LoadSprite("Buttons/btn_primary_normal.png"), MolimoPalette.ObsidianVoid, new Vector2(180f, 46f));
            applyBtn.GetComponent<RectTransform>().anchoredPosition = new Vector2(180f, -166f);

            Button backBtn = CreatePixelButton("Btn_Back", panel.transform, "BACK", LoadSprite("Buttons/btn_secondary_normal.png"), MolimoPalette.RoyalIvory, new Vector2(180f, 46f));
            backBtn.GetComponent<RectTransform>().anchoredPosition = new Vector2(-20f, -166f);

            MolimoSettingsPanel settings = panel.AddComponent<MolimoSettingsPanel>();
            SerializedObject so = new SerializedObject(settings);
            so.FindProperty("fullscreenToggle").objectReferenceValue = fullscreenToggle;
            so.FindProperty("vsyncToggle").objectReferenceValue = vsyncToggle;
            so.FindProperty("masterVolumeSlider").objectReferenceValue = masterSlider;
            so.FindProperty("musicVolumeSlider").objectReferenceValue = musicSlider;
            so.FindProperty("sfxVolumeSlider").objectReferenceValue = sfxSlider;
            so.FindProperty("applyButton").objectReferenceValue = applyBtn;
            so.FindProperty("backButton").objectReferenceValue = backBtn;
            so.ApplyModifiedPropertiesWithoutUndo();
            return panel;
        }

        private static GameObject BuildCreditsSubpanel(Transform parent)
        {
            GameObject panel = CreateUI("CreditsPanel", parent);
            panel.GetComponent<RectTransform>().sizeDelta = new Vector2(560f, 420f);
            AddSliced(panel, LoadSprite("Panels/menu_panel_bg.png"), Color.white);
            AddVeinsLayer(panel.transform, 0.08f, new Vector2(52f, 24f));

            TMP_Text header = CreateTMP("CreditsTitle", panel.transform, "CREDITS", 26f, MolimoPalette.ChampagneGold, TextAlignmentOptions.Left);
            header.GetComponent<RectTransform>().anchoredPosition = new Vector2(-150f, 166f);
            header.GetComponent<RectTransform>().sizeDelta = new Vector2(220f, 36f);

            TMP_Text titleVal = CreateCreditRow(panel.transform, "Game Title", "MOLIMO — A Luz Eterna", 104f, MolimoPalette.RoyalIvory);
            TMP_Text devVal = CreateCreditRow(panel.transform, "Game Developer", "Luluca GameDev", 62f, MolimoPalette.ChampagneGold);
            TMP_Text progVal = CreateCreditRow(panel.transform, "Programming", "A preencher", 20f, MolimoPalette.AgedParchment);
            TMP_Text artVal = CreateCreditRow(panel.transform, "Art Direction", "A preencher", -22f, MolimoPalette.AgedParchment);
            TMP_Text musicVal = CreateCreditRow(panel.transform, "Music & Sound", "A preencher", -64f, MolimoPalette.AgedParchment);
            TMP_Text thanksVal = CreateCreditRow(panel.transform, "Special Thanks", "A preencher", -106f, MolimoPalette.AgedParchment);

            Button backBtn = CreatePixelButton("Btn_Back", panel.transform, "BACK", LoadSprite("Buttons/btn_secondary_normal.png"), MolimoPalette.RoyalIvory, new Vector2(160f, 44f));
            backBtn.GetComponent<RectTransform>().anchoredPosition = new Vector2(160f, -162f);

            MolimoCreditsPanel credits = panel.AddComponent<MolimoCreditsPanel>();
            SerializedObject so = new SerializedObject(credits);
            so.FindProperty("gameTitleText").objectReferenceValue = titleVal;
            so.FindProperty("gameDeveloperText").objectReferenceValue = devVal;
            so.FindProperty("programmingText").objectReferenceValue = progVal;
            so.FindProperty("artDirectionText").objectReferenceValue = artVal;
            so.FindProperty("musicAndSoundText").objectReferenceValue = musicVal;
            so.FindProperty("specialThanksText").objectReferenceValue = thanksVal;
            so.FindProperty("backButton").objectReferenceValue = backBtn;
            so.ApplyModifiedPropertiesWithoutUndo();
            return panel;
        }

        private static TMP_Text CreateCreditRow(Transform parent, string label, string value, float y, Color valColor)
        {
            TMP_Text lbl = CreateTMP($"Label_{label}", parent, label, 15f, MolimoPalette.SandDust, TextAlignmentOptions.Left);
            lbl.GetComponent<RectTransform>().anchoredPosition = new Vector2(-130f, y);
            lbl.GetComponent<RectTransform>().sizeDelta = new Vector2(210f, 26f);

            TMP_Text val = CreateTMP($"Value_{label}", parent, value, 16f, valColor, TextAlignmentOptions.Right);
            val.GetComponent<RectTransform>().anchoredPosition = new Vector2(110f, y);
            val.GetComponent<RectTransform>().sizeDelta = new Vector2(260f, 26f);
            return val;
        }

        private static GameObject BuildQuitModalSubpanel(Transform parent)
        {
            GameObject modal = CreateUI("QuitConfirmModal", parent);
            modal.GetComponent<RectTransform>().sizeDelta = new Vector2(460f, 230f);
            AddSliced(modal, LoadSprite("Panels/window_confirm_bg.png"), Color.white);
            AddVeinsLayer(modal.transform, 0.08f, new Vector2(12f, 12f));

            TMP_Text msg = CreateTMP("QuitMessage", modal.transform, "Are you sure you want to quit?", 20f, MolimoPalette.RoyalIvory, TextAlignmentOptions.Center);
            msg.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, 42f);
            msg.GetComponent<RectTransform>().sizeDelta = new Vector2(400f, 52f);

            Button yesBtn = CreatePixelButton("Btn_Yes", modal.transform, "YES", LoadSprite("Buttons/btn_danger_normal.png"), MolimoPalette.RoyalIvory, new Vector2(150f, 44f));
            yesBtn.GetComponent<RectTransform>().anchoredPosition = new Vector2(-90f, -54f);

            Button noBtn = CreatePixelButton("Btn_No", modal.transform, "NO", LoadSprite("Buttons/btn_secondary_normal.png"), MolimoPalette.RoyalIvory, new Vector2(150f, 44f));
            noBtn.GetComponent<RectTransform>().anchoredPosition = new Vector2(90f, -54f);

            MolimoQuitConfirmModal comp = modal.AddComponent<MolimoQuitConfirmModal>();
            SerializedObject so = new SerializedObject(comp);
            so.FindProperty("messageText").objectReferenceValue = msg;
            so.FindProperty("yesButton").objectReferenceValue = yesBtn;
            so.FindProperty("noButton").objectReferenceValue = noBtn;
            so.ApplyModifiedPropertiesWithoutUndo();
            return modal;
        }

        private static Slider CreatePixelSlider(string name, Transform parent, string label, float initialValue, Vector2 pos)
        {
            GameObject root = CreateUI(name, parent);
            root.GetComponent<RectTransform>().anchoredPosition = pos;
            root.GetComponent<RectTransform>().sizeDelta = new Vector2(240f, 44f);

            TMP_Text lbl = CreateTMP("Label", root.transform, label, 14f, MolimoPalette.AgedParchment);
            lbl.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, 14f);
            lbl.GetComponent<RectTransform>().sizeDelta = new Vector2(240f, 18f);

            GameObject track = CreateUI("Background", root.transform);
            track.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, -8f);
            track.GetComponent<RectTransform>().sizeDelta = new Vector2(240f, 16f);
            AddSliced(track, LoadSprite("Buttons/menu_slider_track.png"), Color.white);

            GameObject fillArea = CreateUI("FillArea", track.transform);
            StretchFull(fillArea, 2f);
            GameObject fill = CreateUI("Fill", fillArea.transform);
            StretchFull(fill);
            Image fillImg = AddSliced(fill, LoadSprite("Buttons/menu_slider_fill.png"), Color.white);

            Slider slider = root.AddComponent<Slider>();
            slider.fillRect = fill.GetComponent<RectTransform>();
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.value = initialValue;
            return slider;
        }

        private static Toggle CreatePixelToggle(string name, Transform parent, string label, bool isOn, Vector2 pos)
        {
            GameObject root = CreateUI(name, parent);
            root.GetComponent<RectTransform>().anchoredPosition = pos;
            root.GetComponent<RectTransform>().sizeDelta = new Vector2(220f, 34f);

            TMP_Text lbl = CreateTMP("Label", root.transform, label, 15f, MolimoPalette.AgedParchment);
            lbl.GetComponent<RectTransform>().anchoredPosition = new Vector2(-30f, 0f);
            lbl.GetComponent<RectTransform>().sizeDelta = new Vector2(150f, 26f);

            GameObject box = CreateUI("Background", root.transform);
            box.GetComponent<RectTransform>().anchoredPosition = new Vector2(80f, 0f);
            box.GetComponent<RectTransform>().sizeDelta = new Vector2(28f, 28f);
            AddSliced(box, LoadSprite("Buttons/menu_toggle_off.png"), Color.white);

            GameObject check = CreateUI("Checkmark", box.transform);
            StretchFull(check);
            Image checkImg = AddSliced(check, LoadSprite("Buttons/menu_toggle_on.png"), Color.white);

            Toggle toggle = root.AddComponent<Toggle>();
            toggle.graphic = checkImg;
            toggle.isOn = isOn;
            return toggle;
        }

        private static void CreateVisualMapRegion(Transform parent, string name, string title, string stateLabel, Sprite frameSprite, Vector2 pos, Vector2 size)
        {
            GameObject go = CreateUI(name, parent);
            go.GetComponent<RectTransform>().anchoredPosition = pos;
            go.GetComponent<RectTransform>().sizeDelta = size;
            AddSliced(go, frameSprite, Color.white);

            TMP_Text lbl = CreateTMP("RegionTitle", go.transform, title, 15f, MolimoPalette.RoyalIvory, TextAlignmentOptions.Left);
            lbl.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, -size.y * 0.34f);
            lbl.GetComponent<RectTransform>().sizeDelta = new Vector2(size.x - 24f, 24f);

            TMP_Text st = CreateTMP("StateBadge", go.transform, stateLabel, 12f, MolimoPalette.ChampagneGold, TextAlignmentOptions.Right);
            st.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, size.y * 0.34f);
            st.GetComponent<RectTransform>().sizeDelta = new Vector2(size.x - 24f, 20f);
        }

        private static void CreateVisualMapMarker(Transform parent, string name, Sprite iconSprite, string label, Vector2 pos)
        {
            GameObject go = CreateUI(name, parent);
            go.GetComponent<RectTransform>().anchoredPosition = pos;
            go.GetComponent<RectTransform>().sizeDelta = new Vector2(36f, 36f);
            Image img = go.AddComponent<Image>();
            img.sprite = iconSprite;
            img.preserveAspect = true;

            TMP_Text lbl = CreateTMP("Label", go.transform, label, 12f, MolimoPalette.AgedParchment, TextAlignmentOptions.Center);
            lbl.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, -26f);
            lbl.GetComponent<RectTransform>().sizeDelta = new Vector2(180f, 18f);
        }

        private static MolimoWorldMapLegendView.LegendItemRow BuildLegendRow(Transform parent, string itemId, string label, Sprite symbol)
        {
            GameObject row = CreateUI($"Legend_{itemId}", parent);
            row.GetComponent<RectTransform>().sizeDelta = new Vector2(204f, 22f);

            GameObject iconGo = CreateUI("Icon", row.transform);
            iconGo.GetComponent<RectTransform>().anchoredPosition = new Vector2(-86f, 0f);
            iconGo.GetComponent<RectTransform>().sizeDelta = new Vector2(18f, 18f);
            Image iconImg = iconGo.AddComponent<Image>();
            iconImg.sprite = symbol;
            iconImg.preserveAspect = true;

            TMP_Text lbl = CreateTMP("Label", row.transform, label, 13f, MolimoPalette.AgedParchment, TextAlignmentOptions.Left);
            lbl.GetComponent<RectTransform>().anchoredPosition = new Vector2(14f, 0f);
            lbl.GetComponent<RectTransform>().sizeDelta = new Vector2(170f, 20f);

            return new MolimoWorldMapLegendView.LegendItemRow
            {
                itemId = itemId,
                label = label,
                symbolSprite = symbol,
                visible = true,
                rowRoot = row,
                iconImage = iconImg,
                labelText = lbl
            };
        }

        private static Canvas CreateRootCanvas(string name, out Transform safeRoot)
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

            UIResolutionManager resMgr = canvasGo.AddComponent<UIResolutionManager>();
            MolimoUIConfigSO cfg = AssetDatabase.LoadAssetAtPath<MolimoUIConfigSO>($"{RootPath}/Settings/MolimoUIConfig.asset");
            if (cfg != null)
            {
                SerializedObject rSo = new SerializedObject(resMgr);
                rSo.FindProperty("uiConfig").objectReferenceValue = cfg;
                rSo.ApplyModifiedPropertiesWithoutUndo();
            }

            GameObject safeGo = CreateUI("SafeAreaContainer", canvasGo.transform);
            StretchFull(safeGo);
            safeGo.AddComponent<UISafeAreaController>();
            safeRoot = safeGo.transform;

            return canvas;
        }

        private static void AttachNavigator(GameObject host, GameObject initialTarget)
        {
            UINavigator nav = host.AddComponent<UINavigator>();
            SerializedObject so = new SerializedObject(nav);
            so.FindProperty("initialSelectedObject").objectReferenceValue = initialTarget;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void CreateEventSystem()
        {
            if (UnityEngine.Object.FindFirstObjectByType<EventSystem>() != null) return;
            GameObject eventSys = new GameObject("EventSystem");
            eventSys.AddComponent<EventSystem>();
            InputSystemUIInputModule uiModule = eventSys.AddComponent<InputSystemUIInputModule>();
            InputActionAsset actionsAsset = AssetDatabase.LoadAssetAtPath<InputActionAsset>($"{RootPath}/Settings/Molimo_InputActions.inputactions");
            if (actionsAsset != null)
            {
                uiModule.actionsAsset = actionsAsset;
            }
            uiModule.point = null;
            uiModule.leftClick = null;
            uiModule.middleClick = null;
            uiModule.rightClick = null;
            uiModule.scrollWheel = null;
            uiModule.deselectOnBackgroundClick = false;
            uiModule.moveRepeatDelay = 0.42f;
            uiModule.moveRepeatRate = 0.12f;
        }

        private static Button CreateMenuButton(string name, Transform parent, string label)
        {
            Sprite normal = LoadSprite("Buttons/menu_btn_normal.png");
            Sprite hover = LoadSprite("Buttons/menu_btn_hover.png");
            Sprite pressed = LoadSprite("Buttons/menu_btn_pressed.png");
            Sprite disabled = LoadSprite("Buttons/menu_btn_disabled.png");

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
            img.material = AssetDatabase.LoadAssetAtPath<Material>($"{RootPath}/Materials/UI_PixelArt_Crisp.mat");
            return img;
        }

        private static void AddVeinsLayer(Transform parent, float opacity, Vector2 offset)
        {
            GameObject veinsGo = CreateUI("VeinsOfTheKingdom", parent);
            StretchFull(veinsGo, 6f);
            VeinsPatternController veins = veinsGo.AddComponent<VeinsPatternController>();
            veins.SetTexture(LoadTexture("Veins/veins_kingdom_tile.png"));
            veins.SetOpacity(opacity);
            veins.SetTileOffset(offset);
            veins.SetPatternActive(true);
            veinsGo.transform.SetAsFirstSibling();
        }

        private static void AddCornerOrnaments(Transform parent, float inset, float size)
        {
            Sprite cornerSprite = LoadSprite("Ornaments/ornament_corner_tl.png");
            if (cornerSprite == null) return;

            var corners = new (string name, Vector2 anchor, Vector2 pivot, Vector2 offset, float zRot)[]
            {
                ("Ornament_TL", new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(inset, -inset), 0f),
                ("Ornament_TR", new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-inset, -inset), -90f),
                ("Ornament_BL", new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(inset, inset), 90f),
                ("Ornament_BR", new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-inset, inset), 180f)
            };

            foreach (var c in corners)
            {
                GameObject go = CreateUI(c.name, parent);
                RectTransform rt = go.GetComponent<RectTransform>();
                rt.anchorMin = c.anchor;
                rt.anchorMax = c.anchor;
                rt.pivot = c.pivot;
                rt.anchoredPosition = c.offset;
                rt.sizeDelta = new Vector2(size, size);
                rt.localEulerAngles = new Vector3(0f, 0f, c.zRot);

                Image img = go.AddComponent<Image>();
                img.sprite = cornerSprite;
                img.preserveAspect = true;
                img.raycastTarget = false;
                img.color = new Color(1f, 1f, 1f, 0.85f);
            }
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
