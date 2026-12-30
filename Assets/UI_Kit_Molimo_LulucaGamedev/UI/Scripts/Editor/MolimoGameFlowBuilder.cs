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
using UnityEngine.Video;

namespace MolimoByLulucaGameDev.Editor
{
    /// <summary>
    /// Construtor e validador oficial do fluxo completo de Scenes, Prefabs, AudioLibrary,
    /// Player Registration (com Teclado Virtual) e Build Profiles para Unity 6.5 em Assets/MOLIMO/UI.
    /// </summary>
    public static class MolimoGameFlowBuilder
    {
        public const string RootPath = "Assets/MOLIMO/UI";

        [MenuItem("Molimo/Build Flow/1. Validar Assets, Audio e Metas")]
        public static void ValidateAssetsAndAudio()
        {
            MolimoPackageBuilder.EnforcePixelArtImportSettings();
            MolimoAudioSetupWindow.ConfigureAudioImportSettings();
            AssetDatabase.Refresh();
            Debug.Log("[Molimo Build Flow] Assets Pixel Art e 3 clips WAV oficiais validados em Assets/MOLIMO/UI.");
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
            BuildCutsceneSystemPrefab();
            BuildWorldMapPrefab();
            BuildPauseMenuPrefab();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[Molimo Build Flow] Todos os 16 prefabs oficiais foram reconstruídos em Assets/MOLIMO/UI/Prefabs/.");
        }

        [MenuItem("Molimo/Build Flow/3. Construir Scenes e Registar Build Profiles")]
        public static void BuildAllScenesAndRegisterBuildProfiles()
        {
            BuildAllFlowPrefabs();

            string mainMenuPath = $"{RootPath}/Scenes/MainMenu/MainMenu.unity";
            string registrationPath = $"{RootPath}/Scenes/PlayerRegistration/PlayerRegistration.unity";
            string cutscenePath = $"{RootPath}/Scenes/Cutscene/Cutscene.unity";
            string gameplayPath = $"{RootPath}/Scenes/GameplayUI/GameplayUI.unity";
            string uiTestPath = $"{RootPath}/Scenes/UITest/UITest.unity";

            BuildMainMenuScene(mainMenuPath);
            BuildPlayerRegistrationScene(registrationPath);
            BuildCutsceneScene(cutscenePath);
            BuildGameplayUIScene(gameplayPath);
            BuildUITestScene(uiTestPath);

            RegisterScenesInBuildSettings(new[]
            {
                mainMenuPath,
                registrationPath,
                cutscenePath,
                gameplayPath,
                uiTestPath
            });

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[Molimo Build Flow] 5 Scenes oficiais (incluindo UITest.unity) geradas e registadas nos Build Profiles (EditorBuildSettings).");
        }

        [MenuItem("Molimo/Scenes/Construir UITest.unity")]
        public static void BuildUITestSceneMenu()
        {
            EnsureFlowDirectories();
            string uiTestPath = $"{RootPath}/Scenes/UITest/UITest.unity";
            BuildUITestScene(uiTestPath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[Molimo] Scene UITest.unity gerada em Assets/MOLIMO/UI/Scenes/UITest/UITest.unity.");
        }

        private static void EnsureFlowDirectories()
        {
            string[] dirs =
            {
                $"{RootPath}/Scenes/MainMenu",
                $"{RootPath}/Scenes/PlayerRegistration",
                $"{RootPath}/Scenes/Cutscene",
                $"{RootPath}/Scenes/GameplayUI",
                $"{RootPath}/Scenes/UITest",
                $"{RootPath}/Prefabs/Common",
                $"{RootPath}/Prefabs/Transitions",
                $"{RootPath}/Prefabs/MainMenu",
                $"{RootPath}/Prefabs/Registration",
                $"{RootPath}/Prefabs/Cutscene",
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
            go.AddComponent<SaveSystemManager>();
            go.AddComponent<SettingsManager>();
            go.AddComponent<UITransitionController>();
            go.AddComponent<LevelTransitionController>();

            SerializedObject so = new SerializedObject(mgr);
            so.FindProperty("mainMenuSceneName").stringValue = "MainMenu";
            so.FindProperty("playerRegistrationSceneName").stringValue = "PlayerRegistration";
            so.FindProperty("cutsceneSceneName").stringValue = "Cutscene";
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
            bg.sprite = LoadSprite("Backgrounds/desolate_solar_ruins_bg.png");
            bg.color = new Color(0.95f, 0.90f, 0.80f, 0.65f);
            bg.preserveAspect = false;
            AddVeinsLayer(root.transform, 0.14f, new Vector2(24f, 16f));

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

            // Main Buttons Container (5 Official Text-Only Architectural Buttons)
            GameObject btnsBox = CreateUI("MainButtonsContainer", root.transform);
            btnsBox.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, -126f);
            btnsBox.GetComponent<RectTransform>().sizeDelta = new Vector2(340f, 380f);

            VerticalLayoutGroup vlg = btnsBox.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(16, 16, 12, 12);
            vlg.spacing = 10f;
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

            // Save Slots, Settings, Credits & Quit Confirm Modals
            GameObject saveSlotsObj = BuildSaveSlotsSubpanel(root.transform);
            saveSlotsObj.SetActive(false);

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
            so.FindProperty("saveSlotsPanel").objectReferenceValue = saveSlotsObj.GetComponent<SaveSlotSelectionController>();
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
            root.GetComponent<RectTransform>().sizeDelta = new Vector2(880f, 240f);

            VerticalLayoutGroup vlg = root.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(8, 8, 8, 8);
            vlg.spacing = 12f;
            vlg.childAlignment = TextAnchor.MiddleCenter;
            vlg.childControlWidth = true;
            vlg.childControlHeight = false;

            Sprite keyNormal = LoadSprite("Buttons/vkb_key_normal.png");
            Sprite keyFocus = LoadSprite("Buttons/vkb_key_focus.png");
            Sprite entNormal = LoadSprite("Buttons/vkb_ent_normal.png");
            Sprite entFocus = LoadSprite("Buttons/vkb_ent_focus.png");

            List<VirtualKeyBinding> bindings = new List<VirtualKeyBinding>();

            string[] rows = { "QWERTYUIOP", "ASDFGHJKL", "ZXCVBNM-" };
            for (int r = 0; r < rows.Length; r++)
            {
                GameObject rowGo = CreateUI($"KeyRow_{r}", root.transform);
                rowGo.GetComponent<RectTransform>().sizeDelta = new Vector2(860f, 64f);
                HorizontalLayoutGroup hlg = rowGo.AddComponent<HorizontalLayoutGroup>();
                hlg.spacing = 10f;
                hlg.childAlignment = TextAnchor.MiddleCenter;
                hlg.childControlWidth = false;
                hlg.childControlHeight = false;

                foreach (char ch in rows[r])
                {
                    string lbl = ch == '-' ? "—" : ch.ToString();
                    VirtualKeyBinding b = CreateVirtualKeyButton(
                        $"Key_{(ch == '-' ? "HYPHEN" : ch.ToString())}",
                        rowGo.transform,
                        lbl,
                        VirtualKeyAction.Character,
                        keyNormal,
                        MolimoPalette.RoyalIvory,
                        new Vector2(68f, 60f));
                    bindings.Add(b);
                }

                if (r == 2)
                {
                    bindings.Add(CreateVirtualKeyButton(
                        "Key_ENT",
                        rowGo.transform,
                        "ENT",
                        VirtualKeyAction.Confirm,
                        entNormal,
                        MolimoPalette.ChampagneGold,
                        new Vector2(104f, 60f)));
                }
            }

            VirtualKeyboardController vkb = root.AddComponent<VirtualKeyboardController>();
            SerializedObject so = new SerializedObject(vkb);
            so.FindProperty("normalKeySprite").objectReferenceValue = keyNormal;
            so.FindProperty("pressedKeySprite").objectReferenceValue = keyFocus;
            so.FindProperty("confirmNormalSprite").objectReferenceValue = entNormal;
            so.FindProperty("confirmPressedSprite").objectReferenceValue = entFocus;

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
            vkbPadSo.FindProperty("focusedKeySprite").objectReferenceValue = keyFocus;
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
            bg.sprite = LoadSprite("Backgrounds/desolate_solar_ruins_bg.png");
            bg.color = new Color(0.88f, 0.84f, 0.76f, 0.48f);
            bg.preserveAspect = false;
            AddVeinsLayer(root.transform, 0.12f, new Vector2(16f, 24f));

            GameObject panel = CreateUI("NameEntryChamber", root.transform);
            panel.GetComponent<RectTransform>().sizeDelta = new Vector2(1040f, 640f);

            // Ornamental Header: E N T E R   N A M E
            TMP_Text title = CreateTMP("TitleText", panel.transform, "E N T E R   N A M E", 30f, MolimoPalette.RoyalIvory, TextAlignmentOptions.Center);
            title.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, 250f);
            title.GetComponent<RectTransform>().sizeDelta = new Vector2(680f, 44f);

            TMP_Text slotBadge = CreateTMP("SlotBadgeText", panel.transform, "SLOT 01 — GUARDIAN REGISTRY", 12f, MolimoPalette.ChampagneGold, TextAlignmentOptions.Center);
            slotBadge.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, 214f);
            slotBadge.GetComponent<RectTransform>().sizeDelta = new Vector2(440f, 22f);

