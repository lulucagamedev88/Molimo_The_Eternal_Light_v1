using System;
using System.Collections.Generic;
using UnityEngine;

namespace MolimoByLulucaGameDev
{
    /// <summary>
    /// Catálogo centralizado de referências de dados JSON e Sprites (atribuído pelo UIKitBuilder).
    /// </summary>
    public class UIKitAssetCatalog : MonoBehaviour
    {
        public TextAsset itemsJson;
        public TextAsset shopJson;
        public TextAsset mapRegionsJson;
        public TextAsset cutsceneCuesJson;
        public TextAsset paletteJson;
        public List<UIKitSpriteEntry> sprites = new List<UIKitSpriteEntry>();

        private Dictionary<string, Sprite> _spriteLookup;

        public Sprite FindSprite(string assetPath)
        {
            if (string.IsNullOrEmpty(assetPath)) return null;
            if (_spriteLookup == null)
            {
                _spriteLookup = new Dictionary<string, Sprite>(sprites.Count, StringComparer.OrdinalIgnoreCase);
                for (int i = 0; i < sprites.Count; i++)
                {
                    if (sprites[i] != null && !string.IsNullOrEmpty(sprites[i].path) && sprites[i].sprite != null)
                        _spriteLookup[sprites[i].path.Replace('\\', '/')] = sprites[i].sprite;
                }
            }
            string normalized = assetPath.Replace('\\', '/');
            _spriteLookup.TryGetValue(normalized, out Sprite result);
            return result;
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
