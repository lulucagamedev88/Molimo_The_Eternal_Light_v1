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
    /// Construtor oficial do pacote MOLIMO para Unity 6.5.
    /// Gera Prefabs modulares, valida definições Pixel Art e monta a cena Molimo_UI_Demo.
    /// </summary>
    public static class MolimoPackageBuilder
    {
        private const string RootPath = "Assets/molimo_royal_fantasy_futurism_ui_kit/MolimoByLulucaGameDev";

        [MenuItem("Molimo/1. Validar Definições Pixel Art dos Sprites")]
        public static void EnforcePixelArtImportSettings()
        {
            string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { $"{RootPath}/Art" });
            int updated = 0;

            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer == null) continue;

                bool isBackdrop = path.EndsWith("hud_ruins_backdrop.png", StringComparison.OrdinalIgnoreCase);
                bool isVeins = path.EndsWith("veins_kingdom_tile.png", StringComparison.OrdinalIgnoreCase);

                importer.textureType = isVeins ? TextureImporterType.Default : TextureImporterType.Sprite;
                importer.filterMode = FilterMode.Point;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.mipmapEnabled = false;
                importer.alphaIsTransparency = true;
                importer.wrapMode = isVeins ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;

                if (!isVeins)
                {
                    importer.spriteImportMode = SpriteImportMode.Single;
                    importer.spritePixelsPerUnit = isBackdrop ? 100f : 16f;
                    TextureImporterSettings settings = new TextureImporterSettings();
                    importer.ReadTextureSettings(settings);
                    settings.spriteMeshType = SpriteMeshType.FullRect;
                    importer.SetTextureSettings(settings);
                }

                importer.SaveAndReimport();
                updated++;
            }

            Debug.Log($"[Molimo] {updated} texturas validadas com FilterMode.Point e Compression.None.");
        }

        [MenuItem("Molimo/2. Construir Prefabs e Cena Molimo_UI_Demo")]
        public static void BuildPrefabsAndDemoScene()
        {
            EnsureDirectories();
            MolimoDemoDatabaseSO demoDb = LoadOrCreateDemoDatabase();

            // 1. Common Prefabs
            GameObject modalPrefab = BuildConfirmationModalPrefab();
            GameObject tooltipPrefab = BuildTooltipPrefab();

            // 2. Module Prefabs
            GameObject hudPrefab = BuildHudPrefab(demoDb);
            GameObject invPrefab = BuildInventoryPrefab(modalPrefab, tooltipPrefab);
            GameObject equipPrefab = BuildEquipmentPrefab();
            GameObject shopPrefab = BuildShopPrefab(modalPrefab);

            // 3. Demo Scene
            BuildDemoScene(demoDb, hudPrefab, invPrefab, equipPrefab, shopPrefab, modalPrefab, tooltipPrefab);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[Molimo] Prefabs e cena Molimo_UI_Demo gerados com sucesso em Unity 6.5.");
        }

        private static void EnsureDirectories()
        {
            string[] folders =
            {
                $"{RootPath}/Prefabs/HUD",
                $"{RootPath}/Prefabs/Inventory",
                $"{RootPath}/Prefabs/Equipment",
                $"{RootPath}/Prefabs/Shop",
                $"{RootPath}/Prefabs/Common",
                $"{RootPath}/Scenes/UI_Demo",
                $"{RootPath}/ScriptableObjects/Items",
                $"{RootPath}/ScriptableObjects/Equipment",
                $"{RootPath}/ScriptableObjects/Shop"
            };

            foreach (string folder in folders)
            {
                if (!AssetDatabase.IsValidFolder(folder))
                {
                    Directory.CreateDirectory(folder);
                }
            }
            AssetDatabase.Refresh();
        }

        private static MolimoDemoDatabaseSO LoadOrCreateDemoDatabase()
        {
            string dbPath = $"{RootPath}/ScriptableObjects/MolimoDemoDatabase.asset";
            MolimoDemoDatabaseSO db = AssetDatabase.LoadAssetAtPath<MolimoDemoDatabaseSO>(dbPath);
            if (db != null && db.InitialInventory.Count > 0)
            {
                return db;
            }

            if (db == null)
            {
                db = ScriptableObject.CreateInstance<MolimoDemoDatabaseSO>();
                AssetDatabase.CreateAsset(db, dbPath);
            }

            var invSeeds = new List<DemoInventorySeed>();
            string[] itemGuids = AssetDatabase.FindAssets("t:MolimoItemSO", new[] { $"{RootPath}/ScriptableObjects/Items" });
            foreach (string guid in itemGuids)
            {
                MolimoItemSO item = AssetDatabase.LoadAssetAtPath<MolimoItemSO>(AssetDatabase.GUIDToAssetPath(guid));
                if (item != null)
                {
                    int qty = item.ItemId == "fragmento-luz" ? 3 :
                              item.ItemId == "seiva-real" ? 4 :
                              item.ItemId == "ambar-restauracao" ? 6 :
                              item.ItemId == "selo-real" ? 2 : 1;
                    invSeeds.Add(new DemoInventorySeed { item = item, quantity = qty });
                }
            }

            var equipSeeds = new List<DemoEquipmentSeed>();
            var shopSeeds = new List<DemoShopSeed>();

            foreach (DemoInventorySeed seed in invSeeds)
            {
                if (seed.item.ItemId == "lamina-aurora") equipSeeds.Add(new DemoEquipmentSeed { slotType = EquipmentSlotType.ArmaPrincipal, item = seed.item });
                if (seed.item.ItemId == "egide-guardia") equipSeeds.Add(new DemoEquipmentSeed { slotType = EquipmentSlotType.EscudoAncestral, item = seed.item });
                if (seed.item.ItemId == "peitoral-marfim") equipSeeds.Add(new DemoEquipmentSeed { slotType = EquipmentSlotType.Peitoral, item = seed.item });
                if (seed.item.ItemId == "coroa-filigrana") equipSeeds.Add(new DemoEquipmentSeed { slotType = EquipmentSlotType.Diadema, item = seed.item });
                if (seed.item.ItemId == "manto-deserto") equipSeeds.Add(new DemoEquipmentSeed { slotType = EquipmentSlotType.Manto, item = seed.item });
                if (seed.item.ItemId == "grevas-bronze") equipSeeds.Add(new DemoEquipmentSeed { slotType = EquipmentSlotType.Grevas, item = seed.item });
                if (seed.item.ItemId == "amuleto-deusa") equipSeeds.Add(new DemoEquipmentSeed { slotType = EquipmentSlotType.Amuleto, item = seed.item });
                if (seed.item.ItemId == "anel-solar") equipSeeds.Add(new DemoEquipmentSeed { slotType = EquipmentSlotType.Anel, item = seed.item });

                if (seed.item.ItemId == "espada-solsticio" ||
                    seed.item.ItemId == "coroa-filigrana" ||
                    seed.item.ItemId == "anel-solar" ||
                    seed.item.ItemId == "fragmento-luz" ||
                    seed.item.ItemId == "seiva-real" ||
                    seed.item.ItemId == "ambar-restauracao")
                {
                    shopSeeds.Add(new DemoShopSeed { item = seed.item, stock = seed.quantity });
                }
            }

            db.ConfigureRuntime(1450, invSeeds, equipSeeds, shopSeeds);
            EditorUtility.SetDirty(db);
            return db;
        }

        private static Sprite LoadSprite(string relativeArtPath)
        {
            return AssetDatabase.LoadAssetAtPath<Sprite>($"{RootPath}/Art/{relativeArtPath}");
        }

        private static Texture2D LoadTexture(string relativeArtPath)
        {
            return AssetDatabase.LoadAssetAtPath<Texture2D>($"{RootPath}/Art/{relativeArtPath}");
        }

        private static GameObject CreateUIObject(string name, Transform parent)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return go;
        }

        private static Image AddSlicedImage(GameObject go, Sprite sprite, Color tint)
        {
            Image img = go.AddComponent<Image>();
            img.sprite = sprite;
            img.type = Image.Type.Sliced;
            img.color = tint;
            return img;
        }

        private static void AddVeinsLayer(Transform panelParent, float opacity = 0.08f, Vector2 offset = default)
        {
            GameObject veinsGo = CreateUIObject("VeinsOfTheKingdom", panelParent);
            RectTransform rt = veinsGo.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(8f, 8f);
            rt.offsetMax = new Vector2(-8f, -8f);

            VeinsPatternController veins = veinsGo.AddComponent<VeinsPatternController>();
            veins.SetTexture(LoadTexture("UI/Veins/veins_kingdom_tile.png"));
            veins.SetOpacity(opacity);
            veins.SetTileOffset(offset);
            veins.SetPatternActive(true);
            veinsGo.transform.SetAsFirstSibling();
        }

        private static TMP_Text CreateTMP(
            string name,
            Transform parent,
            string text,
            float fontSize,
            Color color,
            TextAlignmentOptions alignment = TextAlignmentOptions.Left)
        {
            GameObject go = CreateUIObject(name, parent);
            TextMeshProUGUI tmp = go.AddComponent<TextMeshProUGUI>();
            tmp.text = text;
            tmp.fontSize = fontSize;
            tmp.color = color;
            tmp.alignment = alignment;
            tmp.raycastTarget = false;
            return tmp;
        }

        private static Button CreatePixelButton(
            string name,
            Transform parent,
            string label,
            Sprite normalSprite,
            Color labelColor,
            Vector2 size)
        {
            GameObject btnGo = CreateUIObject(name, parent);
            RectTransform rt = btnGo.GetComponent<RectTransform>();
            rt.sizeDelta = size;

            AddSlicedImage(btnGo, normalSprite, Color.white);
            Button btn = btnGo.AddComponent<Button>();

            TMP_Text txt = CreateTMP("Label", btnGo.transform, label, 18f, labelColor, TextAlignmentOptions.Center);
            RectTransform txtRt = txt.GetComponent<RectTransform>();
            txtRt.anchorMin = Vector2.zero;
            txtRt.anchorMax = Vector2.one;
            txtRt.offsetMin = Vector2.zero;
            txtRt.offsetMax = Vector2.zero;

            return btn;
        }

        private static GameObject BuildConfirmationModalPrefab()
        {
            GameObject root = new GameObject("Molimo_ConfirmationModal", typeof(RectTransform));
            RectTransform rootRt = root.GetComponent<RectTransform>();
            rootRt.anchorMin = Vector2.zero;
            rootRt.anchorMax = Vector2.one;
            rootRt.offsetMin = Vector2.zero;
            rootRt.offsetMax = Vector2.zero;

            Image dim = root.AddComponent<Image>();
            dim.color = new Color(0.04f, 0.03f, 0.025f, 0.85f);

            GameObject window = CreateUIObject("Window", root.transform);
            RectTransform winRt = window.GetComponent<RectTransform>();
            winRt.sizeDelta = new Vector2(560f, 300f);
            AddSlicedImage(window, LoadSprite("UI/Components/window_confirm_bg.png"), Color.white);
            AddVeinsLayer(window.transform, 0.085f, new Vector2(25f, 35f));

            TMP_Text title = CreateTMP("Title", window.transform, "Confirmar Operação", 26f, MolimoPalette.ChampagneGold);
            title.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, 100f);
            title.GetComponent<RectTransform>().sizeDelta = new Vector2(480f, 40f);

            GameObject iconSlot = CreateUIObject("IconSlot", window.transform);
            iconSlot.GetComponent<RectTransform>().anchoredPosition = new Vector2(-190f, 10f);
            iconSlot.GetComponent<RectTransform>().sizeDelta = new Vector2(72f, 72f);
            AddSlicedImage(iconSlot, LoadSprite("UI/Inventory/slot_noble.png"), Color.white);

            GameObject iconGo = CreateUIObject("Icon", iconSlot.transform);
            iconGo.GetComponent<RectTransform>().sizeDelta = new Vector2(48f, 48f);
            Image iconImg = iconGo.AddComponent<Image>();
            iconImg.preserveAspect = true;

            TMP_Text msg = CreateTMP("Message", window.transform, "Deseja confirmar esta ação?", 18f, MolimoPalette.AgedParchment);
            msg.GetComponent<RectTransform>().anchoredPosition = new Vector2(45f, 10f);
            msg.GetComponent<RectTransform>().sizeDelta = new Vector2(360f, 84f);

            Button cancelBtn = CreatePixelButton(
                "CancelButton",
                window.transform,
                "Cancelar",
                LoadSprite("UI/Components/btn_secondary_normal.png"),
                MolimoPalette.RoyalIvory,
                new Vector2(140f, 46f));
            cancelBtn.GetComponent<RectTransform>().anchoredPosition = new Vector2(40f, -95f);

            Button confirmBtn = CreatePixelButton(
                "ConfirmButton",
                window.transform,
                "Confirmar",
                LoadSprite("UI/Components/btn_primary_normal.png"),
                MolimoPalette.ObsidianVoid,
                new Vector2(150f, 46f));
            confirmBtn.GetComponent<RectTransform>().anchoredPosition = new Vector2(195f, -95f);

            MolimoConfirmationModal modal = root.AddComponent<MolimoConfirmationModal>();
            SerializedObject so = new SerializedObject(modal);
            so.FindProperty("modalRoot").objectReferenceValue = root;
            so.FindProperty("titleText").objectReferenceValue = title;
            so.FindProperty("messageText").objectReferenceValue = msg;
            so.FindProperty("itemIconImage").objectReferenceValue = iconImg;
            so.FindProperty("confirmButton").objectReferenceValue = confirmBtn;
            so.FindProperty("cancelButton").objectReferenceValue = cancelBtn;
            so.FindProperty("confirmButtonLabel").objectReferenceValue = confirmBtn.GetComponentInChildren<TMP_Text>();
            so.ApplyModifiedPropertiesWithoutUndo();

            string path = $"{RootPath}/Prefabs/Common/Molimo_ConfirmationModal.prefab";
            GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, path);
            UnityEngine.Object.DestroyImmediate(root);
            return saved;
        }

        private static GameObject BuildTooltipPrefab()
        {
            GameObject root = new GameObject("Molimo_Tooltip", typeof(RectTransform));
            RectTransform rt = root.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(320f, 140f);
            rt.pivot = new Vector2(0f, 1f);

            AddSlicedImage(root, LoadSprite("UI/Components/tooltip_bg.png"), Color.white);
            AddVeinsLayer(root.transform, 0.06f, Vector2.zero);

            TMP_Text title = CreateTMP("Title", root.transform, "Item", 20f, MolimoPalette.RoyalIvory);
            title.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, 40f);
            title.GetComponent<RectTransform>().sizeDelta = new Vector2(280f, 28f);

            TMP_Text sub = CreateTMP("Subtitle", root.transform, "Categoria · Raridade", 14f, MolimoPalette.AntiqueGold);
            sub.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, 14f);
            sub.GetComponent<RectTransform>().sizeDelta = new Vector2(280f, 22f);

            TMP_Text body = CreateTMP("Body", root.transform, "Descrição do item.", 14f, MolimoPalette.SandDust);
            body.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, -26f);
            body.GetComponent<RectTransform>().sizeDelta = new Vector2(280f, 52f);

            MolimoTooltipController ctrl = root.AddComponent<MolimoTooltipController>();
            SerializedObject so = new SerializedObject(ctrl);
            so.FindProperty("tooltipRoot").objectReferenceValue = root;
            so.FindProperty("tooltipRect").objectReferenceValue = rt;
            so.FindProperty("titleText").objectReferenceValue = title;
            so.FindProperty("subtitleText").objectReferenceValue = sub;
            so.FindProperty("bodyText").objectReferenceValue = body;
            so.ApplyModifiedPropertiesWithoutUndo();

            string path = $"{RootPath}/Prefabs/Common/Molimo_Tooltip.prefab";
            GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, path);
            UnityEngine.Object.DestroyImmediate(root);
            return saved;
        }

        private static GameObject BuildHudPrefab(MolimoDemoDatabaseSO db)
        {
            GameObject root = new GameObject("Molimo_HUD", typeof(RectTransform));
            RectTransform rootRt = root.GetComponent<RectTransform>();
            rootRt.anchorMin = Vector2.zero;
            rootRt.anchorMax = Vector2.one;
            rootRt.offsetMin = Vector2.zero;
            rootRt.offsetMax = Vector2.zero;

            // Top-left status panel (Kim Portrait + Health + Stamina + Special Skill Charge)
            GameObject statusPanel = CreateUIObject("StatusPanel", root.transform);
            RectTransform spRt = statusPanel.GetComponent<RectTransform>();
            spRt.anchorMin = new Vector2(0f, 1f);
            spRt.anchorMax = new Vector2(0f, 1f);
            spRt.pivot = new Vector2(0f, 1f);
            spRt.anchoredPosition = new Vector2(32f, -32f);
            spRt.sizeDelta = new Vector2(490f, 184f);
            AddSlicedImage(statusPanel, LoadSprite("UI/Components/panel_royal_bg.png"), Color.white);
            AddVeinsLayer(statusPanel.transform, 0.085f, new Vector2(12f, 8f));

            GameObject portraitFrame = CreateUIObject("KimPortraitFrame", statusPanel.transform);
            portraitFrame.GetComponent<RectTransform>().anchoredPosition = new Vector2(-172f, 16f);
            portraitFrame.GetComponent<RectTransform>().sizeDelta = new Vector2(104f, 104f);
            Image portraitFrameImg = AddSlicedImage(portraitFrame, LoadSprite("UI/HUD/hud_kim_portrait_frame.png"), Color.white);

            GameObject critOverlay = CreateUIObject("CriticalFrameOverlay", portraitFrame.transform);
            critOverlay.GetComponent<RectTransform>().sizeDelta = new Vector2(108f, 108f);
            Image critImg = AddSlicedImage(critOverlay, LoadSprite("UI/Inventory/slot_selected_overlay.png"), MolimoPalette.CriticalAlert);
            critImg.raycastTarget = false;
            critOverlay.SetActive(false);

            GameObject portraitGo = CreateUIObject("KimPortraitDemo", portraitFrame.transform);
            portraitGo.GetComponent<RectTransform>().sizeDelta = new Vector2(88f, 88f);
            Image portraitImg = portraitGo.AddComponent<Image>();
            portraitImg.sprite = LoadSprite("UI/HUD/hud_kim_portrait_demo.png");
            portraitImg.preserveAspect = true;

            TMP_Text condLabel = CreateTMP("ConditionLabel", statusPanel.transform, "EM COMBATE", 13f, MolimoPalette.ChampagneGold, TextAlignmentOptions.Center);
            condLabel.GetComponent<RectTransform>().anchoredPosition = new Vector2(-172f, -54f);
            condLabel.GetComponent<RectTransform>().sizeDelta = new Vector2(118f, 22f);

            MolimoSegmentedBar hpBar = BuildSegmentedBar("HealthBar", statusPanel.transform, "VIDA", 10, ProgressBarTone.Ruby, new Vector2(56f, 52f), includeTrail: true);
            MolimoSegmentedBar stamBar = BuildSegmentedBar("StaminaBar", statusPanel.transform, "STAMINA", 8, ProgressBarTone.Olive, new Vector2(56f, 2f), includeTrail: false);
            MolimoSpecialChargeBar specialBar = BuildSpecialChargeBar(statusPanel.transform, new Vector2(56f, -50f));

            // Top-right region & Aurum
            GameObject regionPanel = CreateUIObject("RegionPanel", root.transform);
            RectTransform rpRt = regionPanel.GetComponent<RectTransform>();
            rpRt.anchorMin = new Vector2(1f, 1f);
            rpRt.anchorMax = new Vector2(1f, 1f);
            rpRt.pivot = new Vector2(1f, 1f);
            rpRt.anchoredPosition = new Vector2(-32f, -32f);
            rpRt.sizeDelta = new Vector2(280f, 76f);
            AddSlicedImage(regionPanel, LoadSprite("UI/Components/panel_royal_bg.png"), Color.white);
            AddVeinsLayer(regionPanel.transform, 0.085f, new Vector2(96f, 24f));

            TMP_Text regionTitle = CreateTMP("RegionTitle", regionPanel.transform, "Santuário de Solis", 17f, MolimoPalette.RoyalIvory, TextAlignmentOptions.Right);
            regionTitle.GetComponent<RectTransform>().anchoredPosition = new Vector2(-18f, 12f);
            regionTitle.GetComponent<RectTransform>().sizeDelta = new Vector2(220f, 24f);

            TMP_Text regionSub = CreateTMP("RegionSubtitle", regionPanel.transform, "Setor Exterior · Nível II", 13f, MolimoPalette.SandDust, TextAlignmentOptions.Right);
            regionSub.GetComponent<RectTransform>().anchoredPosition = new Vector2(-18f, -12f);
            regionSub.GetComponent<RectTransform>().sizeDelta = new Vector2(220f, 20f);

            GameObject aurumPanel = CreateUIObject("AurumPanel", root.transform);
            RectTransform apRt = aurumPanel.GetComponent<RectTransform>();
            apRt.anchorMin = new Vector2(1f, 1f);
            apRt.anchorMax = new Vector2(1f, 1f);
            apRt.pivot = new Vector2(1f, 1f);
            apRt.anchoredPosition = new Vector2(-32f, -118f);
            apRt.sizeDelta = new Vector2(170f, 42f);
            AddSlicedImage(aurumPanel, LoadSprite("UI/Components/panel_simple_bg.png"), Color.white);
            AddVeinsLayer(aurumPanel.transform, 0.07f, new Vector2(44f, 60f));

            TMP_Text aurumTxt = CreateTMP("AurumText", aurumPanel.transform, "1.450 Aurum", 16f, MolimoPalette.ChampagneGold, TextAlignmentOptions.Center);
            aurumTxt.GetComponent<RectTransform>().sizeDelta = new Vector2(150f, 28f);

            // Bottom-left quick loadout
            GameObject loadoutPanel = CreateUIObject("LoadoutPanel", root.transform);
            RectTransform lpRt = loadoutPanel.GetComponent<RectTransform>();
            lpRt.anchorMin = new Vector2(0f, 0f);
            lpRt.anchorMax = new Vector2(0f, 0f);
            lpRt.pivot = new Vector2(0f, 0f);
            lpRt.anchoredPosition = new Vector2(32f, 32f);
            lpRt.sizeDelta = new Vector2(430f, 114f);
            AddSlicedImage(loadoutPanel, LoadSprite("UI/Components/panel_royal_bg.png"), Color.white);
            AddVeinsLayer(loadoutPanel.transform, 0.09f, new Vector2(140f, 40f));

            MolimoQuickSlotView weaponSlot = BuildQuickSlot("WeaponSlot", loadoutPanel.transform, "[1] Espada", new Vector2(-150f, 8f));
            MolimoQuickSlotView shieldSlot = BuildQuickSlot("ShieldSlot", loadoutPanel.transform, "[2] Égide", new Vector2(-68f, 8f));
            MolimoQuickSlotView elixirSlot = BuildQuickSlot("ElixirSlot", loadoutPanel.transform, "[Q] Seiva", new Vector2(14f, 8f));

            TMP_Text weaponName = CreateTMP("WeaponName", loadoutPanel.transform, "Lâmina da Aurora", 16f, MolimoPalette.RoyalIvory);
            weaponName.GetComponent<RectTransform>().anchoredPosition = new Vector2(130f, 14f);
            weaponName.GetComponent<RectTransform>().sizeDelta = new Vector2(150f, 24f);

            TMP_Text stanceText = CreateTMP("StanceText", loadoutPanel.transform, "Postura: Guarda Ativa", 13f, MolimoPalette.SandDust);
            stanceText.GetComponent<RectTransform>().anchoredPosition = new Vector2(130f, -10f);
            stanceText.GetComponent<RectTransform>().sizeDelta = new Vector2(150f, 22f);

            // Bottom-center prompt
            GameObject promptPanel = CreateUIObject("InteractionPrompt", root.transform);
            RectTransform ppRt = promptPanel.GetComponent<RectTransform>();
            ppRt.anchorMin = new Vector2(0.5f, 0f);
            ppRt.anchorMax = new Vector2(0.5f, 0f);
            ppRt.pivot = new Vector2(0.5f, 0f);
            ppRt.anchoredPosition = new Vector2(0f, 36f);
            ppRt.sizeDelta = new Vector2(380f, 44f);
            AddSlicedImage(promptPanel, LoadSprite("UI/HUD/hud_prompt_bg.png"), Color.white);
            TMP_Text promptTxt = CreateTMP("PromptText", promptPanel.transform, "[Botão Direito] Aparar Golpe Ancestral", 15f, MolimoPalette.RoyalIvory, TextAlignmentOptions.Center);
            promptTxt.GetComponent<RectTransform>().sizeDelta = new Vector2(350f, 30f);

            MolimoHudController hud = root.AddComponent<MolimoHudController>();
            SerializedObject so = new SerializedObject(hud);
            so.FindProperty("portraitImage").objectReferenceValue = portraitImg;
            so.FindProperty("portraitFrameImage").objectReferenceValue = portraitFrameImg;
            so.FindProperty("criticalFrameOverlay").objectReferenceValue = critOverlay;
            so.FindProperty("healthBar").objectReferenceValue = hpBar;
            so.FindProperty("staminaBar").objectReferenceValue = stamBar;
            so.FindProperty("specialChargeBar").objectReferenceValue = specialBar;
            so.FindProperty("conditionLabel").objectReferenceValue = condLabel;
            so.FindProperty("regionTitleText").objectReferenceValue = regionTitle;
            so.FindProperty("regionSubtitleText").objectReferenceValue = regionSub;
            so.FindProperty("aurumBalanceText").objectReferenceValue = aurumTxt;
            so.FindProperty("interactionPromptText").objectReferenceValue = promptTxt;
            so.FindProperty("activeWeaponNameText").objectReferenceValue = weaponName;
            so.FindProperty("stanceLabelText").objectReferenceValue = stanceText;
            so.FindProperty("primaryWeaponSlot").objectReferenceValue = weaponSlot;
            so.FindProperty("shieldSlot").objectReferenceValue = shieldSlot;
            so.FindProperty("elixirSlot").objectReferenceValue = elixirSlot;
            so.ApplyModifiedPropertiesWithoutUndo();

            string path = $"{RootPath}/Prefabs/HUD/Molimo_HUD.prefab";
            GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, path);
            UnityEngine.Object.DestroyImmediate(root);
            return saved;
        }

        private static MolimoSegmentedBar BuildSegmentedBar(
            string name,
            Transform parent,
            string title,
            int count,
            ProgressBarTone tone,
            Vector2 anchoredPos,
            bool includeTrail)
        {
            GameObject barRoot = CreateUIObject(name, parent);
            RectTransform rt = barRoot.GetComponent<RectTransform>();
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = new Vector2(288f, 46f);

            TMP_Text lbl = CreateTMP("Label", barRoot.transform, title, 14f, MolimoPalette.AgedParchment);
            lbl.GetComponent<RectTransform>().anchoredPosition = new Vector2(-60f, 14f);
            lbl.GetComponent<RectTransform>().sizeDelta = new Vector2(160f, 20f);

            TMP_Text val = CreateTMP("Value", barRoot.transform, "85 / 100", 14f, MolimoPalette.RoyalIvory, TextAlignmentOptions.Right);
            val.GetComponent<RectTransform>().anchoredPosition = new Vector2(72f, 14f);
            val.GetComponent<RectTransform>().sizeDelta = new Vector2(120f, 20f);

            GameObject frame = CreateUIObject("Frame", barRoot.transform);
            frame.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, -8f);
            frame.GetComponent<RectTransform>().sizeDelta = new Vector2(288f, 22f);
            AddSlicedImage(frame, LoadSprite("UI/Components/bar_frame.png"), Color.white);

            Image trailImg = null;
            if (includeTrail)
            {
                GameObject trailGo = CreateUIObject("DamageTrail", frame.transform);
                RectTransform trailRt = trailGo.GetComponent<RectTransform>();
                trailRt.anchorMin = Vector2.zero;
                trailRt.anchorMax = Vector2.one;
                trailRt.offsetMin = new Vector2(4f, 4f);
                trailRt.offsetMax = new Vector2(-4f, -4f);
                trailImg = trailGo.AddComponent<Image>();
                trailImg.sprite = LoadSprite("UI/HUD/hud_health_damage_trail.png");
                trailImg.type = Image.Type.Filled;
                trailImg.fillMethod = Image.FillMethod.Horizontal;
                trailImg.fillAmount = 0.85f;
                trailImg.raycastTarget = false;
            }

            GameObject segHost = CreateUIObject("Segments", frame.transform);
            RectTransform shRt = segHost.GetComponent<RectTransform>();
            shRt.anchorMin = Vector2.zero;
            shRt.anchorMax = Vector2.one;
            shRt.offsetMin = new Vector2(4f, 4f);
            shRt.offsetMax = new Vector2(-4f, -4f);

            HorizontalLayoutGroup hlg = segHost.AddComponent<HorizontalLayoutGroup>();
            hlg.padding = new RectOffset(0, 0, 0, 0);
            hlg.spacing = 3f;
            hlg.childForceExpandWidth = true;
            hlg.childForceExpandHeight = true;

            var segImages = new List<Image>();
            Sprite emptySprite = LoadSprite("UI/Components/bar_segment_bg.png");
            for (int i = 0; i < count; i++)
            {
                GameObject segGo = CreateUIObject($"Seg_{i}", segHost.transform);
                Image segImg = AddSlicedImage(segGo, emptySprite, Color.white);
                segImages.Add(segImg);
            }

            MolimoSegmentedBar bar = barRoot.AddComponent<MolimoSegmentedBar>();
            SerializedObject so = new SerializedObject(bar);
            so.FindProperty("labelText").objectReferenceValue = lbl;
            so.FindProperty("valueText").objectReferenceValue = val;
            if (trailImg != null)
            {
                so.FindProperty("damageTrailImage").objectReferenceValue = trailImg;
            }
            so.ApplyModifiedPropertiesWithoutUndo();

            bar.SetSprites(
                LoadSprite("UI/HUD/hud_health_fill_ruby.png"),
                LoadSprite("UI/Components/bar_fill_olive.png"),
                LoadSprite("UI/Components/bar_fill_amber.png"),
                LoadSprite("UI/Components/bar_fill_clay.png"),
                LoadSprite("UI/Components/bar_fill_amber.png"),
                emptySprite);
            bar.ConfigureSegments(segImages, title, tone);
            return bar;
        }

        private static MolimoSpecialChargeBar BuildSpecialChargeBar(Transform parent, Vector2 anchoredPos)
        {
            GameObject root = CreateUIObject("SpecialChargeBar", parent);
            RectTransform rt = root.GetComponent<RectTransform>();
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = new Vector2(288f, 44f);

            GameObject crestGo = CreateUIObject("ReadyCrest", root.transform);
            crestGo.GetComponent<RectTransform>().anchoredPosition = new Vector2(-134f, 13f);
            crestGo.GetComponent<RectTransform>().sizeDelta = new Vector2(18f, 18f);
            Image crestImg = crestGo.AddComponent<Image>();
            crestImg.sprite = LoadSprite("UI/HUD/hud_special_ready_crest.png");
            crestImg.preserveAspect = true;

            TMP_Text lbl = CreateTMP("Label", root.transform, "EM CARREGAMENTO", 12f, MolimoPalette.SandDust);
            lbl.GetComponent<RectTransform>().anchoredPosition = new Vector2(-42f, 13f);
            lbl.GetComponent<RectTransform>().sizeDelta = new Vector2(156f, 18f);

            TMP_Text cnt = CreateTMP("Counter", root.transform, "6 / 10", 13f, MolimoPalette.ChampagneGold, TextAlignmentOptions.Right);
            cnt.GetComponent<RectTransform>().anchoredPosition = new Vector2(80f, 13f);
            cnt.GetComponent<RectTransform>().sizeDelta = new Vector2(110f, 18f);

            GameObject frame = CreateUIObject("OrnamentalFrame", root.transform);
            frame.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, -8f);
            frame.GetComponent<RectTransform>().sizeDelta = new Vector2(288f, 20f);
            Image frameImg = AddSlicedImage(frame, LoadSprite("UI/HUD/hud_special_frame.png"), Color.white);

            GameObject fillGo = CreateUIObject("Fill", frame.transform);
            RectTransform fillRt = fillGo.GetComponent<RectTransform>();
            fillRt.anchorMin = Vector2.zero;
            fillRt.anchorMax = Vector2.one;
            fillRt.offsetMin = new Vector2(6f, 4f);
            fillRt.offsetMax = new Vector2(-6f, -4f);
            Image fillImg = fillGo.AddComponent<Image>();
            fillImg.sprite = LoadSprite("UI/HUD/hud_special_fill_champagne.png");
            fillImg.type = Image.Type.Filled;
            fillImg.fillMethod = Image.FillMethod.Horizontal;
            fillImg.fillAmount = 0.6f;

            MolimoSpecialChargeBar comp = root.AddComponent<MolimoSpecialChargeBar>();
            SerializedObject so = new SerializedObject(comp);
            so.FindProperty("fillImage").objectReferenceValue = fillImg;
            so.FindProperty("ornamentalFrameImage").objectReferenceValue = frameImg;
            so.FindProperty("readyCrestIcon").objectReferenceValue = crestImg;
            so.FindProperty("counterText").objectReferenceValue = cnt;
            so.FindProperty("stateLabelText").objectReferenceValue = lbl;
            so.ApplyModifiedPropertiesWithoutUndo();
            return comp;
        }

        private static MolimoQuickSlotView BuildQuickSlot(string name, Transform parent, string keybind, Vector2 pos)
        {
            GameObject slotGo = CreateUIObject(name, parent);
            slotGo.GetComponent<RectTransform>().anchoredPosition = pos;
            slotGo.GetComponent<RectTransform>().sizeDelta = new Vector2(68f, 68f);
            Image frameImg = AddSlicedImage(slotGo, LoadSprite("UI/Inventory/slot_sacred.png"), Color.white);

            GameObject iconGo = CreateUIObject("Icon", slotGo.transform);
            iconGo.GetComponent<RectTransform>().sizeDelta = new Vector2(44f, 44f);
            Image iconImg = iconGo.AddComponent<Image>();
            iconImg.preserveAspect = true;

            TMP_Text keyTxt = CreateTMP("Keybind", slotGo.transform, keybind, 12f, MolimoPalette.AgedParchment, TextAlignmentOptions.Center);
            keyTxt.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, -44f);
            keyTxt.GetComponent<RectTransform>().sizeDelta = new Vector2(80f, 18f);

            MolimoQuickSlotView view = slotGo.AddComponent<MolimoQuickSlotView>();
            SerializedObject so = new SerializedObject(view);
            so.FindProperty("frameImage").objectReferenceValue = frameImg;
            so.FindProperty("iconImage").objectReferenceValue = iconImg;
            so.FindProperty("keybindText").objectReferenceValue = keyTxt;
            so.FindProperty("commonFrame").objectReferenceValue = LoadSprite("UI/Inventory/slot_common.png");
            so.FindProperty("nobleFrame").objectReferenceValue = LoadSprite("UI/Inventory/slot_noble.png");
            so.FindProperty("sacredFrame").objectReferenceValue = LoadSprite("UI/Inventory/slot_sacred.png");
            so.ApplyModifiedPropertiesWithoutUndo();
            return view;
        }

        private static GameObject BuildInventoryPrefab(GameObject modalPrefab, GameObject tooltipPrefab)
        {
            GameObject root = new GameObject("Molimo_Inventory", typeof(RectTransform));
            root.GetComponent<RectTransform>().sizeDelta = new Vector2(1040f, 580f);
            AddSlicedImage(root, LoadSprite("UI/Components/panel_ancestral_bg.png"), Color.white);
            AddVeinsLayer(root.transform, 0.075f, new Vector2(24f, 16f));

            TMP_Text title = CreateTMP("HeaderTitle", root.transform, "Mochila Real da Guardiã", 26f, MolimoPalette.RoyalIvory);
            title.GetComponent<RectTransform>().anchoredPosition = new Vector2(-280f, 244f);
            title.GetComponent<RectTransform>().sizeDelta = new Vector2(400f, 36f);

            TMP_Text capText = CreateTMP("CapacityText", root.transform, "Capacidade: 0 / 20 espaços", 15f, MolimoPalette.AgedParchment, TextAlignmentOptions.Right);
            capText.GetComponent<RectTransform>().anchoredPosition = new Vector2(310f, 244f);
            capText.GetComponent<RectTransform>().sizeDelta = new Vector2(300f, 28f);

            // Grid chamber
            GameObject chamber = CreateUIObject("SlotGridChamber", root.transform);
            chamber.GetComponent<RectTransform>().anchoredPosition = new Vector2(-190f, -30f);
            chamber.GetComponent<RectTransform>().sizeDelta = new Vector2(560f, 430f);
            AddSlicedImage(chamber, LoadSprite("UI/Components/panel_chamber_dark.png"), Color.white);
            AddVeinsLayer(chamber.transform, 0.08f, new Vector2(88f, 44f));

            GridLayoutGroup grid = chamber.AddComponent<GridLayoutGroup>();
            grid.padding = new RectOffset(28, 28, 28, 28);
            grid.cellSize = new Vector2(88f, 88f);
            grid.spacing = new Vector2(14f, 14f);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 5;

            var slotViews = new List<MolimoInventorySlotView>();
            Sprite commonSp = LoadSprite("UI/Inventory/slot_common.png");
            Sprite nobleSp = LoadSprite("UI/Inventory/slot_noble.png");
            Sprite sacredSp = LoadSprite("UI/Inventory/slot_sacred.png");
            Sprite selSp = LoadSprite("UI/Inventory/slot_selected_overlay.png");

            for (int i = 0; i < 20; i++)
            {
                GameObject slotGo = CreateUIObject($"Slot_{i}", chamber.transform);
                Image frameImg = AddSlicedImage(slotGo, commonSp, Color.white);
                Button btn = slotGo.AddComponent<Button>();

                GameObject iconGo = CreateUIObject("Icon", slotGo.transform);
                iconGo.GetComponent<RectTransform>().sizeDelta = new Vector2(52f, 52f);
                Image iconImg = iconGo.AddComponent<Image>();
                iconImg.preserveAspect = true;

                GameObject selGo = CreateUIObject("SelectionRing", slotGo.transform);
                selGo.GetComponent<RectTransform>().sizeDelta = new Vector2(88f, 88f);
                Image selImg = AddSlicedImage(selGo, selSp, Color.white);
                selImg.enabled = false;

                TMP_Text qtyTxt = CreateTMP("Quantity", slotGo.transform, "1", 14f, MolimoPalette.RoyalIvory, TextAlignmentOptions.Right);
                qtyTxt.GetComponent<RectTransform>().anchoredPosition = new Vector2(-6f, -28f);
                qtyTxt.GetComponent<RectTransform>().sizeDelta = new Vector2(68f, 20f);

                MolimoInventorySlotView view = slotGo.AddComponent<MolimoInventorySlotView>();
                SerializedObject slotSo = new SerializedObject(view);
                slotSo.FindProperty("button").objectReferenceValue = btn;
                slotSo.FindProperty("frameImage").objectReferenceValue = frameImg;
                slotSo.FindProperty("iconImage").objectReferenceValue = iconImg;
                slotSo.FindProperty("selectionRing").objectReferenceValue = selImg;
                slotSo.FindProperty("quantityText").objectReferenceValue = qtyTxt;
                slotSo.ApplyModifiedPropertiesWithoutUndo();
                view.ConfigureSlotSprites(commonSp, nobleSp, sacredSp);

                slotViews.Add(view);
            }

            // Inspector panel
            GameObject inspectorGo = CreateUIObject("ItemInspector", root.transform);
            inspectorGo.GetComponent<RectTransform>().anchoredPosition = new Vector2(290f, -30f);
            inspectorGo.GetComponent<RectTransform>().sizeDelta = new Vector2(380f, 430f);
            AddSlicedImage(inspectorGo, LoadSprite("UI/Components/panel_inspector_inset.png"), Color.white);
            AddVeinsLayer(inspectorGo.transform, 0.055f, new Vector2(180f, 70f));

            GameObject pedGo = CreateUIObject("Pedestal", inspectorGo.transform);
            pedGo.GetComponent<RectTransform>().anchoredPosition = new Vector2(-120f, 145f);
            pedGo.GetComponent<RectTransform>().sizeDelta = new Vector2(88f, 88f);
            AddSlicedImage(pedGo, nobleSp, Color.white);
            GameObject pedIconGo = CreateUIObject("Icon", pedGo.transform);
            pedIconGo.GetComponent<RectTransform>().sizeDelta = new Vector2(60f, 60f);
            Image pedIcon = pedIconGo.AddComponent<Image>();
            pedIcon.preserveAspect = true;

            TMP_Text iName = CreateTMP("ItemName", inspectorGo.transform, "Lâmina da Aurora", 22f, MolimoPalette.RoyalIvory);
            iName.GetComponent<RectTransform>().anchoredPosition = new Vector2(46f, 165f);
            iName.GetComponent<RectTransform>().sizeDelta = new Vector2(230f, 32f);

            TMP_Text iMeta = CreateTMP("ItemMeta", inspectorGo.transform, "Armas · Sagrado", 14f, MolimoPalette.ChampagneGold);
            iMeta.GetComponent<RectTransform>().anchoredPosition = new Vector2(46f, 136f);
            iMeta.GetComponent<RectTransform>().sizeDelta = new Vector2(230f, 22f);

            TMP_Text iDesc = CreateTMP("ItemDescription", inspectorGo.transform, "Descrição do item.", 15f, MolimoPalette.AgedParchment);
            iDesc.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, 35f);
            iDesc.GetComponent<RectTransform>().sizeDelta = new Vector2(332f, 110f);

            Button primaryBtn = CreatePixelButton("PrimaryBtn", inspectorGo.transform, "Equipar", LoadSprite("UI/Components/btn_primary_normal.png"), MolimoPalette.ObsidianVoid, new Vector2(130f, 42f));
            primaryBtn.GetComponent<RectTransform>().anchoredPosition = new Vector2(-100f, -155f);

            Button discardBtn = CreatePixelButton("DiscardBtn", inspectorGo.transform, "Descartar", LoadSprite("UI/Components/btn_danger_normal.png"), MolimoPalette.RoyalIvory, new Vector2(130f, 42f));
            discardBtn.GetComponent<RectTransform>().anchoredPosition = new Vector2(60f, -155f);

            MolimoItemInspectorView inspector = inspectorGo.AddComponent<MolimoItemInspectorView>();
            SerializedObject inspSo = new SerializedObject(inspector);
            inspSo.FindProperty("itemIconImage").objectReferenceValue = pedIcon;
            inspSo.FindProperty("itemNameText").objectReferenceValue = iName;
            inspSo.FindProperty("metaLineText").objectReferenceValue = iMeta;
            inspSo.FindProperty("descriptionText").objectReferenceValue = iDesc;
            inspSo.FindProperty("primaryActionButton").objectReferenceValue = primaryBtn;
            inspSo.FindProperty("primaryActionLabel").objectReferenceValue = primaryBtn.GetComponentInChildren<TMP_Text>();
            inspSo.FindProperty("discardActionButton").objectReferenceValue = discardBtn;
            inspSo.ApplyModifiedPropertiesWithoutUndo();

            MolimoInventoryController inv = root.AddComponent<MolimoInventoryController>();
            SerializedObject invSo = new SerializedObject(inv);
            SerializedProperty slotsProp = invSo.FindProperty("slotViews");
            slotsProp.arraySize = slotViews.Count;
            for (int i = 0; i < slotViews.Count; i++)
            {
                slotsProp.GetArrayElementAtIndex(i).objectReferenceValue = slotViews[i];
            }
            invSo.FindProperty("capacityText").objectReferenceValue = capText;
            invSo.FindProperty("inspectorView").objectReferenceValue = inspector;
            invSo.ApplyModifiedPropertiesWithoutUndo();

            string path = $"{RootPath}/Prefabs/Inventory/Molimo_Inventory.prefab";
            GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, path);
            UnityEngine.Object.DestroyImmediate(root);
            return saved;
        }

        private static GameObject BuildEquipmentPrefab()
        {
            GameObject root = new GameObject("Molimo_Equipment", typeof(RectTransform));
            root.GetComponent<RectTransform>().sizeDelta = new Vector2(1040f, 580f);
            AddSlicedImage(root, LoadSprite("UI/Components/panel_ancestral_bg.png"), Color.white);
            AddVeinsLayer(root.transform, 0.075f, new Vector2(52f, 30f));

            TMP_Text title = CreateTMP("HeaderTitle", root.transform, "Arsenal Real & Relíquias", 26f, MolimoPalette.RoyalIvory);
            title.GetComponent<RectTransform>().anchoredPosition = new Vector2(-260f, 244f);
            title.GetComponent<RectTransform>().sizeDelta = new Vector2(440f, 36f);

            GameObject diagramChamber = CreateUIObject("DiagramChamber", root.transform);
            diagramChamber.GetComponent<RectTransform>().anchoredPosition = new Vector2(-170f, -15f);
            diagramChamber.GetComponent<RectTransform>().sizeDelta = new Vector2(620f, 450f);
            AddSlicedImage(diagramChamber, LoadSprite("UI/Components/panel_chamber_dark.png"), Color.white);
            AddVeinsLayer(diagramChamber.transform, 0.095f, new Vector2(110f, 20f));

            GameObject silhouette = CreateUIObject("GuardianDiagram", diagramChamber.transform);
            silhouette.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, 28f);
            silhouette.GetComponent<RectTransform>().sizeDelta = new Vector2(160f, 220f);
            Image diagImg = silhouette.AddComponent<Image>();
            diagImg.sprite = LoadSprite("UI/Equipment/equip_guardian_diagram.png");
            diagImg.preserveAspect = true;

            EquipmentSlotType[] leftTypes = { EquipmentSlotType.Diadema, EquipmentSlotType.Peitoral, EquipmentSlotType.Manto, EquipmentSlotType.Grevas };
            EquipmentSlotType[] rightTypes = { EquipmentSlotType.ArmaPrincipal, EquipmentSlotType.EscudoAncestral, EquipmentSlotType.Amuleto, EquipmentSlotType.Anel };

            var slotViews = new List<MolimoEquipmentSlotView>();
            Sprite commonSp = LoadSprite("UI/Inventory/slot_common.png");
            Sprite nobleSp = LoadSprite("UI/Inventory/slot_noble.png");
            Sprite sacredSp = LoadSprite("UI/Inventory/slot_sacred.png");

            for (int i = 0; i < 4; i++)
            {
                slotViews.Add(CreateEquipSlot(diagramChamber.transform, leftTypes[i], new Vector2(-215f, 130f - i * 82f), commonSp, nobleSp, sacredSp));
                slotViews.Add(CreateEquipSlot(diagramChamber.transform, rightTypes[i], new Vector2(215f, 130f - i * 82f), commonSp, nobleSp, sacredSp));
            }

            TMP_Text atkTxt = CreateTMP("AttackStat", diagramChamber.transform, "48", 20f, MolimoPalette.RoyalIvory, TextAlignmentOptions.Center);
            atkTxt.GetComponent<RectTransform>().anchoredPosition = new Vector2(-210f, -180f);
            TMP_Text defTxt = CreateTMP("DefenseStat", diagramChamber.transform, "112", 20f, MolimoPalette.RoyalIvory, TextAlignmentOptions.Center);
            defTxt.GetComponent<RectTransform>().anchoredPosition = new Vector2(-70f, -180f);
            TMP_Text resTxt = CreateTMP("ResonanceStat", diagramChamber.transform, "40", 20f, MolimoPalette.RoyalIvory, TextAlignmentOptions.Center);
            resTxt.GetComponent<RectTransform>().anchoredPosition = new Vector2(70f, -180f);
            TMP_Text agiTxt = CreateTMP("AgilityStat", diagramChamber.transform, "118%", 20f, MolimoPalette.RoyalIvory, TextAlignmentOptions.Center);
            agiTxt.GetComponent<RectTransform>().anchoredPosition = new Vector2(210f, -180f);

            // Right Inspector
            GameObject inspector = CreateUIObject("SlotInspector", root.transform);
            inspector.GetComponent<RectTransform>().anchoredPosition = new Vector2(315f, -15f);
            inspector.GetComponent<RectTransform>().sizeDelta = new Vector2(320f, 450f);
            AddSlicedImage(inspector, LoadSprite("UI/Components/panel_inspector_inset.png"), Color.white);
            AddVeinsLayer(inspector.transform, 0.055f, new Vector2(20f, 120f));

            TMP_Text slotTitle = CreateTMP("SelectedSlotTitle", inspector.transform, "Arma Principal", 22f, MolimoPalette.ChampagneGold);
            slotTitle.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, 180f);
            slotTitle.GetComponent<RectTransform>().sizeDelta = new Vector2(280f, 32f);

            TMP_Text itemName = CreateTMP("SelectedItemName", inspector.transform, "Lâmina da Aurora", 19f, MolimoPalette.RoyalIvory);
            itemName.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, 130f);
            itemName.GetComponent<RectTransform>().sizeDelta = new Vector2(280f, 28f);

            TMP_Text itemDesc = CreateTMP("SelectedItemDesc", inspector.transform, "Descrição.", 15f, MolimoPalette.AgedParchment);
            itemDesc.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, 30f);
            itemDesc.GetComponent<RectTransform>().sizeDelta = new Vector2(280f, 120f);

            MolimoEquipmentController ctrl = root.AddComponent<MolimoEquipmentController>();
            SerializedObject so = new SerializedObject(ctrl);
            SerializedProperty slotsProp = so.FindProperty("slotViews");
            slotsProp.arraySize = slotViews.Count;
            for (int i = 0; i < slotViews.Count; i++)
            {
                slotsProp.GetArrayElementAtIndex(i).objectReferenceValue = slotViews[i];
            }
            so.FindProperty("attackValueText").objectReferenceValue = atkTxt;
            so.FindProperty("defenseValueText").objectReferenceValue = defTxt;
            so.FindProperty("resonanceValueText").objectReferenceValue = resTxt;
            so.FindProperty("agilityValueText").objectReferenceValue = agiTxt;
            so.FindProperty("selectedSlotTitleText").objectReferenceValue = slotTitle;
            so.FindProperty("selectedItemNameText").objectReferenceValue = itemName;
            so.FindProperty("selectedItemDescriptionText").objectReferenceValue = itemDesc;
            so.ApplyModifiedPropertiesWithoutUndo();

            string path = $"{RootPath}/Prefabs/Equipment/Molimo_Equipment.prefab";
            GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, path);
            UnityEngine.Object.DestroyImmediate(root);
            return saved;
        }

        private static MolimoEquipmentSlotView CreateEquipSlot(
            Transform parent,
            EquipmentSlotType type,
            Vector2 pos,
            Sprite common,
            Sprite noble,
            Sprite sacred)
        {
            GameObject go = CreateUIObject($"EquipSlot_{type}", parent);
            go.GetComponent<RectTransform>().anchoredPosition = pos;
            go.GetComponent<RectTransform>().sizeDelta = new Vector2(68f, 68f);
            Image frameImg = AddSlicedImage(go, common, Color.white);
            Button btn = go.AddComponent<Button>();

            GameObject iconGo = CreateUIObject("Icon", go.transform);
            iconGo.GetComponent<RectTransform>().sizeDelta = new Vector2(44f, 44f);
            Image iconImg = iconGo.AddComponent<Image>();
            iconImg.preserveAspect = true;

            MolimoEquipmentSlotView view = go.AddComponent<MolimoEquipmentSlotView>();
            SerializedObject so = new SerializedObject(view);
            so.FindProperty("button").objectReferenceValue = btn;
            so.FindProperty("frameImage").objectReferenceValue = frameImg;
            so.FindProperty("iconImage").objectReferenceValue = iconImg;
            so.ApplyModifiedPropertiesWithoutUndo();
            view.Configure(type, common, noble, sacred);
            return view;
        }

        private static GameObject BuildShopPrefab(GameObject modalPrefab)
        {
            GameObject root = new GameObject("Molimo_Shop", typeof(RectTransform));
            root.GetComponent<RectTransform>().sizeDelta = new Vector2(1040f, 580f);
            AddSlicedImage(root, LoadSprite("UI/Components/panel_ancestral_bg.png"), Color.white);
            AddVeinsLayer(root.transform, 0.075f, new Vector2(70f, 50f));

            TMP_Text title = CreateTMP("ShopTitle", root.transform, "Relicário do Nômade", 26f, MolimoPalette.RoyalIvory);
            title.GetComponent<RectTransform>().anchoredPosition = new Vector2(-280f, 244f);
            title.GetComponent<RectTransform>().sizeDelta = new Vector2(400f, 36f);

            Button buyBtn = CreatePixelButton("BuyTab", root.transform, "Comprar", LoadSprite("UI/Components/tab_active.png"), MolimoPalette.ObsidianVoid, new Vector2(120f, 38f));
            buyBtn.GetComponent<RectTransform>().anchoredPosition = new Vector2(120f, 244f);

            Button sellBtn = CreatePixelButton("SellTab", root.transform, "Vender", LoadSprite("UI/Components/tab_inactive.png"), MolimoPalette.AgedParchment, new Vector2(120f, 38f));
            sellBtn.GetComponent<RectTransform>().anchoredPosition = new Vector2(248f, 244f);

            TMP_Text balTxt = CreateTMP("BalanceText", root.transform, "1.450", 20f, MolimoPalette.ChampagneGold, TextAlignmentOptions.Right);
            balTxt.GetComponent<RectTransform>().anchoredPosition = new Vector2(400f, 244f);
            balTxt.GetComponent<RectTransform>().sizeDelta = new Vector2(140f, 32f);

            // List chamber
            GameObject listPanel = CreateUIObject("ProductList", root.transform);
            listPanel.GetComponent<RectTransform>().anchoredPosition = new Vector2(-190f, -30f);
            listPanel.GetComponent<RectTransform>().sizeDelta = new Vector2(560f, 430f);
            AddSlicedImage(listPanel, LoadSprite("UI/Components/panel_chamber_dark.png"), Color.white);
            AddVeinsLayer(listPanel.transform, 0.065f, new Vector2(140f, 12f));

            VerticalLayoutGroup vlg = listPanel.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(14, 14, 14, 14);
            vlg.spacing = 8f;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            // Row template
            GameObject rowTpl = CreateUIObject("ShopRowTemplate", listPanel.transform);
            rowTpl.GetComponent<RectTransform>().sizeDelta = new Vector2(520f, 62f);
            Image rowBg = AddSlicedImage(rowTpl, LoadSprite("UI/Shop/shop_row_normal.png"), Color.white);
            Button rowBtn = rowTpl.AddComponent<Button>();

            TMP_Text rName = CreateTMP("ItemName", rowTpl.transform, "Produto", 17f, MolimoPalette.RoyalIvory);
            rName.GetComponent<RectTransform>().anchoredPosition = new Vector2(-40f, 10f);
            rName.GetComponent<RectTransform>().sizeDelta = new Vector2(300f, 24f);

            TMP_Text rMeta = CreateTMP("ItemMeta", rowTpl.transform, "Categoria · Estoque: 1", 13f, MolimoPalette.SandDust);
            rMeta.GetComponent<RectTransform>().anchoredPosition = new Vector2(-40f, -12f);
            rMeta.GetComponent<RectTransform>().sizeDelta = new Vector2(300f, 20f);

            TMP_Text rPrice = CreateTMP("Price", rowTpl.transform, "420", 18f, MolimoPalette.ChampagneGold, TextAlignmentOptions.Right);
            rPrice.GetComponent<RectTransform>().anchoredPosition = new Vector2(190f, 0f);
            rPrice.GetComponent<RectTransform>().sizeDelta = new Vector2(100f, 28f);

            MolimoShopRowView rowView = rowTpl.AddComponent<MolimoShopRowView>();
            SerializedObject rowSo = new SerializedObject(rowView);
            rowSo.FindProperty("button").objectReferenceValue = rowBtn;
            rowSo.FindProperty("rowBackground").objectReferenceValue = rowBg;
            rowSo.FindProperty("itemNameText").objectReferenceValue = rName;
            rowSo.FindProperty("metadataText").objectReferenceValue = rMeta;
            rowSo.FindProperty("priceText").objectReferenceValue = rPrice;
            rowSo.ApplyModifiedPropertiesWithoutUndo();
            rowView.ConfigureSprites(
                LoadSprite("UI/Shop/shop_row_normal.png"),
                LoadSprite("UI/Shop/shop_row_selected.png"),
                LoadSprite("UI/Inventory/slot_common.png"),
                LoadSprite("UI/Inventory/slot_noble.png"),
                LoadSprite("UI/Inventory/slot_sacred.png"));
            rowTpl.SetActive(false);

            // Inspector
            GameObject inspector = CreateUIObject("TransactionInspector", root.transform);
            inspector.GetComponent<RectTransform>().anchoredPosition = new Vector2(290f, -30f);
            inspector.GetComponent<RectTransform>().sizeDelta = new Vector2(380f, 430f);
            AddSlicedImage(inspector, LoadSprite("UI/Components/panel_inspector_inset.png"), Color.white);
            AddVeinsLayer(inspector.transform, 0.055f, new Vector2(40f, 90f));

            TMP_Text sName = CreateTMP("SelectedName", inspector.transform, "Produto", 22f, MolimoPalette.RoyalIvory);
            sName.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, 155f);
            sName.GetComponent<RectTransform>().sizeDelta = new Vector2(330f, 32f);

            TMP_Text sDesc = CreateTMP("SelectedDesc", inspector.transform, "Descrição.", 15f, MolimoPalette.AgedParchment);
            sDesc.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, 45f);
            sDesc.GetComponent<RectTransform>().sizeDelta = new Vector2(330f, 120f);

            TMP_Text sPrice = CreateTMP("UnitPrice", inspector.transform, "420 Aurum", 18f, MolimoPalette.ChampagneGold);
            sPrice.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, -65f);
            sPrice.GetComponent<RectTransform>().sizeDelta = new Vector2(330f, 28f);

            Button txBtn = CreatePixelButton("TransactionBtn", inspector.transform, "Comprar", LoadSprite("UI/Components/btn_primary_normal.png"), MolimoPalette.ObsidianVoid, new Vector2(320f, 48f));
            txBtn.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, -150f);

            MolimoShopController shop = root.AddComponent<MolimoShopController>();
            SerializedObject shopSo = new SerializedObject(shop);
            shopSo.FindProperty("buyModeButton").objectReferenceValue = buyBtn;
            shopSo.FindProperty("sellModeButton").objectReferenceValue = sellBtn;
            shopSo.FindProperty("buyModeBg").objectReferenceValue = buyBtn.GetComponent<Image>();
            shopSo.FindProperty("sellModeBg").objectReferenceValue = sellBtn.GetComponent<Image>();
            shopSo.FindProperty("buyModeLabel").objectReferenceValue = buyBtn.GetComponentInChildren<TMP_Text>();
            shopSo.FindProperty("sellModeLabel").objectReferenceValue = sellBtn.GetComponentInChildren<TMP_Text>();
            shopSo.FindProperty("activeTabSprite").objectReferenceValue = LoadSprite("UI/Components/tab_active.png");
            shopSo.FindProperty("inactiveTabSprite").objectReferenceValue = LoadSprite("UI/Components/tab_inactive.png");
            shopSo.FindProperty("balanceText").objectReferenceValue = balTxt;
            shopSo.FindProperty("listContainer").objectReferenceValue = listPanel.transform;
            shopSo.FindProperty("rowTemplate").objectReferenceValue = rowView;
            shopSo.FindProperty("selectedNameText").objectReferenceValue = sName;
            shopSo.FindProperty("selectedDescriptionText").objectReferenceValue = sDesc;
            shopSo.FindProperty("unitPriceValueText").objectReferenceValue = sPrice;
            shopSo.FindProperty("transactionButton").objectReferenceValue = txBtn;
            shopSo.FindProperty("transactionButtonLabel").objectReferenceValue = txBtn.GetComponentInChildren<TMP_Text>();
            shopSo.ApplyModifiedPropertiesWithoutUndo();

            string path = $"{RootPath}/Prefabs/Shop/Molimo_Shop.prefab";
            GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, path);
            UnityEngine.Object.DestroyImmediate(root);
            return saved;
        }

        private static void BuildDemoScene(
            MolimoDemoDatabaseSO db,
            GameObject hudPrefab,
            GameObject invPrefab,
            GameObject equipPrefab,
            GameObject shopPrefab,
            GameObject modalPrefab,
            GameObject tooltipPrefab)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

            // EventSystem
            GameObject eventSys = new GameObject("EventSystem");
            eventSys.AddComponent<EventSystem>();
            Type inputSysType = Type.GetType("UnityEngine.InputSystem.UI.InputSystemUIInputModule, Unity.InputSystem");
            if (inputSysType != null)
            {
                eventSys.AddComponent(inputSysType);
            }
            else
            {
                eventSys.AddComponent<StandaloneInputModule>();
            }

            // Root Canvas (1920x1080, Reference PPU = 64 for 4x crisp pixel scale on 16 PPU sprites)
            GameObject canvasGo = new GameObject("Molimo_UI_Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            Canvas canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.referencePixelsPerUnit = 64f;

            CanvasScaler scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            scaler.referencePixelsPerUnit = 64f;

            // Backdrop ruins scene
            GameObject bgGo = CreateUIObject("DemoRuinsBackdrop", canvasGo.transform);
            RectTransform bgRt = bgGo.GetComponent<RectTransform>();
            bgRt.anchorMin = Vector2.zero;
            bgRt.anchorMax = Vector2.one;
            bgRt.offsetMin = Vector2.zero;
            bgRt.offsetMax = Vector2.zero;
            Image bgImg = bgGo.AddComponent<Image>();
            bgImg.sprite = LoadSprite("UI/HUD/hud_ruins_backdrop.png");
            bgImg.color = new Color(0.85f, 0.85f, 0.85f, 1f);

            // Instantiate Prefabs
            GameObject hud = (GameObject)PrefabUtility.InstantiatePrefab(hudPrefab, canvasGo.transform);
            GameObject inv = (GameObject)PrefabUtility.InstantiatePrefab(invPrefab, canvasGo.transform);
            GameObject equip = (GameObject)PrefabUtility.InstantiatePrefab(equipPrefab, canvasGo.transform);
            GameObject shop = (GameObject)PrefabUtility.InstantiatePrefab(shopPrefab, canvasGo.transform);
            GameObject modal = (GameObject)PrefabUtility.InstantiatePrefab(modalPrefab, canvasGo.transform);
            GameObject tooltip = (GameObject)PrefabUtility.InstantiatePrefab(tooltipPrefab, canvasGo.transform);

            inv.SetActive(false);
            equip.SetActive(false);
            shop.SetActive(false);

            // Wire Manager
            MolimoUIManager mgr = canvasGo.AddComponent<MolimoUIManager>();
            SerializedObject mgrSo = new SerializedObject(mgr);
            mgrSo.FindProperty("demoDatabase").objectReferenceValue = db;
            mgrSo.FindProperty("hudController").objectReferenceValue = hud.GetComponent<MolimoHudController>();
            mgrSo.FindProperty("inventoryController").objectReferenceValue = inv.GetComponent<MolimoInventoryController>();
            mgrSo.FindProperty("equipmentController").objectReferenceValue = equip.GetComponent<MolimoEquipmentController>();
            mgrSo.FindProperty("shopController").objectReferenceValue = shop.GetComponent<MolimoShopController>();
            mgrSo.FindProperty("hudRoot").objectReferenceValue = hud;
            mgrSo.FindProperty("inventoryRoot").objectReferenceValue = inv;
            mgrSo.FindProperty("equipmentRoot").objectReferenceValue = equip;
            mgrSo.FindProperty("shopRoot").objectReferenceValue = shop;
            mgrSo.ApplyModifiedPropertiesWithoutUndo();

            // Cross-wire modals & controllers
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

            // Top Demo Control Strip
            BuildDemoToolbar(canvasGo.transform, mgr, hud.GetComponent<MolimoHudController>());

            string scenePath = $"{RootPath}/Scenes/UI_Demo/Molimo_UI_Demo.unity";
            EditorSceneManager.SaveScene(scene, scenePath);
        }

        private static void BuildDemoToolbar(Transform canvasParent, MolimoUIManager mgr, MolimoHudController hud)
        {
            GameObject bar = CreateUIObject("DemoToolbar", canvasParent);
            RectTransform rt = bar.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 1f);
            rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2(0f, -16f);
            rt.sizeDelta = new Vector2(1060f, 52f);
            AddSlicedImage(bar, LoadSprite("UI/Components/panel_simple_bg.png"), Color.white);

            HorizontalLayoutGroup hlg = bar.AddComponent<HorizontalLayoutGroup>();
            hlg.padding = new RectOffset(8, 8, 6, 6);
            hlg.spacing = 6f;
            hlg.childAlignment = TextAnchor.MiddleCenter;

            Sprite btnSprite = LoadSprite("UI/Components/btn_secondary_normal.png");
            Button bHud = CreatePixelButton("BtnHUD", bar.transform, "HUD", btnSprite, MolimoPalette.RoyalIvory, new Vector2(68f, 34f));
            Button bInv = CreatePixelButton("BtnInv", bar.transform, "Mochila", btnSprite, MolimoPalette.RoyalIvory, new Vector2(82f, 34f));
            Button bEq = CreatePixelButton("BtnEquip", bar.transform, "Equip.", btnSprite, MolimoPalette.RoyalIvory, new Vector2(76f, 34f));
            Button bShop = CreatePixelButton("BtnShop", bar.transform, "Loja", btnSprite, MolimoPalette.RoyalIvory, new Vector2(66f, 34f));
            Button bVeins = CreatePixelButton("BtnVeins", bar.transform, "Veias", btnSprite, MolimoPalette.ChampagneGold, new Vector2(68f, 34f));
            Button bExp = CreatePixelButton("BtnExp", bar.transform, "Expl.", btnSprite, MolimoPalette.AgedParchment, new Vector2(68f, 34f));
            Button bComb = CreatePixelButton("BtnComb", bar.transform, "Combate", btnSprite, MolimoPalette.AgedParchment, new Vector2(82f, 34f));
            Button bCrit = CreatePixelButton("BtnCrit", bar.transform, "Crítica", btnSprite, MolimoPalette.CriticalAlert, new Vector2(74f, 34f));
            Button bSpec = CreatePixelButton("BtnSpecReady", bar.transform, "Esp. Pronta", btnSprite, MolimoPalette.ChampagneGold, new Vector2(96f, 34f));
            Button bLowStam = CreatePixelButton("BtnLowStam", bar.transform, "Stam. Baixa", btnSprite, MolimoPalette.OliveMoss, new Vector2(96f, 34f));
            Button bKill = CreatePixelButton("BtnEnemyDefeat", bar.transform, "+1 Inimigo", btnSprite, MolimoPalette.RoyalIvory, new Vector2(92f, 34f));
            Button bUseSpec = CreatePixelButton("BtnUseSpecial", bar.transform, "Usar Esp.", btnSprite, MolimoPalette.ChampagneGold, new Vector2(88f, 34f));

            MolimoDemoControls controls = bar.AddComponent<MolimoDemoControls>();
            SerializedObject so = new SerializedObject(controls);
            so.FindProperty("uiManager").objectReferenceValue = mgr;
            so.FindProperty("hudController").objectReferenceValue = hud;
            so.FindProperty("showHudButton").objectReferenceValue = bHud;
            so.FindProperty("toggleInventoryButton").objectReferenceValue = bInv;
            so.FindProperty("toggleEquipmentButton").objectReferenceValue = bEq;
            so.FindProperty("toggleShopButton").objectReferenceValue = bShop;
            so.FindProperty("toggleVeinsButton").objectReferenceValue = bVeins;
            so.FindProperty("explorationStateButton").objectReferenceValue = bExp;
            so.FindProperty("combatStateButton").objectReferenceValue = bComb;
            so.FindProperty("criticalStateButton").objectReferenceValue = bCrit;
            so.FindProperty("specialReadyStateButton").objectReferenceValue = bSpec;
            so.FindProperty("lowStaminaStateButton").objectReferenceValue = bLowStam;
            so.FindProperty("registerEnemyDefeatButton").objectReferenceValue = bKill;
            so.FindProperty("useSpecialSkillButton").objectReferenceValue = bUseSpec;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
#endif