            // Chamfered Golden-Obsidian Name Input Box
            GameObject nameBox = CreateUI("NameInputFrame", panel.transform);
            nameBox.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, 152f);
            nameBox.GetComponent<RectTransform>().sizeDelta = new Vector2(580f, 64f);
            AddSliced(nameBox, LoadSprite("Panels/vkb_input_frame.png"), Color.white);

            TMP_Text nameDisplay = CreateTMP("NameDisplayText", nameBox.transform, string.Empty, 28f, MolimoPalette.RoyalIvory, TextAlignmentOptions.Left);
            nameDisplay.GetComponent<RectTransform>().anchoredPosition = new Vector2(-12f, 0f);
            nameDisplay.GetComponent<RectTransform>().sizeDelta = new Vector2(500f, 42f);

            GameObject caretGo = CreateUI("Caret", nameBox.transform);
            caretGo.GetComponent<RectTransform>().anchoredPosition = new Vector2(190f, 0f);
            caretGo.GetComponent<RectTransform>().sizeDelta = new Vector2(4f, 30f);
            Image caretImg = caretGo.AddComponent<Image>();
            caretImg.color = MolimoPalette.RoyalIvory;
            caretImg.raycastTarget = false;
            CanvasGroup caretCg = caretGo.AddComponent<CanvasGroup>();
            UIAnimationController caretAnim = caretGo.AddComponent<UIAnimationController>();
            SerializedObject caretSo = new SerializedObject(caretAnim);
            caretSo.FindProperty("mode").enumValueIndex = (int)UIAnimationController.PresetMode.CaretBlink;
            caretSo.FindProperty("targetCanvasGroup").objectReferenceValue = caretCg;
            caretSo.ApplyModifiedPropertiesWithoutUndo();

            TMP_Text counterTxt = CreateTMP("CharacterCounter", nameBox.transform, "0 / 16", 13f, MolimoPalette.SandDust, TextAlignmentOptions.Right);
            counterTxt.GetComponent<RectTransform>().anchoredPosition = new Vector2(226f, 0f);
            counterTxt.GetComponent<RectTransform>().sizeDelta = new Vector2(90f, 26f);

