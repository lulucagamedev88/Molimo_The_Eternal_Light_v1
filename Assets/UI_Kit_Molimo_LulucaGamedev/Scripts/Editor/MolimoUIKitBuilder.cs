#if UNITY_EDITOR
using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace MolimoByLulucaGameDev.Editor
{
    /// <summary>
    /// Construtor oficial da versão atualizada UI_Kit_Molimo_LulucaGamedev (Unity 6.5):
    /// - HUD compacto (236x58 px): apenas Retrato, Vida (com animação de esgotamento), Stamina e XP.
    /// - Botões Sci-Fi com recorte retangular assimétrico (TL + BR 9px) + sweep + lock rail.
    /// - Marca de água discreta "Luluca GameDev 2027" no canto inferior direito.
    /// </summary>
    public static class MolimoUIKitBuilder
    {
        public const string KitRoot = "Assets/UI_Kit_Molimo_LulucaGamedev";

                [MenuItem("Molimo/UI Kit v2/1. Configurar Sprites Modernos (v2)")]
        public static void ApplyImportSettings()
        {
            string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { $"{KitRoot}/Art" });
            int count = 0;
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                TextureImporter imp = AssetImporter.GetAtPath(path) as TextureImporter;
                if (imp == null) continue;
                bool isScanline = path.EndsWith("btn_scifi_scanline.png");
                bool isVeins = path.EndsWith("veins_kingdom_tile.png");
                bool isBackdrop = path.Contains("/Backgrounds/");
                bool isSmallPixelIcon = path.Contains("/Icons/") || path.Contains("/Silhouettes/") || path.EndsWith("hud_portrait_demo.png") || path.Contains("/Ornaments/");

                imp.textureType = isVeins ? TextureImporterType.Default : TextureImporterType.Sprite;
                imp.filterMode = (isSmallPixelIcon || isScanline) ? FilterMode.Point : FilterMode.Bilinear;
                imp.textureCompression = TextureImporterCompression.Uncompressed;
                imp.mipmapEnabled = false;
                imp.alphaIsTransparency = true;
                imp.wrapMode = (isScanline || isVeins) ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;

                if (isVeins || isBackdrop)
                {
                    imp.spritePixelsPerUnit = 100f;
                }
                else if (!isSmallPixelIcon && !isScanline && !path.EndsWith("btn_scifi_sweep.png"))
                {
                    // Modern 2x SDF chamfered surfaces (Panels, Borders, Buttons, HUD)
                    imp.spritePixelsPerUnit = 200f;
                }

                imp.SaveAndReimport();
                count++;
            }
            Debug.Log($"[Molimo v2] {count} texturas modernas configuradas (Bilinear PPU 200 nos painéis/botões/HUD; Point nos ícones pixel).");
        }

        [MenuItem("Molimo/UI Kit v2/2. Gerar Prefab do HUD Compacto")]
        public static void BuildCompactHudPrefab()
        {
            Directory.CreateDirectory($"{KitRoot}/Prefabs/HUD");

            GameObject root = new GameObject("Molimo_HUD_Compact_v2", typeof(RectTransform));
            RectTransform rt = root.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(16f, -16f);
            rt.sizeDelta = new Vector2(236f, 58f);

            Image frameBg = root.AddComponent<Image>();
            frameBg.sprite = LoadSprite("Art/HUD/hud_compact_frame.png");
            frameBg.type = Image.Type.Sliced;
            frameBg.raycastTarget = false;

            // Portrait (44x44 inside 48x48 frame)
            GameObject pFrame = CreateUI("PortraitFrame", root.transform);
            RectTransform pfRt = pFrame.GetComponent<RectTransform>();
            pfRt.anchorMin = new Vector2(0f, 0.5f);
            pfRt.anchorMax = new Vector2(0f, 0.5f);
            pfRt.pivot = new Vector2(0f, 0.5f);
            pfRt.anchoredPosition = new Vector2(10f, 0f);
            pfRt.sizeDelta = new Vector2(44f, 44f);
            Image pfImg = pFrame.AddComponent<Image>();
            pfImg.sprite = LoadSprite("Art/HUD/hud_portrait_frame.png");
            pfImg.raycastTarget = false;

            GameObject pGo = CreateUI("Portrait", pFrame.transform);
            RectTransform pRt = pGo.GetComponent<RectTransform>();
            pRt.anchorMin = Vector2.zero;
            pRt.anchorMax = Vector2.one;
            pRt.offsetMin = new Vector2(1f, 1f);
            pRt.offsetMax = new Vector2(-1f, -1f);
            Image pImg = pGo.AddComponent<Image>();
            pImg.sprite = LoadSprite("Art/HUD/hud_portrait_demo.png");
            pImg.preserveAspect = true;
            pImg.raycastTarget = false;

            // Bars Container
            GameObject bars = CreateUI("Bars", root.transform);
            RectTransform bRt = bars.GetComponent<RectTransform>();
            bRt.anchorMin = new Vector2(0f, 0f);
            bRt.anchorMax = new Vector2(1f, 1f);
            bRt.offsetMin = new Vector2(64f, 6f);
            bRt.offsetMax = new Vector2(-10f, -6f);

            // Health Bar with Delayed Drain Trail
            MolimoHealthDrainBar hpBar = CreateHealthBar(bars.transform);
            // Stamina Bar
            MolimoStaminaBar stamBar = CreateStaminaBar(bars.transform);
            // XP Bar
            MolimoXPBar xpBar = CreateXPBar(bars.transform);

            MolimoHudController ctrl = root.AddComponent<MolimoHudController>();
            ctrl.Configure(
                pImg, pfImg, hpBar, stamBar, xpBar,
                LoadSprite("Art/HUD/hud_portrait_frame.png"),
                LoadSprite("Art/HUD/hud_portrait_critical.png"));

            string path = $"{KitRoot}/Prefabs/HUD/Molimo_HUD_Compact_v2.prefab";
            PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            AssetDatabase.SaveAssets();
            Debug.Log($"[Molimo v2] Prefab gerado em {path}");
        }

        private static MolimoHealthDrainBar CreateHealthBar(Transform parent)
        {
            GameObject host = CreateUI("HealthBar", parent);
            RectTransform hRt = host.GetComponent<RectTransform>();
            hRt.anchorMin = new Vector2(0f, 1f);
            hRt.anchorMax = new Vector2(1f, 1f);
            hRt.pivot = new Vector2(0.5f, 1f);
            hRt.anchoredPosition = new Vector2(0f, 0f);
            hRt.sizeDelta = new Vector2(0f, 15f);

            TMP_Text val = CreateTMP("Value", host.transform, "78/100", 8f, TextAlignmentOptions.Right);
            RectTransform vRt = val.GetComponent<RectTransform>();
            vRt.anchorMin = new Vector2(0f, 1f);
            vRt.anchorMax = new Vector2(1f, 1f);
            vRt.pivot = new Vector2(0.5f, 1f);
            vRt.sizeDelta = new Vector2(0f, 8f);

            GameObject track = CreateUI("Track", host.transform);
            RectTransform tRt = track.GetComponent<RectTransform>();
            tRt.anchorMin = new Vector2(0f, 0f);
            tRt.anchorMax = new Vector2(1f, 0f);
            tRt.pivot = new Vector2(0.5f, 0f);
            tRt.sizeDelta = new Vector2(0f, 7f);
            Image trackImg = track.AddComponent<Image>();
            trackImg.sprite = LoadSprite("Art/HUD/hud_bar_bg.png");
            trackImg.raycastTarget = false;

            GameObject trail = CreateUI("Trail", track.transform);
            Stretch(trail.GetComponent<RectTransform>());
            Image trailImg = trail.AddComponent<Image>();
            trailImg.sprite = LoadSprite("Art/HUD/hud_bar_hp_trail.png");
            trailImg.type = Image.Type.Filled;
            trailImg.fillMethod = Image.FillMethod.Horizontal;
            trailImg.raycastTarget = false;

            GameObject fill = CreateUI("Fill", track.transform);
            Stretch(fill.GetComponent<RectTransform>());
            Image fillImg = fill.AddComponent<Image>();
            fillImg.sprite = LoadSprite("Art/HUD/hud_bar_hp_fill.png");
            fillImg.type = Image.Type.Filled;
            fillImg.fillMethod = Image.FillMethod.Horizontal;
            fillImg.raycastTarget = false;

            MolimoHealthDrainBar bar = host.AddComponent<MolimoHealthDrainBar>();
            bar.Configure(fillImg, trailImg, trackImg, val,
                LoadSprite("Art/HUD/hud_bar_hp_fill.png"),
                LoadSprite("Art/HUD/hud_bar_hp_critical.png"),
                LoadSprite("Art/HUD/hud_bar_hp_trail.png"));
            return bar;
        }

        private static MolimoStaminaBar CreateStaminaBar(Transform parent)
        {
            GameObject host = CreateUI("StaminaBar", parent);
            RectTransform hRt = host.GetComponent<RectTransform>();
            hRt.anchorMin = new Vector2(0f, 1f);
            hRt.anchorMax = new Vector2(1f, 1f);
            hRt.pivot = new Vector2(0.5f, 1f);
            hRt.anchoredPosition = new Vector2(0f, -18f);
            hRt.sizeDelta = new Vector2(0f, 13f);

            TMP_Text val = CreateTMP("Value", host.transform, "62/100", 8f, TextAlignmentOptions.Right);
            RectTransform vRt = val.GetComponent<RectTransform>();
            vRt.anchorMin = new Vector2(0f, 1f);
            vRt.anchorMax = new Vector2(1f, 1f);
            vRt.pivot = new Vector2(0.5f, 1f);
            vRt.sizeDelta = new Vector2(0f, 8f);

            GameObject track = CreateUI("Track", host.transform);
            RectTransform tRt = track.GetComponent<RectTransform>();
            tRt.anchorMin = new Vector2(0f, 0f);
            tRt.anchorMax = new Vector2(1f, 0f);
            tRt.pivot = new Vector2(0.5f, 0f);
            tRt.sizeDelta = new Vector2(0f, 5f);
            Image trackImg = track.AddComponent<Image>();
            trackImg.sprite = LoadSprite("Art/HUD/hud_bar_bg.png");
            trackImg.raycastTarget = false;

            GameObject fill = CreateUI("Fill", track.transform);
            Stretch(fill.GetComponent<RectTransform>());
            Image fillImg = fill.AddComponent<Image>();
            fillImg.sprite = LoadSprite("Art/HUD/hud_bar_stamina_fill.png");
            fillImg.type = Image.Type.Filled;
            fillImg.fillMethod = Image.FillMethod.Horizontal;
            fillImg.raycastTarget = false;

            MolimoStaminaBar bar = host.AddComponent<MolimoStaminaBar>();
            bar.Configure(fillImg, val);
            return bar;
        }

        private static MolimoXPBar CreateXPBar(Transform parent)
        {
            GameObject host = CreateUI("XPBar", parent);
            RectTransform hRt = host.GetComponent<RectTransform>();
            hRt.anchorMin = new Vector2(0f, 1f);
            hRt.anchorMax = new Vector2(1f, 1f);
            hRt.pivot = new Vector2(0.5f, 1f);
            hRt.anchoredPosition = new Vector2(0f, -34f);
            hRt.sizeDelta = new Vector2(0f, 12f);

            TMP_Text lvl = CreateTMP("Level", host.transform, "XP · NV.12", 7f, TextAlignmentOptions.Left);
            RectTransform lRt = lvl.GetComponent<RectTransform>();
            lRt.anchorMin = new Vector2(0f, 1f);
            lRt.anchorMax = new Vector2(0.6f, 1f);
            lRt.pivot = new Vector2(0f, 1f);
            lRt.sizeDelta = new Vector2(0f, 7f);

            TMP_Text val = CreateTMP("Value", host.transform, "65/100", 7f, TextAlignmentOptions.Right);
            RectTransform vRt = val.GetComponent<RectTransform>();
            vRt.anchorMin = new Vector2(0.5f, 1f);
            vRt.anchorMax = new Vector2(1f, 1f);
            vRt.pivot = new Vector2(1f, 1f);
            vRt.sizeDelta = new Vector2(0f, 7f);

            GameObject track = CreateUI("Track", host.transform);
            RectTransform tRt = track.GetComponent<RectTransform>();
            tRt.anchorMin = new Vector2(0f, 0f);
            tRt.anchorMax = new Vector2(1f, 0f);
            tRt.pivot = new Vector2(0.5f, 0f);
            tRt.sizeDelta = new Vector2(0f, 4f);
            Image trackImg = track.AddComponent<Image>();
            trackImg.sprite = LoadSprite("Art/HUD/hud_bar_bg.png");
            trackImg.raycastTarget = false;

            GameObject fill = CreateUI("Fill", track.transform);
            Stretch(fill.GetComponent<RectTransform>());
            Image fillImg = fill.AddComponent<Image>();
            fillImg.sprite = LoadSprite("Art/HUD/hud_bar_xp_fill.png");
            fillImg.type = Image.Type.Filled;
            fillImg.fillMethod = Image.FillMethod.Horizontal;
            fillImg.raycastTarget = false;

            GameObject flash = CreateUI("FlashOverlay", track.transform);
            Stretch(flash.GetComponent<RectTransform>());
            Image flashImg = flash.AddComponent<Image>();
            flashImg.color = new Color(1f, 0.96f, 0.85f, 0f);
            flashImg.raycastTarget = false;

            MolimoXPBar bar = host.AddComponent<MolimoXPBar>();
            bar.Configure(fillImg, lvl, val, flashImg);
            return bar;
        }

        private static GameObject CreateUI(string name, Transform parent)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return go;
        }

        private static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        private static TMP_Text CreateTMP(string name, Transform parent, string text, float size, TextAlignmentOptions align)
        {
            GameObject go = CreateUI(name, parent);
            TextMeshProUGUI tmp = go.AddComponent<TextMeshProUGUI>();
            tmp.text = text;
            tmp.fontSize = size;
            tmp.alignment = align;
            tmp.color = MolimoPalette.RoyalIvory;
            tmp.raycastTarget = false;
            return tmp;
        }

        private static Sprite LoadSprite(string rel)
        {
            return AssetDatabase.LoadAssetAtPath<Sprite>($"{KitRoot}/{rel}");
        }
    }
}
#endif
