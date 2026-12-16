#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace MolimoByLulucaGameDev.Editor
{
    /// <summary>
    /// Construtor oficial dos módulos base de MOLIMO para Unity 6.5 (Assets/MOLIMO/UI).
    /// Gera Prefabs modulares fiéis ao Google AI Studio Preview, valida definições Pixel Art
    /// e garante referências consistentes com o MolimoDemoDatabaseSO.
    /// </summary>
    public static class MolimoPackageBuilder
    {
        public const string RootPath = "Assets/MOLIMO/UI";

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

                bool isBackdrop = path.EndsWith("hud_ruins_backdrop.png", StringComparison.OrdinalIgnoreCase)
                               || path.EndsWith("desolate_solar_ruins_bg.png", StringComparison.OrdinalIgnoreCase);
                bool isVeins = path.EndsWith("veins_kingdom_tile.png", StringComparison.OrdinalIgnoreCase);
                bool isTiledMapBg = path.EndsWith("map_canvas_placeholder_bg.png", StringComparison.OrdinalIgnoreCase);

                importer.textureType = isVeins ? TextureImporterType.Default : TextureImporterType.Sprite;
                importer.filterMode = FilterMode.Point;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.mipmapEnabled = false;
                importer.alphaIsTransparency = true;
                importer.wrapMode = (isVeins || isTiledMapBg) ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;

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

        [MenuItem("Molimo/2. Construir Prefabs Base (HUD, Inv, Equip, Shop)")]
        public static void BuildCoreModulePrefabs()
        {
            EnsureDirectories();
            MolimoDemoDatabaseSO demoDb = LoadOrCreateDemoDatabase();

            GameObject modalPrefab = BuildConfirmationModalPrefab();
            GameObject tooltipPrefab = BuildTooltipPrefab();

            BuildHudPrefab(demoDb);
            BuildInventoryPrefab(modalPrefab, tooltipPrefab);
            BuildEquipmentPrefab();
            BuildShopPrefab(modalPrefab);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[Molimo] Prefabs base (Common, HUD, Inventory, Equipment, Shop) gerados em Assets/MOLIMO/UI/Prefabs/.");
        }

        public static MolimoDemoDatabaseSO LoadOrCreateDemoDatabase()
        {
            string dbPath = $"{RootPath}/ScriptableObjects/MolimoDemoDatabase.asset";
            MolimoDemoDatabaseSO db = AssetDatabase.LoadAssetAtPath<MolimoDemoDatabaseSO>(dbPath);
            if (db != null && db.InitialInventory.Count > 0)
            {
                return db;
            }

            if (db == null)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(dbPath) ?? "Assets");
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

        private static void EnsureDirectories()
        {
            string[] folders =
            {
                $"{RootPath}/Prefabs/HUD",
                $"{RootPath}/Prefabs/Inventory",
                $"{RootPath}/Prefabs/Equipment",
                $"{RootPath}/Prefabs/Shop",
                $"{RootPath}/Prefabs/Common",
                $"{RootPath}/ScriptableObjects/Items"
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

        private static Sprite LoadSprite(string relativeArtPath)
        {
            return AssetDatabase.LoadAssetAtPath<Sprite>($"{RootPath}/Art/{relativeArtPath}");
        }

        private static Texture2D LoadTexture(string relativeArtPath)
        {
            return AssetDatabase.LoadAssetAtPath<Texture2D>($"{RootPath}/Art/{relativeArtPath}");
        }

        private static Material LoadCrispMaterial()
        {
            return AssetDatabase.LoadAssetAtPath<Material>($"{RootPath}/Materials/UI_PixelArt_Crisp.mat");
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
            img.material = LoadCrispMaterial();
            return img;
        }

        private static void AddCornerOrnaments(Transform parent, float inset = 4f, float size = 12f)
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
                GameObject go = CreateUIObject(c.name, parent);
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

        private static void AddVeinsLayer(Transform panelParent, float opacity = 0.08f, Vector2 offset = default)
        {
            GameObject veinsGo = CreateUIObject("VeinsOfTheKingdom", panelParent);
            RectTransform rt = veinsGo.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(6f, 6f);
            rt.offsetMax = new Vector2(-6f, -6f);

            VeinsPatternController veins = veinsGo.AddComponent<VeinsPatternController>();
            veins.SetTexture(LoadTexture("Veins/veins_kingdom_tile.png"));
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

            Image bgImg = AddSlicedImage(btnGo, normalSprite, Color.white);
            bgImg.raycastTarget = true;
            Button btn = btnGo.AddComponent<Button>();
            btnGo.AddComponent<UIAudioButtonBinder>();

            TMP_Text txt = CreateTMP("Label", btnGo.transform, label, 18f, labelColor, TextAlignmentOptions.Center);
            RectTransform txtRt = txt.GetComponent<RectTransform>();
            txtRt.anchorMin = Vector2.zero;
            txtRt.anchorMax = Vector2.one;
            txtRt.offsetMin = Vector2.zero;
            txtRt.offsetMax = Vector2.zero;

            PixelButtonVisuals visuals = btnGo.AddComponent<PixelButtonVisuals>();
            visuals.ConfigureBackgroundTint(
                true,
                Color.white,
                new Color(1.08f, 1.04f, 0.96f, 1f),
                new Color(1.12f, 1.06f, 0.96f, 1f),
                new Color(0.84f, 0.76f, 0.62f, 1f),
                new Color(0.48f, 0.45f, 0.42f, 0.55f),
                bgImg);
            SerializedObject vSo = new SerializedObject(visuals);
            vSo.FindProperty("contentTarget").objectReferenceValue = txtRt;
            vSo.FindProperty("labelText").objectReferenceValue = txt;
            vSo.ApplyModifiedPropertiesWithoutUndo();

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
            dim.color = new Color(0.039f, 0.031f, 0.027f, 0.85f);

            GameObject window = CreateUIObject("Window", root.transform);
            RectTransform winRt = window.GetComponent<RectTransform>();
            winRt.sizeDelta = new Vector2(560f, 300f);
            AddSlicedImage(window, LoadSprite("Panels/window_confirm_bg.png"), Color.white);
            AddVeinsLayer(window.transform, 0.085f, new Vector2(25f, 35f));
            AddCornerOrnaments(window.transform, 8f, 14f);

            TMP_Text title = CreateTMP("Title", window.transform, "Confirmar Operação", 26f, MolimoPalette.ChampagneGold);
            title.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, 100f);
            title.GetComponent<RectTransform>().sizeDelta = new Vector2(480f, 40f);

            GameObject iconSlot = CreateUIObject("IconSlot", window.transform);
            iconSlot.GetComponent<RectTransform>().anchoredPosition = new Vector2(-190f, 10f);
            iconSlot.GetComponent<RectTransform>().sizeDelta = new Vector2(72f, 72f);
            Image iconSlotImg = AddSlicedImage(iconSlot, LoadSprite("Borders/slot_noble.png"), Color.white);
            iconSlotImg.raycastTarget = false;

            GameObject iconGo = CreateUIObject("Icon", iconSlot.transform);
            iconGo.GetComponent<RectTransform>().sizeDelta = new Vector2(48f, 48f);
            Image iconImg = iconGo.AddComponent<Image>();
            iconImg.preserveAspect = true;
            iconImg.raycastTarget = false;

            TMP_Text msg = CreateTMP("Message", window.transform, "Deseja confirmar esta ação?", 18f, MolimoPalette.AgedParchment);
            msg.GetComponent<RectTransform>().anchoredPosition = new Vector2(45f, 10f);
            msg.GetComponent<RectTransform>().sizeDelta = new Vector2(360f, 84f);

            Button cancelBtn = CreatePixelButton(
                "CancelButton",
                window.transform,
                "Cancelar",
                LoadSprite("Buttons/btn_secondary_normal.png"),
                MolimoPalette.RoyalIvory,
                new Vector2(140f, 46f));
            cancelBtn.GetComponent<RectTransform>().anchoredPosition = new Vector2(40f, -95f);

            Button confirmBtn = CreatePixelButton(
                "ConfirmButton",
                window.transform,
                "Confirmar",
                LoadSprite("Buttons/btn_primary_normal.png"),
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
            so.FindProperty("cancelButtonLabel").objectReferenceValue = cancelBtn.GetComponentInChildren<TMP_Text>();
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

            AddSlicedImage(root, LoadSprite("Panels/tooltip_bg.png"), Color.white);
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

            // 1. TOP-LEFT: StatusPanel (Kim Portrait + Health + Stamina + Special Skill Charge)
            GameObject statusPanel = CreateUIObject("StatusPanel", root.transform);
            RectTransform spRt = statusPanel.GetComponent<RectTransform>();
            spRt.anchorMin = new Vector2(0f, 1f);
            spRt.anchorMax = new Vector2(0f, 1f);
            spRt.pivot = new Vector2(0f, 1f);
            spRt.anchoredPosition = new Vector2(32f, -32f);
            spRt.sizeDelta = new Vector2(490f, 184f);
            AddSlicedImage(statusPanel, LoadSprite("Panels/panel_royal_bg.png"), Color.white);
            AddVeinsLayer(statusPanel.transform, 0.085f, new Vector2(12f, 8f));
            AddCornerOrnaments(statusPanel.transform, 6f, 12f);

            GameObject portraitFrame = CreateUIObject("KimPortraitFrame", statusPanel.transform);
            portraitFrame.GetComponent<RectTransform>().anchoredPosition = new Vector2(-172f, 20f);
            portraitFrame.GetComponent<RectTransform>().sizeDelta = new Vector2(104f, 104f);
            Image portraitFrameImg = AddSlicedImage(portraitFrame, LoadSprite("Borders/hud_kim_portrait_frame.png"), Color.white);
            AddCornerOrnaments(portraitFrame.transform, 2f, 10f);

            GameObject critOverlay = CreateUIObject("CriticalFrameOverlay", portraitFrame.transform);
            critOverlay.GetComponent<RectTransform>().sizeDelta = new Vector2(108f, 108f);
            Image critImg = AddSlicedImage(critOverlay, LoadSprite("Borders/slot_selected_overlay.png"), MolimoPalette.CriticalAlert);
            critImg.raycastTarget = false;
            critOverlay.SetActive(false);

            GameObject portraitGo = CreateUIObject("KimPortraitDemo", portraitFrame.transform);
            portraitGo.GetComponent<RectTransform>().sizeDelta = new Vector2(88f, 88f);
            Image portraitImg = portraitGo.AddComponent<Image>();
            portraitImg.sprite = LoadSprite("Portraits/hud_kim_portrait_demo.png");
            portraitImg.preserveAspect = true;

            TMP_Text kimNameLbl = CreateTMP("KimNameLabel", statusPanel.transform, "KIM", 14f, MolimoPalette.RoyalIvory, TextAlignmentOptions.Center);
            kimNameLbl.GetComponent<RectTransform>().anchoredPosition = new Vector2(-172f, -44f);
            kimNameLbl.GetComponent<RectTransform>().sizeDelta = new Vector2(118f, 18f);

            TMP_Text condLabel = CreateTMP("ConditionLabel", statusPanel.transform, "EM COMBATE", 12f, MolimoPalette.ChampagneGold, TextAlignmentOptions.Center);
            condLabel.GetComponent<RectTransform>().anchoredPosition = new Vector2(-172f, -64f);
            condLabel.GetComponent<RectTransform>().sizeDelta = new Vector2(128f, 18f);

            MolimoSegmentedBar hpBar = BuildSegmentedBar("HealthBar", statusPanel.transform, "VIDA", 5, ProgressBarTone.Ruby, new Vector2(56f, 52f), includeTrail: true);
            MolimoSegmentedBar stamBar = BuildSegmentedBar("StaminaBar", statusPanel.transform, "STAMINA", 5, ProgressBarTone.Olive, new Vector2(56f, 2f), includeTrail: false);
            MolimoSpecialChargeBar specialBar = BuildSpecialChargeBar(statusPanel.transform, new Vector2(56f, -50f), 5);

            // 2. TOP-RIGHT: Region Compass & Aurum
            GameObject regionPanel = CreateUIObject("RegionPanel", root.transform);
            RectTransform rpRt = regionPanel.GetComponent<RectTransform>();
            rpRt.anchorMin = new Vector2(1f, 1f);
            rpRt.anchorMax = new Vector2(1f, 1f);
            rpRt.pivot = new Vector2(1f, 1f);
            rpRt.anchoredPosition = new Vector2(-32f, -32f);
            rpRt.sizeDelta = new Vector2(316f, 76f);
            AddSlicedImage(regionPanel, LoadSprite("Panels/panel_royal_bg.png"), Color.white);
            AddVeinsLayer(regionPanel.transform, 0.08f, new Vector2(96f, 24f));

            GameObject compassSlot = CreateUIObject("CompassIconFrame", regionPanel.transform);
            compassSlot.GetComponent<RectTransform>().anchoredPosition = new Vector2(-120f, 0f);
            compassSlot.GetComponent<RectTransform>().sizeDelta = new Vector2(44f, 44f);
            AddSlicedImage(compassSlot, LoadSprite("Borders/slot_common.png"), Color.white);

            GameObject compassIconGo = CreateUIObject("CompassIcon", compassSlot.transform);
            compassIconGo.GetComponent<RectTransform>().sizeDelta = new Vector2(28f, 28f);
            Image compassIconImg = compassIconGo.AddComponent<Image>();
            compassIconImg.sprite = LoadSprite("Icons/hud_compass_icon.png");
            compassIconImg.preserveAspect = true;

            TMP_Text regionTitle = CreateTMP("RegionTitle", regionPanel.transform, "Santuário de Solis", 17f, MolimoPalette.RoyalIvory, TextAlignmentOptions.Right);
            regionTitle.GetComponent<RectTransform>().anchoredPosition = new Vector2(22f, 12f);
            regionTitle.GetComponent<RectTransform>().sizeDelta = new Vector2(226f, 24f);

            TMP_Text regionSub = CreateTMP("RegionSubtitle", regionPanel.transform, "Setor Exterior · Nível II", 13f, MolimoPalette.SandDust, TextAlignmentOptions.Right);
            regionSub.GetComponent<RectTransform>().anchoredPosition = new Vector2(22f, -12f);
            regionSub.GetComponent<RectTransform>().sizeDelta = new Vector2(226f, 20f);

            GameObject aurumPanel = CreateUIObject("AurumPanel", root.transform);
            RectTransform apRt = aurumPanel.GetComponent<RectTransform>();
            apRt.anchorMin = new Vector2(1f, 1f);
            apRt.anchorMax = new Vector2(1f, 1f);
            apRt.pivot = new Vector2(1f, 1f);
            apRt.anchoredPosition = new Vector2(-32f, -118f);
            apRt.sizeDelta = new Vector2(190f, 42f);
            AddSlicedImage(aurumPanel, LoadSprite("Panels/panel_simple_bg.png"), Color.white);
            AddVeinsLayer(aurumPanel.transform, 0.07f, new Vector2(44f, 60f));

            GameObject coinGo = CreateUIObject("AurumCoinIcon", aurumPanel.transform);
            coinGo.GetComponent<RectTransform>().anchoredPosition = new Vector2(-68f, 0f);
            coinGo.GetComponent<RectTransform>().sizeDelta = new Vector2(20f, 20f);
            Image coinImg = coinGo.AddComponent<Image>();
            coinImg.sprite = LoadSprite("Icons/icon_aurum_coin.png");
            coinImg.preserveAspect = true;

            TMP_Text aurumTxt = CreateTMP("AurumText", aurumPanel.transform, "1.450 Aurum", 16f, MolimoPalette.ChampagneGold, TextAlignmentOptions.Right);
            aurumTxt.GetComponent<RectTransform>().anchoredPosition = new Vector2(12f, 0f);
            aurumTxt.GetComponent<RectTransform>().sizeDelta = new Vector2(138f, 28f);

            // 3. BOTTOM-LEFT: Quick Loadout
            GameObject loadoutPanel = CreateUIObject("LoadoutPanel", root.transform);
            RectTransform lpRt = loadoutPanel.GetComponent<RectTransform>();
            lpRt.anchorMin = new Vector2(0f, 0f);
            lpRt.anchorMax = new Vector2(0f, 0f);
            lpRt.pivot = new Vector2(0f, 0f);
            lpRt.anchoredPosition = new Vector2(32f, 32f);
            lpRt.sizeDelta = new Vector2(440f, 114f);
            AddSlicedImage(loadoutPanel, LoadSprite("Panels/panel_royal_bg.png"), Color.white);
            AddVeinsLayer(loadoutPanel.transform, 0.085f, new Vector2(140f, 40f));
            AddCornerOrnaments(loadoutPanel.transform, 5f, 10f);

            MolimoQuickSlotView weaponSlot = BuildQuickSlot("WeaponSlot", loadoutPanel.transform, "[A] Espada", new Vector2(-156f, 8f));
            MolimoQuickSlotView shieldSlot = BuildQuickSlot("ShieldSlot", loadoutPanel.transform, "[LB] Égide", new Vector2(-74f, 8f));
            MolimoQuickSlotView elixirSlot = BuildQuickSlot("ElixirSlot", loadoutPanel.transform, "[D-Pad ↑] Seiva", new Vector2(8f, 8f));

            TMP_Text weaponName = CreateTMP("WeaponName", loadoutPanel.transform, "Lâmina da Aurora", 16f, MolimoPalette.RoyalIvory);
            weaponName.GetComponent<RectTransform>().anchoredPosition = new Vector2(132f, 14f);
            weaponName.GetComponent<RectTransform>().sizeDelta = new Vector2(158f, 24f);

            TMP_Text stanceText = CreateTMP("StanceText", loadoutPanel.transform, "Postura: Guarda Ativa", 13f, MolimoPalette.SandDust);
            stanceText.GetComponent<RectTransform>().anchoredPosition = new Vector2(132f, -10f);
            stanceText.GetComponent<RectTransform>().sizeDelta = new Vector2(158f, 22f);

            // 4. BOTTOM-CENTER: Contextual Prompt
            GameObject promptPanel = CreateUIObject("InteractionPrompt", root.transform);
            RectTransform ppRt = promptPanel.GetComponent<RectTransform>();
            ppRt.anchorMin = new Vector2(0.5f, 0f);
            ppRt.anchorMax = new Vector2(0.5f, 0f);
            ppRt.pivot = new Vector2(0.5f, 0f);
            ppRt.anchoredPosition = new Vector2(0f, 36f);
            ppRt.sizeDelta = new Vector2(390f, 44f);
            AddSlicedImage(promptPanel, LoadSprite("Panels/hud_prompt_bg.png"), Color.white);
            TMP_Text promptTxt = CreateTMP("PromptText", promptPanel.transform, "[LB] Aparar Golpe Ancestral", 15f, MolimoPalette.RoyalIvory, TextAlignmentOptions.Center);
            promptTxt.GetComponent<RectTransform>().sizeDelta = new Vector2(360f, 30f);

            // 5. BOTTOM-RIGHT: Special Skill Trigger Status ("Luz da Guardiã")
            GameObject specialStatusPanel = CreateUIObject("SpecialSkillStatusPanel", root.transform);
            RectTransform ssrRt = specialStatusPanel.GetComponent<RectTransform>();
            ssrRt.anchorMin = new Vector2(1f, 0f);
            ssrRt.anchorMax = new Vector2(1f, 0f);
            ssrRt.pivot = new Vector2(1f, 0f);
            ssrRt.anchoredPosition = new Vector2(-32f, 32f);
            ssrRt.sizeDelta = new Vector2(260f, 68f);
            AddSlicedImage(specialStatusPanel, LoadSprite("Panels/panel_simple_bg.png"), Color.white);
            AddVeinsLayer(specialStatusPanel.transform, 0.075f, new Vector2(200f, 90f));

            TMP_Text specialNameTxt = CreateTMP("SpecialSkillTitle", specialStatusPanel.transform, "Luz da Guardiã", 15f, MolimoPalette.ChampagneGold, TextAlignmentOptions.Right);
            specialNameTxt.GetComponent<RectTransform>().anchoredPosition = new Vector2(-28f, 12f);
            specialNameTxt.GetComponent<RectTransform>().sizeDelta = new Vector2(170f, 22f);

            TMP_Text specialStatusTxt = CreateTMP("SpecialReadyStatusText", specialStatusPanel.transform, "Carga: 3/5 derrotas", 13f, MolimoPalette.AgedParchment, TextAlignmentOptions.Right);
            specialStatusTxt.GetComponent<RectTransform>().anchoredPosition = new Vector2(-28f, -11f);
            specialStatusTxt.GetComponent<RectTransform>().sizeDelta = new Vector2(170f, 20f);

            GameObject specialBadgeFrameGo = CreateUIObject("SpecialBadgeFrame", specialStatusPanel.transform);
            specialBadgeFrameGo.GetComponent<RectTransform>().anchoredPosition = new Vector2(92f, 0f);
            specialBadgeFrameGo.GetComponent<RectTransform>().sizeDelta = new Vector2(48f, 48f);
            Image specialBadgeFrameImg = AddSlicedImage(specialBadgeFrameGo, LoadSprite("Borders/slot_noble.png"), MolimoPalette.DeepBronze);
            specialBadgeFrameImg.raycastTarget = false;

            GameObject specialBadgeIconGo = CreateUIObject("SpecialBadgeIcon", specialBadgeFrameGo.transform);
            specialBadgeIconGo.GetComponent<RectTransform>().sizeDelta = new Vector2(30f, 30f);
            Image specialBadgeIconImg = specialBadgeIconGo.AddComponent<Image>();
            specialBadgeIconImg.sprite = LoadSprite("Icons/hud_special_ready_crest.png");
            specialBadgeIconImg.preserveAspect = true;
            specialBadgeIconImg.raycastTarget = false;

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
            so.FindProperty("specialReadyStatusText").objectReferenceValue = specialStatusTxt;
            so.FindProperty("specialReadyBadgeFrame").objectReferenceValue = specialBadgeFrameImg;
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
            Image frameImg = AddSlicedImage(frame, LoadSprite("Borders/bar_frame.png"), Color.white);
            frameImg.raycastTarget = false;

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
                trailImg.sprite = LoadSprite("Textures/hud_health_damage_trail.png");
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
            hlg.spacing = 4f;
            hlg.childForceExpandWidth = true;
            hlg.childForceExpandHeight = true;

            var segImages = new List<Image>();
            Sprite emptySprite = LoadSprite("Textures/bar_segment_bg.png");
            for (int i = 0; i < count; i++)
            {
                GameObject segGo = CreateUIObject($"Seg_{i}", segHost.transform);
                Image segImg = AddSlicedImage(segGo, emptySprite, Color.white);
                segImg.raycastTarget = false;
                segImages.Add(segImg);
            }

            MolimoSegmentedBar bar = barRoot.AddComponent<MolimoSegmentedBar>();
            SerializedObject so = new SerializedObject(bar);
            so.FindProperty("labelText").objectReferenceValue = lbl;
            so.FindProperty("valueText").objectReferenceValue = val;
            so.FindProperty("segmentCount").intValue = count;
            so.FindProperty("segmentSpacing").floatValue = 4f;
            so.FindProperty("segmentsContainer").objectReferenceValue = segHost.transform;
            if (trailImg != null)
            {
                so.FindProperty("damageTrailImage").objectReferenceValue = trailImg;
            }
            so.ApplyModifiedPropertiesWithoutUndo();

            bar.SetSprites(
                LoadSprite("Textures/hud_health_fill_ruby.png"),
                LoadSprite("Textures/bar_fill_olive.png"),
                LoadSprite("Textures/bar_fill_amber.png"),
                LoadSprite("Textures/bar_fill_clay.png"),
                LoadSprite("Textures/bar_fill_amber.png"),
                emptySprite);
            bar.ConfigureSegments(segImages, title, tone);
            return bar;
        }

        private static MolimoSpecialChargeBar BuildSpecialChargeBar(Transform parent, Vector2 anchoredPos, int blockCount = 5)
        {
            GameObject root = CreateUIObject("SpecialChargeBar", parent);
            RectTransform rt = root.GetComponent<RectTransform>();
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = new Vector2(288f, 44f);

            GameObject crestGo = CreateUIObject("ReadyCrest", root.transform);
            crestGo.GetComponent<RectTransform>().anchoredPosition = new Vector2(-134f, 13f);
            crestGo.GetComponent<RectTransform>().sizeDelta = new Vector2(18f, 18f);
            Image crestImg = crestGo.AddComponent<Image>();
            crestImg.sprite = LoadSprite("Icons/hud_special_ready_crest.png");
            crestImg.preserveAspect = true;
            crestImg.raycastTarget = false;

            TMP_Text lbl = CreateTMP("Label", root.transform, "EM CARREGAMENTO", 12f, MolimoPalette.SandDust);
            lbl.GetComponent<RectTransform>().anchoredPosition = new Vector2(-42f, 13f);
            lbl.GetComponent<RectTransform>().sizeDelta = new Vector2(156f, 18f);

            TMP_Text cnt = CreateTMP("Counter", root.transform, $"3 / {blockCount}", 13f, MolimoPalette.ChampagneGold, TextAlignmentOptions.Right);
            cnt.GetComponent<RectTransform>().anchoredPosition = new Vector2(80f, 13f);
            cnt.GetComponent<RectTransform>().sizeDelta = new Vector2(110f, 18f);

            GameObject frame = CreateUIObject("OrnamentalFrame", root.transform);
            frame.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, -8f);
            frame.GetComponent<RectTransform>().sizeDelta = new Vector2(288f, 20f);
            Image frameImg = AddSlicedImage(frame, LoadSprite("Borders/hud_special_frame.png"), Color.white);
            frameImg.raycastTarget = false;

            GameObject segHost = CreateUIObject("Segments", frame.transform);
            RectTransform shRt = segHost.GetComponent<RectTransform>();
            shRt.anchorMin = Vector2.zero;
            shRt.anchorMax = Vector2.one;
            shRt.offsetMin = new Vector2(6f, 4f);
            shRt.offsetMax = new Vector2(-6f, -4f);

            HorizontalLayoutGroup hlg = segHost.AddComponent<HorizontalLayoutGroup>();
            hlg.padding = new RectOffset(0, 0, 0, 0);
            hlg.spacing = 4f;
            hlg.childForceExpandWidth = true;
            hlg.childForceExpandHeight = true;

            Sprite filledSprite = LoadSprite("Textures/hud_special_fill_champagne.png");
            Sprite emptySprite = LoadSprite("Textures/bar_segment_bg.png");
            var segImages = new List<Image>();
            for (int i = 0; i < blockCount; i++)
            {
                GameObject segGo = CreateUIObject($"Seg_{i}", segHost.transform);
                Image segImg = AddSlicedImage(segGo, emptySprite != null ? emptySprite : filledSprite, Color.white);
                segImg.raycastTarget = false;
                segImages.Add(segImg);
            }

            MolimoSpecialChargeBar comp = root.AddComponent<MolimoSpecialChargeBar>();
            SerializedObject so = new SerializedObject(comp);
            so.FindProperty("requiredDefeats").intValue = blockCount;
            so.FindProperty("currentDefeats").intValue = Mathf.Min(3, blockCount);
            so.FindProperty("segmentCount").intValue = blockCount;
            so.FindProperty("segmentsContainer").objectReferenceValue = segHost.transform;
            so.FindProperty("filledSegmentSprite").objectReferenceValue = filledSprite;
            so.FindProperty("emptySegmentSprite").objectReferenceValue = emptySprite;
            so.FindProperty("ornamentalFrameImage").objectReferenceValue = frameImg;
            so.FindProperty("readyCrestIcon").objectReferenceValue = crestImg;
            so.FindProperty("counterText").objectReferenceValue = cnt;
            so.FindProperty("stateLabelText").objectReferenceValue = lbl;
            so.ApplyModifiedPropertiesWithoutUndo();

            comp.ConfigureSegments(segImages, filledSprite, emptySprite);
            return comp;
        }

        private static MolimoQuickSlotView BuildQuickSlot(string name, Transform parent, string keybind, Vector2 pos)
        {
            GameObject slotGo = CreateUIObject(name, parent);
            slotGo.GetComponent<RectTransform>().anchoredPosition = pos;
            slotGo.GetComponent<RectTransform>().sizeDelta = new Vector2(68f, 68f);
            Image frameImg = AddSlicedImage(slotGo, LoadSprite("Borders/slot_sacred.png"), Color.white);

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
            so.FindProperty("commonFrame").objectReferenceValue = LoadSprite("Borders/slot_common.png");
            so.FindProperty("nobleFrame").objectReferenceValue = LoadSprite("Borders/slot_noble.png");
            so.FindProperty("sacredFrame").objectReferenceValue = LoadSprite("Borders/slot_sacred.png");
            so.ApplyModifiedPropertiesWithoutUndo();
            return view;
        }

        private static GameObject BuildInventoryPrefab(GameObject modalPrefab, GameObject tooltipPrefab)
        {
            GameObject root = new GameObject("Molimo_Inventory", typeof(RectTransform));
            root.GetComponent<RectTransform>().sizeDelta = new Vector2(1040f, 580f);
            AddSlicedImage(root, LoadSprite("Panels/panel_ancestral_bg.png"), Color.white);
            AddVeinsLayer(root.transform, 0.075f, new Vector2(24f, 16f));
            AddCornerOrnaments(root.transform, 10f, 16f);

            TMP_Text title = CreateTMP("HeaderTitle", root.transform, "Mochila Real da Guardiã", 26f, MolimoPalette.RoyalIvory);
            title.GetComponent<RectTransform>().anchoredPosition = new Vector2(-280f, 244f);
            title.GetComponent<RectTransform>().sizeDelta = new Vector2(400f, 36f);

            TMP_Text capText = CreateTMP("CapacityText", root.transform, "Capacidade: 0 / 20 espaços", 15f, MolimoPalette.AgedParchment, TextAlignmentOptions.Right);
            capText.GetComponent<RectTransform>().anchoredPosition = new Vector2(310f, 244f);
            capText.GetComponent<RectTransform>().sizeDelta = new Vector2(300f, 28f);

            GameObject chamber = CreateUIObject("SlotGridChamber", root.transform);
            chamber.GetComponent<RectTransform>().anchoredPosition = new Vector2(-190f, -30f);
            chamber.GetComponent<RectTransform>().sizeDelta = new Vector2(560f, 430f);
            AddSlicedImage(chamber, LoadSprite("Panels/panel_chamber_dark.png"), Color.white);
            AddVeinsLayer(chamber.transform, 0.08f, new Vector2(88f, 44f));

            GridLayoutGroup grid = chamber.AddComponent<GridLayoutGroup>();
            grid.padding = new RectOffset(28, 28, 28, 28);
            grid.cellSize = new Vector2(88f, 88f);
            grid.spacing = new Vector2(14f, 14f);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 5;

            var slotViews = new List<MolimoInventorySlotView>();
            Sprite commonSp = LoadSprite("Borders/slot_common.png");
            Sprite nobleSp = LoadSprite("Borders/slot_noble.png");
            Sprite sacredSp = LoadSprite("Borders/slot_sacred.png");
            Sprite selSp = LoadSprite("Borders/slot_selected_overlay.png");

            for (int i = 0; i < 20; i++)
            {
                GameObject slotGo = CreateUIObject($"Slot_{i}", chamber.transform);
                Image frameImg = AddSlicedImage(slotGo, commonSp, Color.white);
                Button btn = slotGo.AddComponent<Button>();
                slotGo.AddComponent<UIAudioButtonBinder>();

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

            GameObject inspectorGo = CreateUIObject("ItemInspector", root.transform);
            inspectorGo.GetComponent<RectTransform>().anchoredPosition = new Vector2(290f, -30f);
            inspectorGo.GetComponent<RectTransform>().sizeDelta = new Vector2(380f, 430f);
            AddSlicedImage(inspectorGo, LoadSprite("Panels/panel_inspector_inset.png"), Color.white);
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

            TMP_Text iPrice = CreateTMP("ItemPrice", inspectorGo.transform, "Valor: 450", 14f, MolimoPalette.AgedParchment);
            iPrice.GetComponent<RectTransform>().anchoredPosition = new Vector2(46f, 112f);
            iPrice.GetComponent<RectTransform>().sizeDelta = new Vector2(230f, 20f);

            TMP_Text iDesc = CreateTMP("ItemDescription", inspectorGo.transform, "Descrição do item.", 15f, MolimoPalette.AgedParchment);
            iDesc.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, 28f);
            iDesc.GetComponent<RectTransform>().sizeDelta = new Vector2(332f, 110f);

            Button primaryBtn = CreatePixelButton("PrimaryBtn", inspectorGo.transform, "Equipar", LoadSprite("Buttons/btn_primary_normal.png"), MolimoPalette.ObsidianVoid, new Vector2(130f, 42f));
            primaryBtn.GetComponent<RectTransform>().anchoredPosition = new Vector2(-100f, -155f);

            Button discardBtn = CreatePixelButton("DiscardBtn", inspectorGo.transform, "Descartar", LoadSprite("Buttons/btn_danger_normal.png"), MolimoPalette.RoyalIvory, new Vector2(130f, 42f));
            discardBtn.GetComponent<RectTransform>().anchoredPosition = new Vector2(60f, -155f);

            MolimoItemInspectorView inspector = inspectorGo.AddComponent<MolimoItemInspectorView>();
            SerializedObject inspSo = new SerializedObject(inspector);
            inspSo.FindProperty("itemIconImage").objectReferenceValue = pedIcon;
            inspSo.FindProperty("itemNameText").objectReferenceValue = iName;
            inspSo.FindProperty("metaLineText").objectReferenceValue = iMeta;
            inspSo.FindProperty("priceText").objectReferenceValue = iPrice;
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
            AddSlicedImage(root, LoadSprite("Panels/panel_ancestral_bg.png"), Color.white);
            AddVeinsLayer(root.transform, 0.075f, new Vector2(52f, 30f));
            AddCornerOrnaments(root.transform, 10f, 16f);

            TMP_Text title = CreateTMP("HeaderTitle", root.transform, "Arsenal Real & Relíquias", 26f, MolimoPalette.RoyalIvory);
            title.GetComponent<RectTransform>().anchoredPosition = new Vector2(-260f, 244f);
            title.GetComponent<RectTransform>().sizeDelta = new Vector2(440f, 36f);

            TMP_Text setSummary = CreateTMP("SetSummaryText", root.transform, "Conjunto: Herança de Marfim (5/8)", 15f, MolimoPalette.ChampagneGold, TextAlignmentOptions.Right);
            setSummary.GetComponent<RectTransform>().anchoredPosition = new Vector2(280f, 244f);
            setSummary.GetComponent<RectTransform>().sizeDelta = new Vector2(360f, 28f);

            GameObject diagramChamber = CreateUIObject("DiagramChamber", root.transform);
            diagramChamber.GetComponent<RectTransform>().anchoredPosition = new Vector2(-170f, -15f);
            diagramChamber.GetComponent<RectTransform>().sizeDelta = new Vector2(620f, 450f);
            AddSlicedImage(diagramChamber, LoadSprite("Panels/panel_chamber_dark.png"), Color.white);
            AddVeinsLayer(diagramChamber.transform, 0.095f, new Vector2(110f, 20f));

            GameObject silhouette = CreateUIObject("GuardianDiagram", diagramChamber.transform);
            silhouette.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, 28f);
            silhouette.GetComponent<RectTransform>().sizeDelta = new Vector2(160f, 220f);
            Image diagImg = silhouette.AddComponent<Image>();
            diagImg.sprite = LoadSprite("Ornaments/equip_guardian_diagram.png");
            diagImg.preserveAspect = true;

            EquipmentSlotType[] leftTypes = { EquipmentSlotType.Diadema, EquipmentSlotType.Peitoral, EquipmentSlotType.Manto, EquipmentSlotType.Grevas };
            EquipmentSlotType[] rightTypes = { EquipmentSlotType.ArmaPrincipal, EquipmentSlotType.EscudoAncestral, EquipmentSlotType.Amuleto, EquipmentSlotType.Anel };

            var slotViews = new List<MolimoEquipmentSlotView>();
            Sprite commonSp = LoadSprite("Borders/slot_common.png");
            Sprite nobleSp = LoadSprite("Borders/slot_noble.png");
            Sprite sacredSp = LoadSprite("Borders/slot_sacred.png");

            for (int i = 0; i < 4; i++)
            {
                slotViews.Add(CreateEquipSlot(diagramChamber.transform, leftTypes[i], new Vector2(-215f, 130f - i * 82f), commonSp, nobleSp, sacredSp));
                slotViews.Add(CreateEquipSlot(diagramChamber.transform, rightTypes[i], new Vector2(215f, 130f - i * 82f), commonSp, nobleSp, sacredSp));
            }

            CreateTMP("AttackLabel", diagramChamber.transform, "ATAQUE", 12f, MolimoPalette.SandDust, TextAlignmentOptions.Center).GetComponent<RectTransform>().anchoredPosition = new Vector2(-210f, -156f);
            TMP_Text atkTxt = CreateTMP("AttackStat", diagramChamber.transform, "48", 20f, MolimoPalette.RoyalIvory, TextAlignmentOptions.Center);
            atkTxt.GetComponent<RectTransform>().anchoredPosition = new Vector2(-210f, -182f);

            CreateTMP("DefenseLabel", diagramChamber.transform, "DEFESA", 12f, MolimoPalette.SandDust, TextAlignmentOptions.Center).GetComponent<RectTransform>().anchoredPosition = new Vector2(-70f, -156f);
            TMP_Text defTxt = CreateTMP("DefenseStat", diagramChamber.transform, "112", 20f, MolimoPalette.RoyalIvory, TextAlignmentOptions.Center);
            defTxt.GetComponent<RectTransform>().anchoredPosition = new Vector2(-70f, -182f);

            CreateTMP("ResonanceLabel", diagramChamber.transform, "RESSONÂNCIA", 12f, MolimoPalette.SandDust, TextAlignmentOptions.Center).GetComponent<RectTransform>().anchoredPosition = new Vector2(70f, -156f);
            TMP_Text resTxt = CreateTMP("ResonanceStat", diagramChamber.transform, "40", 20f, MolimoPalette.RoyalIvory, TextAlignmentOptions.Center);
            resTxt.GetComponent<RectTransform>().anchoredPosition = new Vector2(70f, -182f);

            CreateTMP("AgilityLabel", diagramChamber.transform, "AGILIDADE", 12f, MolimoPalette.SandDust, TextAlignmentOptions.Center).GetComponent<RectTransform>().anchoredPosition = new Vector2(210f, -156f);
            TMP_Text agiTxt = CreateTMP("AgilityStat", diagramChamber.transform, "118%", 20f, MolimoPalette.RoyalIvory, TextAlignmentOptions.Center);
            agiTxt.GetComponent<RectTransform>().anchoredPosition = new Vector2(210f, -182f);

            GameObject inspector = CreateUIObject("SlotInspector", root.transform);
            inspector.GetComponent<RectTransform>().anchoredPosition = new Vector2(315f, -15f);
            inspector.GetComponent<RectTransform>().sizeDelta = new Vector2(320f, 450f);
            AddSlicedImage(inspector, LoadSprite("Panels/panel_inspector_inset.png"), Color.white);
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
            so.FindProperty("setSummaryText").objectReferenceValue = setSummary;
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
            go.AddComponent<UIAudioButtonBinder>();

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
            AddSlicedImage(root, LoadSprite("Panels/panel_ancestral_bg.png"), Color.white);
            AddVeinsLayer(root.transform, 0.075f, new Vector2(70f, 50f));
            AddCornerOrnaments(root.transform, 10f, 16f);

            TMP_Text title = CreateTMP("ShopTitle", root.transform, "Relicário do Nômade", 26f, MolimoPalette.RoyalIvory);
            title.GetComponent<RectTransform>().anchoredPosition = new Vector2(-280f, 248f);
            title.GetComponent<RectTransform>().sizeDelta = new Vector2(400f, 34f);

            TMP_Text subTitle = CreateTMP("ShopSubtitle", root.transform, "Comerciante das Ruínas de Solis", 13f, MolimoPalette.SandDust);
            subTitle.GetComponent<RectTransform>().anchoredPosition = new Vector2(-280f, 224f);
            subTitle.GetComponent<RectTransform>().sizeDelta = new Vector2(400f, 20f);

            Button buyBtn = CreatePixelButton("BuyTab", root.transform, "Comprar", LoadSprite("Buttons/tab_active.png"), MolimoPalette.ObsidianVoid, new Vector2(120f, 38f));
            buyBtn.GetComponent<RectTransform>().anchoredPosition = new Vector2(120f, 240f);

            Button sellBtn = CreatePixelButton("SellTab", root.transform, "Vender", LoadSprite("Buttons/tab_inactive.png"), MolimoPalette.AgedParchment, new Vector2(120f, 38f));
            sellBtn.GetComponent<RectTransform>().anchoredPosition = new Vector2(248f, 240f);

            GameObject balBadge = CreateUIObject("BalanceBadge", root.transform);
            balBadge.GetComponent<RectTransform>().anchoredPosition = new Vector2(400f, 240f);
            balBadge.GetComponent<RectTransform>().sizeDelta = new Vector2(146f, 40f);
            AddSlicedImage(balBadge, LoadSprite("Panels/panel_simple_bg.png"), Color.white);

            GameObject balCoin = CreateUIObject("CoinIcon", balBadge.transform);
            balCoin.GetComponent<RectTransform>().anchoredPosition = new Vector2(-46f, 0f);
            balCoin.GetComponent<RectTransform>().sizeDelta = new Vector2(20f, 20f);
            Image coinImg = balCoin.AddComponent<Image>();
            coinImg.sprite = LoadSprite("Icons/icon_aurum_coin.png");
            coinImg.preserveAspect = true;

            TMP_Text balTxt = CreateTMP("BalanceText", balBadge.transform, "1.450", 19f, MolimoPalette.ChampagneGold, TextAlignmentOptions.Right);
            balTxt.GetComponent<RectTransform>().anchoredPosition = new Vector2(16f, 0f);
            balTxt.GetComponent<RectTransform>().sizeDelta = new Vector2(96f, 30f);

            GameObject listPanel = CreateUIObject("ProductList", root.transform);
            listPanel.GetComponent<RectTransform>().anchoredPosition = new Vector2(-190f, -30f);
            listPanel.GetComponent<RectTransform>().sizeDelta = new Vector2(560f, 430f);
            AddSlicedImage(listPanel, LoadSprite("Panels/panel_chamber_dark.png"), Color.white);
            AddVeinsLayer(listPanel.transform, 0.065f, new Vector2(140f, 12f));

            VerticalLayoutGroup vlg = listPanel.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(14, 14, 14, 14);
            vlg.spacing = 8f;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            GameObject rowTpl = CreateUIObject("ShopRowTemplate", listPanel.transform);
            rowTpl.GetComponent<RectTransform>().sizeDelta = new Vector2(520f, 62f);
            Image rowBg = AddSlicedImage(rowTpl, LoadSprite("Buttons/shop_row_normal.png"), Color.white);
            Button rowBtn = rowTpl.AddComponent<Button>();
            rowTpl.AddComponent<UIAudioButtonBinder>();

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
                LoadSprite("Buttons/shop_row_normal.png"),
                LoadSprite("Buttons/shop_row_selected.png"),
                LoadSprite("Borders/slot_common.png"),
                LoadSprite("Borders/slot_noble.png"),
                LoadSprite("Borders/slot_sacred.png"));
            rowTpl.SetActive(false);

            GameObject inspector = CreateUIObject("TransactionInspector", root.transform);
            inspector.GetComponent<RectTransform>().anchoredPosition = new Vector2(290f, -30f);
            inspector.GetComponent<RectTransform>().sizeDelta = new Vector2(380f, 430f);
            AddSlicedImage(inspector, LoadSprite("Panels/panel_inspector_inset.png"), Color.white);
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

            Button txBtn = CreatePixelButton("TransactionBtn", inspector.transform, "Comprar", LoadSprite("Buttons/btn_primary_normal.png"), MolimoPalette.ObsidianVoid, new Vector2(320f, 48f));
            txBtn.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, -150f);

            MolimoShopController shop = root.AddComponent<MolimoShopController>();
            SerializedObject shopSo = new SerializedObject(shop);
            shopSo.FindProperty("buyModeButton").objectReferenceValue = buyBtn;
            shopSo.FindProperty("sellModeButton").objectReferenceValue = sellBtn;
            shopSo.FindProperty("buyModeBg").objectReferenceValue = buyBtn.GetComponent<Image>();
            shopSo.FindProperty("sellModeBg").objectReferenceValue = sellBtn.GetComponent<Image>();
            shopSo.FindProperty("buyModeLabel").objectReferenceValue = buyBtn.GetComponentInChildren<TMP_Text>();
            shopSo.FindProperty("sellModeLabel").objectReferenceValue = sellBtn.GetComponentInChildren<TMP_Text>();
            shopSo.FindProperty("activeTabSprite").objectReferenceValue = LoadSprite("Buttons/tab_active.png");
            shopSo.FindProperty("inactiveTabSprite").objectReferenceValue = LoadSprite("Buttons/tab_inactive.png");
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
    }
}
#endif