            TMP_Text feedback = CreateTMP("ValidationFeedback", panel.transform, string.Empty, 14f, MolimoPalette.AgedParchment, TextAlignmentOptions.Center);
            feedback.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, 102f);
            feedback.GetComponent<RectTransform>().sizeDelta = new Vector2(760f, 24f);

            GameObject vkbPrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{RootPath}/Prefabs/Registration/Molimo_VirtualKeyboard.prefab");
            GameObject vkbInst = (GameObject)PrefabUtility.InstantiatePrefab(vkbPrefab, panel.transform);
            vkbInst.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, -34f);

            // Bottom Pill Action Bar: [A] CONFIRM | [X] DELETE | [B] CANCEL
            Sprite pillSprite = LoadSprite("Buttons/vkb_action_pill.png");
            Button confirmBtn = CreatePixelButton("Btn_Confirm", panel.transform, "[A]  CONFIRM", pillSprite, MolimoPalette.RoyalIvory, new Vector2(236f, 52f));
            confirmBtn.GetComponent<RectTransform>().anchoredPosition = new Vector2(-272f, -238f);

            Button deleteBtn = CreatePixelButton("Btn_Delete", panel.transform, "[X]  DELETE", pillSprite, MolimoPalette.RoyalIvory, new Vector2(236f, 52f));
            deleteBtn.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, -238f);

            Button cancelBtn = CreatePixelButton("Btn_Cancel", panel.transform, "[B]  CANCEL", pillSprite, MolimoPalette.RoyalIvory, new Vector2(236f, 52f));
            cancelBtn.GetComponent<RectTransform>().anchoredPosition = new Vector2(272f, -238f);

            PlayerRegistrationController ctrl = root.AddComponent<PlayerRegistrationController>();
            SerializedObject so = new SerializedObject(ctrl);
            so.FindProperty("titleText").objectReferenceValue = title;
            so.FindProperty("slotBadgeText").objectReferenceValue = slotBadge;
            so.FindProperty("nameDisplayText").objectReferenceValue = nameDisplay;
            so.FindProperty("characterCounterText").objectReferenceValue = counterTxt;
            so.FindProperty("validationFeedbackText").objectReferenceValue = feedback;
            so.FindProperty("newGameButton").objectReferenceValue = confirmBtn;
            so.FindProperty("deleteButton").objectReferenceValue = deleteBtn;
            so.FindProperty("backButton").objectReferenceValue = cancelBtn;
            so.FindProperty("newGameButtonLabel").objectReferenceValue = confirmBtn.GetComponentInChildren<TMP_Text>();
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

        private static GameObject BuildCutsceneSystemPrefab()
        {
            GameObject root = new GameObject("Molimo_CutsceneSystem", typeof(RectTransform));
            StretchFull(root);

            Image backdrop = root.AddComponent<Image>();
            backdrop.color = new Color(0.039f, 0.035f, 0.031f, 1f);
            AddVeinsLayer(root.transform, 0.06f, new Vector2(18f, 14f));

            GameObject stage = CreateUI("MediaStage", root.transform);
            StretchFull(stage);
            AspectRatioFitter aspectFitter = stage.AddComponent<AspectRatioFitter>();
            aspectFitter.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            aspectFitter.aspectRatio = 16f / 9f;

            GameObject videoGo = CreateUI("VideoOutput", stage.transform);
            StretchFull(videoGo);
            RawImage videoOutput = videoGo.AddComponent<RawImage>();
            videoOutput.color = Color.white;
            videoGo.SetActive(false);

            GameObject slideGo = CreateUI("SlideOutput", stage.transform);
            StretchFull(slideGo);
            Image slideOutput = slideGo.AddComponent<Image>();
            slideOutput.sprite = LoadSprite("Backgrounds/desolate_solar_ruins_bg.png");
            slideOutput.preserveAspect = true;
            slideOutput.color = Color.white;

            VideoPlayer vp = root.AddComponent<VideoPlayer>();
            vp.playOnAwake = false;
            vp.isLooping = false;
            vp.renderMode = VideoRenderMode.RenderTexture;
            vp.audioOutputMode = VideoAudioOutputMode.AudioSource;

            AudioSource cutsceneAudio = root.AddComponent<AudioSource>();
            cutsceneAudio.playOnAwake = false;
            cutsceneAudio.loop = false;
            cutsceneAudio.spatialBlend = 0f;
            vp.SetTargetAudioSource(0, cutsceneAudio);

            GameObject subBox = CreateUI("SubtitleContainer", root.transform);
            RectTransform subRt = subBox.GetComponent<RectTransform>();
            subRt.anchorMin = new Vector2(0.5f, 0f);
            subRt.anchorMax = new Vector2(0.5f, 0f);
            subRt.pivot = new Vector2(0.5f, 0f);
            subRt.anchoredPosition = new Vector2(0f, 44f);
            subRt.sizeDelta = new Vector2(920f, 64f);
            AddSliced(subBox, LoadSprite("Panels/panel_simple_bg.png"), new Color(0.055f, 0.047f, 0.039f, 0.86f));
            AddCornerOrnaments(subBox.transform, 4f, 8f);

            TMP_Text subTxt = CreateTMP("SubtitleText", subBox.transform, string.Empty, 20f, MolimoPalette.RoyalIvory, TextAlignmentOptions.Center);
            StretchFull(subTxt.gameObject, 12f);

            GameObject toggleGo = CreateUI("SubtitlesToggle", root.transform);
            RectTransform toggleRt = toggleGo.GetComponent<RectTransform>();
            toggleRt.anchorMin = new Vector2(1f, 1f);
            toggleRt.anchorMax = new Vector2(1f, 1f);
            toggleRt.pivot = new Vector2(1f, 1f);
            toggleRt.anchoredPosition = new Vector2(-36f, -32f);
            toggleRt.sizeDelta = new Vector2(210f, 38f);
            Image toggleBg = toggleGo.AddComponent<Image>();
            toggleBg.sprite = LoadSprite("Buttons/menu_toggle_off.png");
            toggleBg.preserveAspect = false;
            GameObject toggleCheck = CreateUI("Checkmark", toggleGo.transform);
            StretchFull(toggleCheck);
            Image toggleOnImg = toggleCheck.AddComponent<Image>();
            toggleOnImg.sprite = LoadSprite("Buttons/menu_toggle_on.png");
            Toggle subToggle = toggleGo.AddComponent<Toggle>();
            subToggle.targetGraphic = toggleBg;
            subToggle.graphic = toggleOnImg;
            subToggle.isOn = true;
            TMP_Text toggleLabel = CreateTMP("Label", toggleGo.transform, "LEGENDAS", 13f, MolimoPalette.ChampagneGold, TextAlignmentOptions.Center);
            StretchFull(toggleLabel.gameObject);

            Button skipBtn = CreateMenuButton("SkipButton", root.transform, "SKIP");
            RectTransform skipRt = skipBtn.GetComponent<RectTransform>();
            skipRt.anchorMin = new Vector2(1f, 0f);
            skipRt.anchorMax = new Vector2(1f, 0f);
            skipRt.pivot = new Vector2(1f, 0f);
            skipRt.anchoredPosition = new Vector2(-36f, 36f);
            skipRt.sizeDelta = new Vector2(190f, 44f);
            TMP_Text skipTxt = skipBtn.GetComponentInChildren<TMP_Text>();

            MolimoCutsceneController ctrl = root.AddComponent<MolimoCutsceneController>();
            SerializedObject so = new SerializedObject(ctrl);
            so.FindProperty("cutsceneData").objectReferenceValue =
                AssetDatabase.LoadAssetAtPath<MolimoCutsceneDataSO>($"{RootPath}/ScriptableObjects/MolimoCutsceneData.asset");
            so.FindProperty("autoPlayOnStart").boolValue = true;
            so.FindProperty("videoPlayer").objectReferenceValue = vp;
            so.FindProperty("videoOutput").objectReferenceValue = videoOutput;
            so.FindProperty("slideOutput").objectReferenceValue = slideOutput;
            so.FindProperty("mediaAspectFitter").objectReferenceValue = aspectFitter;
            so.FindProperty("cutsceneAudioSource").objectReferenceValue = cutsceneAudio;
            so.FindProperty("subtitleContainer").objectReferenceValue = subBox;
            so.FindProperty("subtitleText").objectReferenceValue = subTxt;
            so.FindProperty("subtitlesToggle").objectReferenceValue = subToggle;
            so.FindProperty("subtitlesEnabled").boolValue = true;
            so.FindProperty("skipButton").objectReferenceValue = skipBtn;
            so.FindProperty("skipButtonLabel").objectReferenceValue = skipTxt;
            so.FindProperty("fallbackGameplayScene").stringValue = "GameplayUI";
            so.ApplyModifiedPropertiesWithoutUndo();

            string path = $"{RootPath}/Prefabs/Cutscene/Molimo_CutsceneSystem.prefab";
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
            hIconImg.raycastTarget = false;

            TMP_Text header = CreateTMP("WorldMapTitle", root.transform, "MAPA DO REINO — ARTEFACTO CARTOGRÁFICO", 22f, MolimoPalette.ChampagneGold, TextAlignmentOptions.Left);
            header.GetComponent<RectTransform>().anchoredPosition = new Vector2(-280f, 304f);
            header.GetComponent<RectTransform>().sizeDelta = new Vector2(530f, 32f);

            GameObject viewport = CreateUI("MapViewport", root.transform);
            viewport.GetComponent<RectTransform>().anchoredPosition = new Vector2(-150f, -20f);
            viewport.GetComponent<RectTransform>().sizeDelta = new Vector2(880f, 560f);
            viewport.AddComponent<RectMask2D>();
            Image viewportImg = AddSliced(viewport, LoadSprite("Panels/panel_chamber_dark.png"), Color.white);
            viewportImg.raycastTarget = true;

            GameObject content = CreateUI("MapContent", viewport.transform);
            content.GetComponent<RectTransform>().sizeDelta = new Vector2(1580f, 1020f);
            Image cartography = content.AddComponent<Image>();
            cartography.sprite = LoadSprite("Backgrounds/map_canvas_placeholder_bg.png");
            cartography.type = Image.Type.Tiled;
            cartography.raycastTarget = false;

            // Sample Regions (matching Preview 5 sectors)
            Sprite exploredFrame = LoadSprite("Borders/map_region_explored_frame.png");
            Sprite discoveredFrame = LoadSprite("Borders/map_region_discovered_frame.png");
            Sprite unknownVeil = LoadSprite("Borders/map_region_unknown_veil.png");

            CreateVisualMapRegion(content.transform, "Region_Central", "SEC-01 · Setor Central", "EXPLORADA", exploredFrame, new Vector2(0f, 0f), new Vector2(320f, 220f));
            CreateVisualMapRegion(content.transform, "Region_North", "SEC-02 · Setor Norte", "DESCOBERTA", discoveredFrame, new Vector2(0f, 250f), new Vector2(300f, 190f));
            CreateVisualMapRegion(content.transform, "Region_East", "SEC-03 · Setor Este", "EXPLORADA", exploredFrame, new Vector2(350f, 0f), new Vector2(290f, 220f));
            CreateVisualMapRegion(content.transform, "Region_West", "SEC-04 · Área Não Revelada", "DESCONHECIDA", unknownVeil, new Vector2(-350f, 0f), new Vector2(290f, 230f));
            CreateVisualMapRegion(content.transform, "Region_South", "SEC-05 · Setor Sul", "DESCOBERTA", discoveredFrame, new Vector2(0f, -250f), new Vector2(300f, 190f));

            // Clickable Configurable Markers (drag never hijacked when pressing markers)
            Button mObjective = CreateVisualMapMarker(content.transform, "Marker_Objective", LoadSprite("Icons/map_marker_objective.png"), "Objetivo Principal", new Vector2(0f, 260f));
            Button mImportant = CreateVisualMapMarker(content.transform, "Marker_Important", LoadSprite("Icons/map_marker_important.png"), "Área Importante", new Vector2(-80f, 25f));
            Button mPoiEast = CreateVisualMapMarker(content.transform, "Marker_POI_East", LoadSprite("Icons/map_marker_poi.png"), "Ponto de Interesse A", new Vector2(360f, 10f));
            Button mLocked = CreateVisualMapMarker(content.transform, "Marker_Locked", LoadSprite("Icons/map_marker_locked.png"), "Região Bloqueada", new Vector2(10f, -245f));

            // Kim Marker
            GameObject kimMarker = CreateUI("KimMarker", content.transform);
            kimMarker.GetComponent<RectTransform>().sizeDelta = new Vector2(40f, 40f);
            Image kimImg = kimMarker.AddComponent<Image>();
            kimImg.sprite = LoadSprite("Icons/map_marker_kim.png");
            kimImg.preserveAspect = true;
            kimImg.raycastTarget = false;

            // Overlay Top-Left: MapLegend
            GameObject legendObj = CreateUI("MapLegend", viewport.transform);
            RectTransform legRt = legendObj.GetComponent<RectTransform>();
            legRt.anchorMin = new Vector2(0f, 1f);
            legRt.anchorMax = new Vector2(0f, 1f);
            legRt.pivot = new Vector2(0f, 1f);
            legRt.anchoredPosition = new Vector2(14f, -14f);
            legRt.sizeDelta = new Vector2(236f, 232f);
            Image legendBg = AddSliced(legendObj, LoadSprite("Panels/map_legend_bg.png"), Color.white);
            legendBg.raycastTarget = false;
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

            // Minimalist Edge Directional Controls (< > ↑ ↓) anchored at inner viewport borders
            Sprite dirNormal = LoadSprite("Buttons/map_dir_btn_normal.png");
            Button nBtn = CreateMapEdgeButton("Btn_North", viewport.transform, "↑", dirNormal, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -10f));
            Button sBtn = CreateMapEdgeButton("Btn_South", viewport.transform, "↓", dirNormal, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 10f));
            Button wBtn = CreateMapEdgeButton("Btn_West", viewport.transform, "<", dirNormal, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(10f, 0f));
            Button eBtn = CreateMapEdgeButton("Btn_East", viewport.transform, ">", dirNormal, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-10f, 0f));

            // Subtle Center Kim button (bottom-right of viewport) & Zoom Readout (top-right of viewport)
            Button centerKimBtn = CreateMapEdgeButton("Btn_CenterKim", viewport.transform, "◎", dirNormal, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-14f, 14f));
            TMP_Text zoomReadout = CreateTMP("ZoomReadout", viewport.transform, "100%", 13f, MolimoPalette.ChampagneGold, TextAlignmentOptions.Right);
            RectTransform zrRt = zoomReadout.GetComponent<RectTransform>();
            zrRt.anchorMin = new Vector2(1f, 1f);
            zrRt.anchorMax = new Vector2(1f, 1f);
            zrRt.pivot = new Vector2(1f, 1f);
            zrRt.anchoredPosition = new Vector2(-16f, -14f);
            zrRt.sizeDelta = new Vector2(80f, 24f);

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
            mapSo.FindProperty("centerKimButton").objectReferenceValue = centerKimBtn;
            mapSo.FindProperty("zoomReadoutText").objectReferenceValue = zoomReadout;
            mapSo.FindProperty("dirNormalSprite").objectReferenceValue = dirNormal;
            mapSo.FindProperty("dirActiveSprite").objectReferenceValue = LoadSprite("Buttons/map_dir_btn_active.png");
            mapSo.FindProperty("dirDisabledSprite").objectReferenceValue = LoadSprite("Buttons/map_dir_btn_disabled.png");
            mapSo.FindProperty("kimMarkerRect").objectReferenceValue = kimMarker.GetComponent<RectTransform>();
            mapSo.FindProperty("infoPanel").objectReferenceValue = infoComp;
            mapSo.FindProperty("legendView").objectReferenceValue = legendComp;

            SerializedProperty markersProp = mapSo.FindProperty("markers");
            var seedMarkers = new (string id, string title, MapMarkerType type, string regionId, Vector2 normPos, string desc)[]
            {
                ("obj-solis", "Objetivo Principal", MapMarkerType.MainObjective, "sec-02", new Vector2(0.50f, 0.75f), "Ativar o altar primordial do Sol Negro."),
                ("imp-crater", "Área Importante", MapMarkerType.ImportantArea, "sec-01", new Vector2(0.45f, 0.52f), "Câmara ancestral com inscrições reais."),
                ("poi-east", "Ponto de Interesse A", MapMarkerType.PointOfInterest, "sec-03", new Vector2(0.73f, 0.51f), "Relicário nômade preservado."),
                ("lock-south", "Região Bloqueada", MapMarkerType.LockedRegion, "sec-05", new Vector2(0.51f, 0.26f), "Portão selado pelo Juramento de Marfim.")
            };
            markersProp.arraySize = seedMarkers.Length;
            for (int i = 0; i < seedMarkers.Length; i++)
            {
                SerializedProperty mEl = markersProp.GetArrayElementAtIndex(i);
                mEl.FindPropertyRelative("markerId").stringValue = seedMarkers[i].id;
                mEl.FindPropertyRelative("displayName").stringValue = seedMarkers[i].title;
                mEl.FindPropertyRelative("markerType").enumValueIndex = (int)seedMarkers[i].type;
                mEl.FindPropertyRelative("regionId").stringValue = seedMarkers[i].regionId;
                mEl.FindPropertyRelative("normalizedPosition").vector2Value = seedMarkers[i].normPos;
                mEl.FindPropertyRelative("description").stringValue = seedMarkers[i].desc;
            }
            mapSo.ApplyModifiedPropertiesWithoutUndo();

            UnityEditor.Events.UnityEventTools.AddStringPersistentListener(mObjective.onClick, mapCtrl.SelectMarker, "obj-solis");
            UnityEditor.Events.UnityEventTools.AddStringPersistentListener(mImportant.onClick, mapCtrl.SelectMarker, "imp-crater");
            UnityEditor.Events.UnityEventTools.AddStringPersistentListener(mPoiEast.onClick, mapCtrl.SelectMarker, "poi-east");
            UnityEditor.Events.UnityEventTools.AddStringPersistentListener(mLocked.onClick, mapCtrl.SelectMarker, "lock-south");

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

        private static void BuildCutsceneScene(string scenePath)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            CreateEventSystem();
            EnsureSceneManagers();

            Canvas canvas = CreateRootCanvas("Molimo_Cutscene_Canvas", out Transform safeRoot);
            GameObject cutscenePrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{RootPath}/Prefabs/Cutscene/Molimo_CutsceneSystem.prefab");
            GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(cutscenePrefab, safeRoot);
            AttachNavigator(canvas.gameObject, inst);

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
            Sprite desolateBg = LoadSprite("Backgrounds/desolate_solar_ruins_bg.png");
            bgImg.sprite = desolateBg != null ? desolateBg : LoadSprite("Backgrounds/hud_ruins_backdrop.png");
            bgImg.color = new Color(0.88f, 0.85f, 0.80f, 1f);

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

        private static void BuildUITestScene(string scenePath)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            CreateEventSystem();
            EnsureSceneManagers();

            Canvas canvas = CreateRootCanvas("Molimo_UITest_Canvas", out Transform safeRoot);

            GameObject bgGo = CreateUI("UITestBackdrop", canvas.transform);
            StretchFull(bgGo);
            bgGo.transform.SetAsFirstSibling();
            Image bgImg = bgGo.AddComponent<Image>();
            Sprite desolateBg = LoadSprite("Backgrounds/desolate_solar_ruins_bg.png");
            bgImg.sprite = desolateBg != null ? desolateBg : LoadSprite("Backgrounds/hud_ruins_backdrop.png");
            bgImg.color = new Color(0.75f, 0.70f, 0.64f, 1f);
            bgImg.raycastTarget = false;

            // Header bar com modo ativo e prompt dinâmico (Xbox/PS/Keyboard/Mouse)
            GameObject topBar = CreateUI("UITestHeader", safeRoot);
            RectTransform tbRt = topBar.GetComponent<RectTransform>();
            tbRt.anchorMin = new Vector2(0.5f, 1f);
            tbRt.anchorMax = new Vector2(0.5f, 1f);
            tbRt.pivot = new Vector2(0.5f, 1f);
            tbRt.anchoredPosition = new Vector2(0f, -18f);
            tbRt.sizeDelta = new Vector2(1240f, 64f);
            AddSliced(topBar, LoadSprite("Panels/panel_simple_bg.png"), Color.white).raycastTarget = false;

            TMP_Text headerTitle = CreateTMP("Title", topBar.transform, "MOLIMO — LABORATÓRIO INTERATIVO DE UI & INPUT (3 MODOS)", 20f, MolimoPalette.ChampagneGold, TextAlignmentOptions.Left);
            headerTitle.GetComponent<RectTransform>().anchoredPosition = new Vector2(-340f, 10f);
            headerTitle.GetComponent<RectTransform>().sizeDelta = new Vector2(520f, 26f);

            TMP_Text promptText = CreateTMP("DynamicInputPrompt", topBar.transform, "[Enter] Confirmar  ·  [Esc] Voltar", 13f, MolimoPalette.AgedParchment, TextAlignmentOptions.Left);
            promptText.GetComponent<RectTransform>().anchoredPosition = new Vector2(-340f, -14f);
            promptText.GetComponent<RectTransform>().sizeDelta = new Vector2(520f, 20f);
            MolimoInputPromptBinder promptBinder = promptText.gameObject.AddComponent<MolimoInputPromptBinder>();
            promptBinder.ConfigurePrompts(
                "[A] Confirmar  ·  [B] Voltar  ·  [LB/RB] Marcadores  ·  [LT/RT] Zoom",
                "[✕] Confirmar  ·  [○] Voltar  ·  [L1/R1] Marcadores  ·  [L2/R2] Zoom",
                "[Setas/WASD] Navegar  ·  [Q/E] Marcadores  ·  [+/-] Zoom",
                "[Hover/Clique] Botões  ·  [Drag] Mover Mapa  ·  [Scroll] Zoom");

            TMP_Text modeBadge = CreateTMP("ActiveModeReadout", topBar.transform, "MODO ATIVO: KEYBOARD", 14f, MolimoPalette.RoyalIvory, TextAlignmentOptions.Right);
            modeBadge.GetComponent<RectTransform>().anchoredPosition = new Vector2(360f, 10f);
            modeBadge.GetComponent<RectTransform>().sizeDelta = new Vector2(460f, 22f);

            TMP_Text selReadout = CreateTMP("SelectionReadout", topBar.transform, "SELEÇÃO: Nenhuma", 12f, MolimoPalette.SandDust, TextAlignmentOptions.Right);
            selReadout.GetComponent<RectTransform>().anchoredPosition = new Vector2(360f, -14f);
            selReadout.GetComponent<RectTransform>().sizeDelta = new Vector2(460f, 20f);

            // Coluna Esquerda: Estados de Botão + Barras HUD (5 Blocos)
            GameObject leftCol = CreateUI("ButtonAndHudPanel", safeRoot);
            leftCol.GetComponent<RectTransform>().anchoredPosition = new Vector2(-380f, -34f);
            leftCol.GetComponent<RectTransform>().sizeDelta = new Vector2(500f, 580f);
            AddSliced(leftCol, LoadSprite("Panels/panel_ancestral_bg.png"), Color.white).raycastTarget = false;
            AddVeinsLayer(leftCol.transform, 0.07f, new Vector2(14f, 12f));

            TMP_Text btnSecTitle = CreateTMP("ButtonsHeader", leftCol.transform, "TESTE DE BOTÕES (5 ESTADOS VISUAIS)", 15f, MolimoPalette.ChampagneGold, TextAlignmentOptions.Left);
            btnSecTitle.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, 250f);
            btnSecTitle.GetComponent<RectTransform>().sizeDelta = new Vector2(440f, 24f);

            Button bPrimary = CreateMenuButton("Btn_StatePrimary", leftCol.transform, "PRIMARY ACTION");
            bPrimary.GetComponent<RectTransform>().anchoredPosition = new Vector2(-112f, 206f);
            bPrimary.GetComponent<RectTransform>().sizeDelta = new Vector2(210f, 44f);

            Button bSecondary = CreateMenuButton("Btn_StateSecondary", leftCol.transform, "SECONDARY ACTION");
            bSecondary.GetComponent<RectTransform>().anchoredPosition = new Vector2(112f, 206f);
            bSecondary.GetComponent<RectTransform>().sizeDelta = new Vector2(210f, 44f);

            Button bDisabledDemo = CreateMenuButton("Btn_StateDisabledDemo", leftCol.transform, "DISABLED STATE");
            bDisabledDemo.GetComponent<RectTransform>().anchoredPosition = new Vector2(-112f, 150f);
            bDisabledDemo.GetComponent<RectTransform>().sizeDelta = new Vector2(210f, 44f);
            bDisabledDemo.interactable = false;

            Button bToggleDisabled = CreateMenuButton("Btn_ToggleDisabled", leftCol.transform, "TOGGLE DISABLED");
            bToggleDisabled.GetComponent<RectTransform>().anchoredPosition = new Vector2(112f, 150f);
            bToggleDisabled.GetComponent<RectTransform>().sizeDelta = new Vector2(210f, 44f);

            TMP_Text btnFeedback = CreateTMP("ButtonFeedback", leftCol.transform, "Passe o rato, navegue por teclado/gamepad ou prima os botões.", 13f, MolimoPalette.AgedParchment, TextAlignmentOptions.Left);
            btnFeedback.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, 108f);
            btnFeedback.GetComponent<RectTransform>().sizeDelta = new Vector2(440f, 24f);

            // HUD Preview Instantiated (para extrair/testar as barras em 5 blocos)
            GameObject hudInst = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>($"{RootPath}/Prefabs/HUD/Molimo_HUD.prefab"), safeRoot);
            hudInst.GetComponent<RectTransform>().anchoredPosition = new Vector2(-420f, 14f);
            hudInst.GetComponent<RectTransform>().localScale = new Vector3(0.76f, 0.76f, 1f);
            MolimoHudController hudCtrl = hudInst.GetComponent<MolimoHudController>();

            TMP_Text hudSecTitle = CreateTMP("HudTestHeader", leftCol.transform, "TESTE DAS BARRAS HUD (5 BLOCOS DISCRETOS)", 15f, MolimoPalette.ChampagneGold, TextAlignmentOptions.Left);
            hudSecTitle.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, -92f);
            hudSecTitle.GetComponent<RectTransform>().sizeDelta = new Vector2(440f, 24f);

            TMP_Text hudMetrics = CreateTMP("HudMetrics", leftCol.transform, "Blocos: 5  ·  Vida: 4/5  ·  Stamina: 3/5  ·  Carga: 3/5", 13f, MolimoPalette.RoyalIvory, TextAlignmentOptions.Left);
            hudMetrics.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, -120f);
            hudMetrics.GetComponent<RectTransform>().sizeDelta = new Vector2(440f, 22f);

            Button bDamage = CreateMenuButton("Btn_Damage", leftCol.transform, "DANO -20");
            bDamage.GetComponent<RectTransform>().anchoredPosition = new Vector2(-112f, -162f);
            bDamage.GetComponent<RectTransform>().sizeDelta = new Vector2(210f, 42f);

            Button bHeal = CreateMenuButton("Btn_Heal", leftCol.transform, "CURA +20");
            bHeal.GetComponent<RectTransform>().anchoredPosition = new Vector2(112f, -162f);
            bHeal.GetComponent<RectTransform>().sizeDelta = new Vector2(210f, 42f);

            Button bDefeat = CreateMenuButton("Btn_DefeatEnemy", leftCol.transform, "DERROTA (+1 CARGA)");
            bDefeat.GetComponent<RectTransform>().anchoredPosition = new Vector2(-112f, -214f);
            bDefeat.GetComponent<RectTransform>().sizeDelta = new Vector2(210f, 42f);

            Button bConsume = CreateMenuButton("Btn_ConsumeSpecial", leftCol.transform, "USAR ESPECIAL");
            bConsume.GetComponent<RectTransform>().anchoredPosition = new Vector2(112f, -214f);
            bConsume.GetComponent<RectTransform>().sizeDelta = new Vector2(210f, 42f);

            Button bToggleBlocks = CreateMenuButton("Btn_ToggleBlocks", leftCol.transform, "5 / 8 BLOCOS");
            bToggleBlocks.GetComponent<RectTransform>().anchoredPosition = new Vector2(-112f, -264f);
            bToggleBlocks.GetComponent<RectTransform>().sizeDelta = new Vector2(210f, 42f);

            Button bOpenModal = CreateMenuButton("Btn_TestModal", leftCol.transform, "TESTAR MODAL");
            bOpenModal.GetComponent<RectTransform>().anchoredPosition = new Vector2(112f, -264f);
            bOpenModal.GetComponent<RectTransform>().sizeDelta = new Vector2(210f, 42f);

            // Coluna Direita: World Map Interativo (< > ↑ ↓, drag, scroll zoom)
            GameObject mapInst = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>($"{RootPath}/Prefabs/Map/Molimo_WorldMap.prefab"), safeRoot);
            mapInst.GetComponent<RectTransform>().anchoredPosition = new Vector2(240f, -26f);
            mapInst.GetComponent<RectTransform>().localScale = new Vector3(0.60f, 0.60f, 1f);
            MolimoWorldMapController mapCtrl = mapInst.GetComponent<MolimoWorldMapController>();

            GameObject mapBar = CreateUI("MapQuickControls", safeRoot);
            mapBar.GetComponent<RectTransform>().anchoredPosition = new Vector2(240f, -290f);
            mapBar.GetComponent<RectTransform>().sizeDelta = new Vector2(740f, 52f);
            HorizontalLayoutGroup mHlg = mapBar.AddComponent<HorizontalLayoutGroup>();
            mHlg.spacing = 10f;
            mHlg.childAlignment = TextAnchor.MiddleCenter;
            mHlg.childControlWidth = false;
            mHlg.childControlHeight = false;

            Button bZoomOut = CreateMenuButton("Btn_ZoomOut", mapBar.transform, "ZOOM -");
            bZoomOut.GetComponent<RectTransform>().sizeDelta = new Vector2(140f, 42f);
            Button bZoomIn = CreateMenuButton("Btn_ZoomIn", mapBar.transform, "ZOOM +");
            bZoomIn.GetComponent<RectTransform>().sizeDelta = new Vector2(140f, 42f);
            Button bCenterKim = CreateMenuButton("Btn_CenterKimTest", mapBar.transform, "CENTRAR KIM");
            bCenterKim.GetComponent<RectTransform>().sizeDelta = new Vector2(180f, 42f);
            Button bBackMenu = CreateMenuButton("Btn_ReturnMainMenu", mapBar.transform, "MAIN MENU");
            bBackMenu.GetComponent<RectTransform>().sizeDelta = new Vector2(180f, 42f);

            GameObject modalInst = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>($"{RootPath}/Prefabs/Common/Molimo_ConfirmationModal.prefab"), safeRoot);
            modalInst.SetActive(false);
            MolimoConfirmationModal modalCtrl = modalInst.GetComponent<MolimoConfirmationModal>();

            MolimoUITestHarness harness = canvas.gameObject.AddComponent<MolimoUITestHarness>();
            SerializedObject hSo = new SerializedObject(harness);
            hSo.FindProperty("activeInputModeText").objectReferenceValue = modeBadge;
            hSo.FindProperty("currentSelectionText").objectReferenceValue = selReadout;
            hSo.FindProperty("primaryDemoButton").objectReferenceValue = bPrimary;
            hSo.FindProperty("secondaryDemoButton").objectReferenceValue = bSecondary;
            hSo.FindProperty("disabledDemoButton").objectReferenceValue = bDisabledDemo;
            hSo.FindProperty("toggleDisabledButton").objectReferenceValue = bToggleDisabled;
            hSo.FindProperty("buttonStateFeedbackText").objectReferenceValue = btnFeedback;
            if (hudCtrl != null)
            {
                SerializedObject hudSo = new SerializedObject(hudCtrl);
                hSo.FindProperty("healthBar").objectReferenceValue = hudSo.FindProperty("healthBar").objectReferenceValue;
                hSo.FindProperty("staminaBar").objectReferenceValue = hudSo.FindProperty("staminaBar").objectReferenceValue;
                hSo.FindProperty("specialChargeBar").objectReferenceValue = hudSo.FindProperty("specialChargeBar").objectReferenceValue;
            }
            hSo.FindProperty("damageButton").objectReferenceValue = bDamage;
            hSo.FindProperty("healButton").objectReferenceValue = bHeal;
            hSo.FindProperty("defeatEnemyButton").objectReferenceValue = bDefeat;
            hSo.FindProperty("consumeSpecialButton").objectReferenceValue = bConsume;
            hSo.FindProperty("toggleBlocksButton").objectReferenceValue = bToggleBlocks;
            hSo.FindProperty("hudMetricsText").objectReferenceValue = hudMetrics;
            hSo.FindProperty("worldMapController").objectReferenceValue = mapCtrl;
            hSo.FindProperty("mapZoomInButton").objectReferenceValue = bZoomIn;
            hSo.FindProperty("mapZoomOutButton").objectReferenceValue = bZoomOut;
            hSo.FindProperty("mapCenterKimButton").objectReferenceValue = bCenterKim;
            hSo.FindProperty("openModalTestButton").objectReferenceValue = bOpenModal;
            hSo.FindProperty("returnMainMenuButton").objectReferenceValue = bBackMenu;
            hSo.FindProperty("confirmationModal").objectReferenceValue = modalCtrl;
            hSo.ApplyModifiedPropertiesWithoutUndo();

            AttachNavigator(canvas.gameObject, bPrimary.gameObject);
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
            rt.sizeDelta = new Vector2(720f, 64f);
            AddSliced(strip, LoadSprite("Panels/panel_simple_bg.png"), Color.white);

            HorizontalLayoutGroup hlg = strip.AddComponent<HorizontalLayoutGroup>();
            hlg.padding = new RectOffset(8, 8, 6, 6);
            hlg.spacing = 6f;
            hlg.childAlignment = TextAnchor.MiddleCenter;

            Button bHud = CreateMenuButton("Btn_HUD", strip.transform, "HUD");
            bHud.GetComponent<RectTransform>().sizeDelta = new Vector2(96f, 44f);
            Button bMap = CreateMenuButton("Btn_Map", strip.transform, "Mapa");
            bMap.GetComponent<RectTransform>().sizeDelta = new Vector2(106f, 44f);
            Button bInv = CreateMenuButton("Btn_Inv", strip.transform, "Mochila");
            bInv.GetComponent<RectTransform>().sizeDelta = new Vector2(110f, 44f);
            Button bEq = CreateMenuButton("Btn_Equip", strip.transform, "Equip.");
            bEq.GetComponent<RectTransform>().sizeDelta = new Vector2(106f, 44f);
            Button bShop = CreateMenuButton("Btn_Shop", strip.transform, "Loja");
            bShop.GetComponent<RectTransform>().sizeDelta = new Vector2(96f, 44f);
            Button bPause = CreateMenuButton("Btn_Pause", strip.transform, "Pausa");
            bPause.GetComponent<RectTransform>().sizeDelta = new Vector2(110f, 44f);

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

        private static GameObject BuildSaveSlotsSubpanel(Transform parent)
        {
            GameObject panel = CreateUI("SaveSlotsPanel", parent);
            panel.GetComponent<RectTransform>().sizeDelta = new Vector2(880f, 540f);
            AddSliced(panel, LoadSprite("Panels/menu_panel_bg.png"), Color.white);
            AddVeinsLayer(panel.transform, 0.08f, new Vector2(24f, 18f));

            TMP_Text header = CreateTMP("SaveSlotsTitle", panel.transform, "SELECT SAVE SLOT", 26f, MolimoPalette.ChampagneGold, TextAlignmentOptions.Left);
            header.GetComponent<RectTransform>().anchoredPosition = new Vector2(-220f, 224f);
            header.GetComponent<RectTransform>().sizeDelta = new Vector2(360f, 34f);

            GameObject grid = CreateUI("SlotsGrid", panel.transform);
            grid.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, 12f);
            grid.GetComponent<RectTransform>().sizeDelta = new Vector2(820f, 360f);
            GridLayoutGroup glg = grid.AddComponent<GridLayoutGroup>();
            glg.cellSize = new Vector2(395f, 168f);
            glg.spacing = new Vector2(20f, 18f);
            glg.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            glg.constraintCount = 2;

            List<SaveSlotController> slotCtrls = new List<SaveSlotController>();
            for (int i = 1; i <= 4; i++)
            {
                GameObject card = CreateUI($"SaveSlot_{i:00}", grid.transform);
                Image cardBg = AddSliced(card, LoadSprite("Panels/panel_chamber_dark.png"), Color.white);

                GameObject borderOverlay = CreateUI("CardBorderHighlight", card.transform);
                StretchFull(borderOverlay);
                Image borderImg = AddSliced(borderOverlay, LoadSprite("Borders/slot_noble.png"), new Color(0.478f, 0.369f, 0.231f, 0.65f));
                borderImg.raycastTarget = false;

                GameObject selectedOverlay = CreateUI("SelectedHighlightOverlay", card.transform);
                StretchFull(selectedOverlay);
                Image selImg = AddSliced(selectedOverlay, LoadSprite("Borders/slot_selected_overlay.png"), Color.white);
                selImg.raycastTarget = false;
                selectedOverlay.SetActive(false);

                TMP_Text hdr = CreateTMP("SlotHeader", card.transform, $"SLOT 0{i}", 13f, MolimoPalette.ChampagneGold);
                hdr.GetComponent<RectTransform>().anchoredPosition = new Vector2(-120f, 58f);
                hdr.GetComponent<RectTransform>().sizeDelta = new Vector2(120f, 20f);

                TMP_Text pName = CreateTMP("PlayerName", card.transform, "EMPTY", 20f, MolimoPalette.RoyalIvory);
                pName.GetComponent<RectTransform>().anchoredPosition = new Vector2(-40f, 24f);
                pName.GetComponent<RectTransform>().sizeDelta = new Vector2(280f, 28f);

                TMP_Text lvl = CreateTMP("LevelName", card.transform, "Pronto para nova jornada", 13f, MolimoPalette.AgedParchment);
                lvl.GetComponent<RectTransform>().anchoredPosition = new Vector2(-40f, -2f);
                lvl.GetComponent<RectTransform>().sizeDelta = new Vector2(280f, 20f);

                TMP_Text meta = CreateTMP("MetaText", card.transform, "Sem gravação", 12f, MolimoPalette.SandDust);
                meta.GetComponent<RectTransform>().anchoredPosition = new Vector2(-40f, -24f);
                meta.GetComponent<RectTransform>().sizeDelta = new Vector2(280f, 18f);

                TMP_Text prog = CreateTMP("ProgressText", card.transform, "0%", 14f, MolimoPalette.ChampagneGold, TextAlignmentOptions.Right);
                prog.GetComponent<RectTransform>().anchoredPosition = new Vector2(130f, 58f);
                prog.GetComponent<RectTransform>().sizeDelta = new Vector2(90f, 20f);

                Button primaryBtn = CreateMenuButton("Btn_Primary", card.transform, "NEW SAVE");
                primaryBtn.GetComponent<RectTransform>().anchoredPosition = new Vector2(-78f, -56f);
                primaryBtn.GetComponent<RectTransform>().sizeDelta = new Vector2(170f, 42f);

                Button overwriteBtn = CreateMenuButton("Btn_Overwrite", card.transform, "OVERWRITE");
                overwriteBtn.GetComponent<RectTransform>().anchoredPosition = new Vector2(104f, -56f);
                overwriteBtn.GetComponent<RectTransform>().sizeDelta = new Vector2(146f, 42f);

                SaveSlotController slotCtrl = card.AddComponent<SaveSlotController>();
                SerializedObject sSo = new SerializedObject(slotCtrl);
                sSo.FindProperty("slotId").intValue = i;
                sSo.FindProperty("slotHeaderText").objectReferenceValue = hdr;
                sSo.FindProperty("playerNameText").objectReferenceValue = pName;
                sSo.FindProperty("levelText").objectReferenceValue = lvl;
                sSo.FindProperty("metadataText").objectReferenceValue = meta;
                sSo.FindProperty("progressText").objectReferenceValue = prog;
                sSo.FindProperty("cardBackgroundImage").objectReferenceValue = cardBg;
                sSo.FindProperty("cardBorderImage").objectReferenceValue = borderImg;
                sSo.FindProperty("selectedHighlightOverlay").objectReferenceValue = selectedOverlay;
                sSo.FindProperty("primarySlotButton").objectReferenceValue = primaryBtn;
                sSo.FindProperty("primaryButtonLabel").objectReferenceValue = primaryBtn.GetComponentInChildren<TMP_Text>();
                sSo.FindProperty("overwriteButton").objectReferenceValue = overwriteBtn;
                sSo.ApplyModifiedPropertiesWithoutUndo();
                slotCtrls.Add(slotCtrl);
            }

            Button backBtn = CreateMenuButton("Btn_Back", panel.transform, "BACK");
            backBtn.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, -216f);
            backBtn.GetComponent<RectTransform>().sizeDelta = new Vector2(200f, 44f);

            GameObject modalAsset = AssetDatabase.LoadAssetAtPath<GameObject>($"{RootPath}/Prefabs/Common/Molimo_ConfirmationModal.prefab");
            MolimoConfirmationModal modalComp = null;
            if (modalAsset != null)
            {
                GameObject modalInst = (GameObject)PrefabUtility.InstantiatePrefab(modalAsset, panel.transform);
                modalInst.SetActive(false);
                modalComp = modalInst.GetComponent<MolimoConfirmationModal>();
            }

            SaveSlotSelectionController selCtrl = panel.AddComponent<SaveSlotSelectionController>();
            SerializedObject selSo = new SerializedObject(selCtrl);
            SerializedProperty listProp = selSo.FindProperty("slotControllers");
            listProp.arraySize = slotCtrls.Count;
            for (int i = 0; i < slotCtrls.Count; i++)
            {
                listProp.GetArrayElementAtIndex(i).objectReferenceValue = slotCtrls[i];
            }
            selSo.FindProperty("backButton").objectReferenceValue = backBtn;
            selSo.FindProperty("overwriteConfirmModal").objectReferenceValue = modalComp;
            selSo.ApplyModifiedPropertiesWithoutUndo();

            return panel;
        }

        private static GameObject BuildSettingsSubpanel(Transform parent)
        {
            GameObject panel = CreateUI("SettingsPanel", parent);
            panel.GetComponent<RectTransform>().sizeDelta = new Vector2(840f, 540f);
            AddSliced(panel, LoadSprite("Panels/menu_panel_bg.png"), Color.white);
            AddVeinsLayer(panel.transform, 0.08f, new Vector2(36f, 14f));

            TMP_Text header = CreateTMP("SettingsTitle", panel.transform, "SETTINGS", 26f, MolimoPalette.ChampagneGold, TextAlignmentOptions.Left);
            header.GetComponent<RectTransform>().anchoredPosition = new Vector2(-280f, 226f);
            header.GetComponent<RectTransform>().sizeDelta = new Vector2(220f, 34f);

            // 4 Official Category Buttons (Control, Audio, Language, Display)
            GameObject tabsRow = CreateUI("CategoryTabs", panel.transform);
            tabsRow.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, 170f);
            tabsRow.GetComponent<RectTransform>().sizeDelta = new Vector2(780f, 56f);
            HorizontalLayoutGroup thlg = tabsRow.AddComponent<HorizontalLayoutGroup>();
            thlg.spacing = 12f;
            thlg.childAlignment = TextAnchor.MiddleCenter;
            thlg.childControlWidth = false;
            thlg.childControlHeight = false;

            Button tabControl = CreateMenuButton("Tab_Control", tabsRow.transform, "CONTROL");
            tabControl.GetComponent<RectTransform>().sizeDelta = new Vector2(180f, 44f);
            Button tabAudio = CreateMenuButton("Tab_Audio", tabsRow.transform, "AUDIO");
            tabAudio.GetComponent<RectTransform>().sizeDelta = new Vector2(180f, 44f);
            Button tabLang = CreateMenuButton("Tab_Language", tabsRow.transform, "LANGUAGE");
            tabLang.GetComponent<RectTransform>().sizeDelta = new Vector2(180f, 44f);
            Button tabDisplay = CreateMenuButton("Tab_Display", tabsRow.transform, "DISPLAY");
            tabDisplay.GetComponent<RectTransform>().sizeDelta = new Vector2(180f, 44f);

            // 1. Control Section
            GameObject secControl = CreateUI("Section_Control", panel.transform);
            secControl.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, -14f);
            secControl.GetComponent<RectTransform>().sizeDelta = new Vector2(760f, 280f);
            Slider deadzoneSlider = CreatePixelSlider("DeadzoneSlider", secControl.transform, "Analog Deadzone", 0.18f, new Vector2(-180f, 80f));
            Slider sensitivitySlider = CreatePixelSlider("SensitivitySlider", secControl.transform, "Stick Sensitivity", 1.0f, new Vector2(180f, 80f));
            sensitivitySlider.minValue = 0.4f;
            sensitivitySlider.maxValue = 2.0f;
            Toggle vibToggle = CreatePixelToggle("VibrationToggle", secControl.transform, "Controller Vibration", true, new Vector2(-180f, 10f));
            Button restoreBtn = CreateMenuButton("Btn_RestoreDefaults", secControl.transform, "RESTORE DEFAULTS");
            restoreBtn.GetComponent<RectTransform>().anchoredPosition = new Vector2(180f, 10f);
            restoreBtn.GetComponent<RectTransform>().sizeDelta = new Vector2(240f, 44f);

            // 2. Audio Section (Master, Music, SFX, UI)
            GameObject secAudio = CreateUI("Section_Audio", panel.transform);
            secAudio.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, -14f);
            secAudio.GetComponent<RectTransform>().sizeDelta = new Vector2(760f, 280f);
            Slider masterSlider = CreatePixelSlider("MasterVolumeSlider", secAudio.transform, "Master Volume", 0.85f, new Vector2(-170f, 80f));
            Slider musicSlider = CreatePixelSlider("MusicVolumeSlider", secAudio.transform, "Music Volume", 0.75f, new Vector2(170f, 80f));
            Slider sfxSlider = CreatePixelSlider("SfxVolumeSlider", secAudio.transform, "SFX Volume", 0.85f, new Vector2(-170f, -10f));
            Slider uiSlider = CreatePixelSlider("UiVolumeSlider", secAudio.transform, "UI Volume", 0.85f, new Vector2(170f, -10f));
            AudioSettingsController audioCtrl = secAudio.AddComponent<AudioSettingsController>();
            SerializedObject aSo = new SerializedObject(audioCtrl);
            aSo.FindProperty("masterVolumeSlider").objectReferenceValue = masterSlider;
            aSo.FindProperty("musicVolumeSlider").objectReferenceValue = musicSlider;
            aSo.FindProperty("sfxVolumeSlider").objectReferenceValue = sfxSlider;
            aSo.FindProperty("uiVolumeSlider").objectReferenceValue = uiSlider;
            aSo.ApplyModifiedPropertiesWithoutUndo();
            secAudio.SetActive(false);

            // 3. Language Section (Temporarily Unavailable)
            GameObject secLang = CreateUI("Section_Language", panel.transform);
            secLang.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, -14f);
            secLang.GetComponent<RectTransform>().sizeDelta = new Vector2(760f, 280f);
            TMP_Text langNotice = CreateTMP("LanguageNotice", secLang.transform, "TEMPORARILY UNAVAILABLE", 16f, MolimoPalette.ChampagneGold, TextAlignmentOptions.Center);
            langNotice.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, 70f);
            langNotice.GetComponent<RectTransform>().sizeDelta = new Vector2(680f, 34f);
            Button ptDisabled = CreateMenuButton("Btn_Lang_PT", secLang.transform, "PORTUGUÊS (UNAVAILABLE)");
            ptDisabled.GetComponent<RectTransform>().anchoredPosition = new Vector2(-170f, -10f);
            ptDisabled.GetComponent<RectTransform>().sizeDelta = new Vector2(280f, 44f);
            ptDisabled.interactable = false;
            Button enDisabled = CreateMenuButton("Btn_Lang_EN", secLang.transform, "ENGLISH (UNAVAILABLE)");
            enDisabled.GetComponent<RectTransform>().anchoredPosition = new Vector2(170f, -10f);
            enDisabled.GetComponent<RectTransform>().sizeDelta = new Vector2(280f, 44f);
            enDisabled.interactable = false;
            secLang.SetActive(false);

            // 4. Display Section
            GameObject secDisplay = CreateUI("Section_Display", panel.transform);
            secDisplay.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, -14f);
            secDisplay.GetComponent<RectTransform>().sizeDelta = new Vector2(760f, 280f);
            Toggle vsyncToggle = CreatePixelToggle("VSyncToggle", secDisplay.transform, "VSync", true, new Vector2(0f, 20f));
            DisplaySettingsController dispCtrl = secDisplay.AddComponent<DisplaySettingsController>();
            SerializedObject dSo = new SerializedObject(dispCtrl);
            dSo.FindProperty("vsyncToggle").objectReferenceValue = vsyncToggle;
            dSo.ApplyModifiedPropertiesWithoutUndo();
            secDisplay.SetActive(false);

            SettingsNavigationController navCtrl = panel.AddComponent<SettingsNavigationController>();
            SerializedObject navSo = new SerializedObject(navCtrl);
            navSo.FindProperty("controlTabButton").objectReferenceValue = tabControl;
            navSo.FindProperty("audioTabButton").objectReferenceValue = tabAudio;
            navSo.FindProperty("languageTabButton").objectReferenceValue = tabLang;
            navSo.FindProperty("displayTabButton").objectReferenceValue = tabDisplay;
            navSo.FindProperty("controlSection").objectReferenceValue = secControl;
            navSo.FindProperty("audioSection").objectReferenceValue = secAudio;
            navSo.FindProperty("languageSection").objectReferenceValue = secLang;
            navSo.FindProperty("displaySection").objectReferenceValue = secDisplay;
            navSo.ApplyModifiedPropertiesWithoutUndo();

            Button applyBtn = CreateMenuButton("Btn_Apply", panel.transform, "APPLY");
            applyBtn.GetComponent<RectTransform>().anchoredPosition = new Vector2(190f, -214f);
            applyBtn.GetComponent<RectTransform>().sizeDelta = new Vector2(200f, 44f);

            Button backBtn = CreateMenuButton("Btn_Back", panel.transform, "BACK");
            backBtn.GetComponent<RectTransform>().anchoredPosition = new Vector2(-190f, -214f);
            backBtn.GetComponent<RectTransform>().sizeDelta = new Vector2(200f, 44f);

            MolimoSettingsPanel settings = panel.AddComponent<MolimoSettingsPanel>();
            SerializedObject so = new SerializedObject(settings);
            so.FindProperty("navigationController").objectReferenceValue = navCtrl;
            so.FindProperty("audioController").objectReferenceValue = audioCtrl;
            so.FindProperty("displayController").objectReferenceValue = dispCtrl;
            so.FindProperty("leftDeadzoneSlider").objectReferenceValue = deadzoneSlider;
            so.FindProperty("sensitivitySlider").objectReferenceValue = sensitivitySlider;
            so.FindProperty("vibrationToggle").objectReferenceValue = vibToggle;
            so.FindProperty("restoreDefaultControlsButton").objectReferenceValue = restoreBtn;
            so.FindProperty("languageNoticeText").objectReferenceValue = langNotice;
            so.FindProperty("portugueseOptionDisabledButton").objectReferenceValue = ptDisabled;
            so.FindProperty("englishOptionDisabledButton").objectReferenceValue = enDisabled;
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

        private static Button CreateMapEdgeButton(
            string name,
            Transform parent,
            string symbol,
            Sprite bgSprite,
            Vector2 anchor,
            Vector2 pivot,
            Vector2 anchoredPos)
        {
            GameObject go = CreateUI(name, parent);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = pivot;
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = new Vector2(34f, 34f);

            Image bg = AddSliced(go, bgSprite, new Color(0.95f, 0.92f, 0.85f, 0.85f));
            bg.raycastTarget = true;

            Button btn = go.AddComponent<Button>();
            go.AddComponent<UIAudioButtonBinder>();

            TMP_Text txt = CreateTMP("Label", go.transform, symbol, 17f, MolimoPalette.RoyalIvory, TextAlignmentOptions.Center);
            StretchFull(txt.gameObject);

            PixelButtonVisuals visuals = go.AddComponent<PixelButtonVisuals>();
            visuals.ConfigureBackgroundTint(
                true,
                new Color(0.92f, 0.88f, 0.80f, 0.82f),
                new Color(1.06f, 1.00f, 0.88f, 0.96f),
                new Color(1.12f, 1.04f, 0.88f, 1.00f),
                new Color(0.84f, 0.74f, 0.56f, 0.95f),
                new Color(0.38f, 0.34f, 0.30f, 0.42f),
                bg);
            SerializedObject vSo = new SerializedObject(visuals);
            vSo.FindProperty("contentTarget").objectReferenceValue = txt.GetComponent<RectTransform>();
            vSo.FindProperty("labelText").objectReferenceValue = txt;
            vSo.ApplyModifiedPropertiesWithoutUndo();
            return btn;
        }

        private static void CreateVisualMapRegion(Transform parent, string name, string title, string stateLabel, Sprite frameSprite, Vector2 pos, Vector2 size)
        {
            GameObject go = CreateUI(name, parent);
            go.GetComponent<RectTransform>().anchoredPosition = pos;
            go.GetComponent<RectTransform>().sizeDelta = size;
            Image regionImg = AddSliced(go, frameSprite, Color.white);
            regionImg.raycastTarget = false;

            TMP_Text lbl = CreateTMP("RegionTitle", go.transform, title, 15f, MolimoPalette.RoyalIvory, TextAlignmentOptions.Left);
            lbl.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, -size.y * 0.34f);
            lbl.GetComponent<RectTransform>().sizeDelta = new Vector2(size.x - 24f, 24f);

            TMP_Text st = CreateTMP("StateBadge", go.transform, stateLabel, 12f, MolimoPalette.ChampagneGold, TextAlignmentOptions.Right);
            st.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, size.y * 0.34f);
            st.GetComponent<RectTransform>().sizeDelta = new Vector2(size.x - 24f, 20f);
        }

        private static Button CreateVisualMapMarker(Transform parent, string name, Sprite iconSprite, string label, Vector2 pos)
        {
            GameObject go = CreateUI(name, parent);
            go.GetComponent<RectTransform>().anchoredPosition = pos;
            go.GetComponent<RectTransform>().sizeDelta = new Vector2(40f, 40f);
            Image img = go.AddComponent<Image>();
            img.sprite = iconSprite;
            img.preserveAspect = true;
            img.raycastTarget = true;

            Button btn = go.AddComponent<Button>();
            go.AddComponent<UIAudioButtonBinder>();

            TMP_Text lbl = CreateTMP("Label", go.transform, label, 12f, MolimoPalette.AgedParchment, TextAlignmentOptions.Center);
            lbl.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, -26f);
            lbl.GetComponent<RectTransform>().sizeDelta = new Vector2(180f, 18f);

            PixelButtonVisuals visuals = go.AddComponent<PixelButtonVisuals>();
            visuals.ConfigureBackgroundTint(
                true,
                Color.white,
                new Color(1.12f, 1.06f, 0.92f, 1f),
                new Color(1.18f, 1.10f, 0.94f, 1f),
                new Color(0.86f, 0.78f, 0.62f, 1f),
                new Color(0.55f, 0.50f, 0.45f, 0.5f),
                img);
            SerializedObject vSo = new SerializedObject(visuals);
            vSo.FindProperty("contentTarget").objectReferenceValue = lbl.GetComponent<RectTransform>();
            vSo.FindProperty("labelText").objectReferenceValue = lbl;
            vSo.ApplyModifiedPropertiesWithoutUndo();
            return btn;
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
                InputAction pt = actionsAsset.FindAction("UI/Point");
                InputAction clk = actionsAsset.FindAction("UI/Click");
                InputAction mid = actionsAsset.FindAction("UI/MiddleClick");
                InputAction rgt = actionsAsset.FindAction("UI/RightClick");
                InputAction scr = actionsAsset.FindAction("UI/ScrollWheel");
                if (pt != null) uiModule.point = InputActionReference.Create(pt);
                if (clk != null) uiModule.leftClick = InputActionReference.Create(clk);
                if (mid != null) uiModule.middleClick = InputActionReference.Create(mid);
                if (rgt != null) uiModule.rightClick = InputActionReference.Create(rgt);
                if (scr != null) uiModule.scrollWheel = InputActionReference.Create(scr);
            }
            uiModule.deselectOnBackgroundClick = false;
            uiModule.moveRepeatDelay = 0.42f;
            uiModule.moveRepeatRate = 0.12f;
        }

        private static Button CreateMenuButton(string name, Transform parent, string label, string _unusedSilhouettePath = null)
        {
            Sprite normal = LoadSprite("Buttons/btn_minimal_normal.png");
            Sprite hover = LoadSprite("Buttons/btn_minimal_hover.png");
            Sprite pressed = LoadSprite("Buttons/btn_minimal_pressed.png");
            Sprite disabled = LoadSprite("Buttons/btn_minimal_disabled.png");

            GameObject go = CreateUI(name, parent);
            go.GetComponent<RectTransform>().sizeDelta = new Vector2(240f, 44f);
            AddSliced(go, normal, Color.white);
            Button btn = go.AddComponent<Button>();
            btn.transition = Selectable.Transition.SpriteSwap;
            btn.spriteState = new SpriteState
            {
                highlightedSprite = hover,
                selectedSprite = hover,
                pressedSprite = pressed,
                disabledSprite = disabled
            };
            go.AddComponent<UIAudioButtonBinder>();

            GameObject content = CreateUI("Content", go.transform);
            StretchFull(content, 4f);

            // Strictly Text-Only Architectural Button (zero icons/silhouettes on standard buttons)
            TMP_Text txt = CreateTMP("Label", content.transform, label, 15f, MolimoPalette.RoyalIvory, TextAlignmentOptions.Center);
            RectTransform txtRt = txt.GetComponent<RectTransform>();
            txtRt.anchoredPosition = Vector2.zero;
            txtRt.sizeDelta = new Vector2(224f, 26f);

            PixelButtonVisuals visuals = go.AddComponent<PixelButtonVisuals>();
            SerializedObject vSo = new SerializedObject(visuals);
            vSo.FindProperty("contentTarget").objectReferenceValue = content.GetComponent<RectTransform>();
            vSo.FindProperty("labelText").objectReferenceValue = txt;
            vSo.ApplyModifiedPropertiesWithoutUndo();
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
