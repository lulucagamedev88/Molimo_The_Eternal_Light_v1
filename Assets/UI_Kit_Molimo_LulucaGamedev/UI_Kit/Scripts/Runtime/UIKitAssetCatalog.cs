using System;
using System.Collections.Generic;
using UnityEngine;

namespace MolimoByLulucaGameDev
{
    public enum UIKitFontRole
    {
        Display,
        Body,
        Mono
    }

    /// <summary>
    /// Catálogo centralizado de referências de dados JSON, Fontes e Sprites (atribuído pelo UIKitBuilder).
    /// </summary>
    public class UIKitAssetCatalog : MonoBehaviour
    {
        public TextAsset itemsJson;
        public TextAsset shopJson;
        public TextAsset mapRegionsJson;
        public TextAsset cutsceneCuesJson;
        public TextAsset paletteJson;

        [Header("Fontes Oficiais (SIL OFL)")]
        public Font cinzelRegular;
        public Font cinzelSemiBold;
        public Font cinzelBold;
        public Font jakartaRegular;
        public Font jakartaSemiBold;
        public Font jakartaBold;
        public Font monoRegular;
        public Font monoBold;

        public List<UIKitSpriteEntry> sprites = new List<UIKitSpriteEntry>();

        private Dictionary<string, Sprite> _spriteLookup;

        public Font GetFont(UIKitFontRole role, bool isBold, bool isSemiBold)
        {
            switch (role)
            {
                case UIKitFontRole.Mono:
                    if (isBold && monoBold != null) return monoBold;
                    return monoRegular != null ? monoRegular : (cinzelRegular ?? jakartaRegular);

                case UIKitFontRole.Body:
                    if (isBold && jakartaBold != null) return jakartaBold;
                    if (isSemiBold && jakartaSemiBold != null) return jakartaSemiBold;
                    return jakartaRegular != null ? jakartaRegular : (cinzelRegular ?? monoRegular);

                default:
                    if (isBold && cinzelBold != null) return cinzelBold;
                    if (isSemiBold && cinzelSemiBold != null) return cinzelSemiBold;
                    return cinzelRegular != null ? cinzelRegular : (jakartaRegular ?? monoRegular);
            }
        }

        private static string ExtractUiKitRelativePath(string path)
        {
            if (string.IsNullOrEmpty(path)) return "";
            string norm = path.Replace('\\', '/');
            int marker = norm.IndexOf("/UI_Kit/", StringComparison.OrdinalIgnoreCase);
            if (marker >= 0) return norm.Substring(marker + "/UI_Kit/".Length);
            if (norm.StartsWith("UI_Kit/", StringComparison.OrdinalIgnoreCase)) return norm.Substring("UI_Kit/".Length);
            int artMarker = norm.IndexOf("/Art/", StringComparison.OrdinalIgnoreCase);
            if (artMarker >= 0) return norm.Substring(artMarker + 1);
            if (norm.StartsWith("Art/", StringComparison.OrdinalIgnoreCase)) return norm;
            return norm;
        }

        public Sprite FindSprite(string assetPath)
        {
            if (string.IsNullOrEmpty(assetPath)) return null;
            if (_spriteLookup == null)
            {
                _spriteLookup = new Dictionary<string, Sprite>(sprites.Count * 2, StringComparer.OrdinalIgnoreCase);
                for (int i = 0; i < sprites.Count; i++)
                {
                    if (sprites[i] != null && !string.IsNullOrEmpty(sprites[i].path) && sprites[i].sprite != null)
                    {
                        string full = sprites[i].path.Replace('\\', '/');
                        _spriteLookup[full] = sprites[i].sprite;
                        string rel = ExtractUiKitRelativePath(full);
                        if (!string.IsNullOrEmpty(rel) && !_spriteLookup.ContainsKey(rel))
                            _spriteLookup[rel] = sprites[i].sprite;
                    }
                }
            }
            string normalized = assetPath.Replace('\\', '/');
            if (_spriteLookup.TryGetValue(normalized, out Sprite result))
                return result;
            string relative = ExtractUiKitRelativePath(normalized);
            if (!string.IsNullOrEmpty(relative) && _spriteLookup.TryGetValue(relative, out result))
                return result;
            return null;
        }

        public UIKitItemsDatabase LoadItems()
        {
            var db = itemsJson != null && !string.IsNullOrEmpty(itemsJson.text)
                ? JsonUtility.FromJson<UIKitItemsDatabase>(itemsJson.text)
                : new UIKitItemsDatabase();
            if (db == null) db = new UIKitItemsDatabase();
            if (db.items != null)
            {
                for (int i = 0; i < db.items.Count; i++)
                    db.items[i].cachedSprite = FindSprite(db.items[i].spritePath);
            }
            if (db.initialBag != null)
            {
                for (int i = 0; i < db.initialBag.Count; i++)
                    db.initialBag[i].cachedSprite = FindSprite(db.initialBag[i].spritePath);
            }
            return db;
        }

        public UIKitShopDatabase LoadShop()
        {
            var db = shopJson != null && !string.IsNullOrEmpty(shopJson.text)
                ? JsonUtility.FromJson<UIKitShopDatabase>(shopJson.text)
                : new UIKitShopDatabase();
            return db ?? new UIKitShopDatabase();
        }

        public UIKitMapDatabase LoadMap()
        {
            var db = mapRegionsJson != null && !string.IsNullOrEmpty(mapRegionsJson.text)
                ? JsonUtility.FromJson<UIKitMapDatabase>(mapRegionsJson.text)
                : new UIKitMapDatabase();
            return db ?? new UIKitMapDatabase();
        }

        public UIKitCutsceneDatabase LoadCutscene()
        {
            var db = cutsceneCuesJson != null && !string.IsNullOrEmpty(cutsceneCuesJson.text)
                ? JsonUtility.FromJson<UIKitCutsceneDatabase>(cutsceneCuesJson.text)
                : new UIKitCutsceneDatabase();
            return db ?? new UIKitCutsceneDatabase();
        }
    }
}
