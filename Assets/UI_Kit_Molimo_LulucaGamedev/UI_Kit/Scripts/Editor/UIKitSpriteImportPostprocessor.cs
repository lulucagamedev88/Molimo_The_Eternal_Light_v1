using UnityEditor;
using UnityEngine;

namespace MolimoByLulucaGameDev
{
    /// <summary>
    /// Configura automaticamente sprites importados dentro de Assets/UI_Kit/Art/
    /// com padrões nítidos para Unity 6.5 (URP).
    /// Não afeta nenhum ficheiro fora de Assets/UI_Kit/.
    /// </summary>
    public class UIKitSpriteImportPostprocessor : AssetPostprocessor
    {
        private const string ArtMarker = "/UI_Kit/Art/";

        private void OnPreprocessTexture()
        {
            if (string.IsNullOrEmpty(assetPath)) return;
            string normalized = assetPath.Replace('\\', '/');
            if (normalized.IndexOf(ArtMarker, System.StringComparison.OrdinalIgnoreCase) < 0) return;

            var importer = assetImporter as TextureImporter;
            if (importer == null) return;

            ApplyTextureSettings(importer, normalized);
        }

        public static void ApplyTextureSettings(TextureImporter importer, string path)
        {
            bool isBg = path.Contains("/Backgrounds/");
            bool isPhotoJpg = path.EndsWith(".jpg") || path.EndsWith(".jpeg");
            bool isUiDir = path.Contains("/Art/UI/");
            bool isChamferBtn = path.EndsWith("/btn_chamfer_border.png") || path.EndsWith("/btn_chamfer_fill.png");
            bool isPanelTab = path.EndsWith("/panel_tab_border.png") || path.EndsWith("/panel_tab_fill.png");
            bool isDashedRoute = path.EndsWith("/route_dashed.png");
            bool isPixelGrid = path.EndsWith("/pixel_grid_tile.png");
            bool isTile = path.Contains("/Veins/") || isDashedRoute || isPixelGrid;
            bool isSmoothUi = isBg || isPhotoJpg || isChamferBtn || isPanelTab ||
                              path.EndsWith("/map_radial_bg.png") ||
                              path.EndsWith("/backdrop_gradient.png") ||
                              path.EndsWith("/circle_badge.png") ||
                              path.EndsWith("_diagram.png");

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = !isPhotoJpg;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.maxTextureSize = isBg ? 2048 : 1024;
            importer.wrapMode = isTile ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;

            if (isSmoothUi)
            {
                importer.filterMode = FilterMode.Bilinear;
                importer.spritePixelsPerUnit = 100f;
            }
            else if (isDashedRoute)
            {
                importer.filterMode = FilterMode.Point;
                importer.spritePixelsPerUnit = 100f;
            }
            else if (isPixelGrid)
            {
                importer.filterMode = FilterMode.Point;
                importer.spritePixelsPerUnit = 32f;
            }
            else
            {
                importer.filterMode = FilterMode.Point;
                importer.spritePixelsPerUnit = 16f;
            }

            if (isChamferBtn)
            {
                // 64x64 chamfered 9-slice (Left, Bottom, Right, Top)
                importer.spriteBorder = new Vector4(16f, 16f, 16f, 16f);
            }
            else if (isPanelTab)
            {
                // 96x40 panel tab 9-slice (Left=14, Bottom=4, Right=26, Top=4)
                importer.spriteBorder = new Vector4(14f, 4f, 26f, 4f);
            }
            else if (!isUiDir)
            {
                importer.spriteBorder = Vector4.zero;
            }
        }
    }
}
