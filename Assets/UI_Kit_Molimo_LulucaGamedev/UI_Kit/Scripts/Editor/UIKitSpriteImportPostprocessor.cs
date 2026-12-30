using UnityEditor;
using UnityEngine;

namespace MolimoByLulucaGameDev
{
    /// <summary>
    /// Configura automaticamente sprites e clipes de áudio importados dentro de Assets/UI_Kit/
    /// com padrões nítidos e de baixa latência para Unity 6.5 (URP).
    /// Não afeta nenhum ficheiro fora de Assets/UI_Kit/.
    /// </summary>
    public class UIKitSpriteImportPostprocessor : AssetPostprocessor
    {
        private const string RootPrefix = "Assets/UI_Kit/";
        private const string ArtPrefix = RootPrefix + "Art/";
        private const string AudioPrefix = RootPrefix + "Audio/";

        private void OnPreprocessTexture()
        {
            if (assetPath == null || !assetPath.StartsWith(ArtPrefix)) return;

            var importer = assetImporter as TextureImporter;
            if (importer == null) return;

            ApplyTextureSettings(importer, assetPath);
        }

        private void OnPreprocessAudio()
        {
            if (assetPath == null || !assetPath.StartsWith(AudioPrefix)) return;

            var importer = assetImporter as AudioImporter;
            if (importer == null) return;

            ApplyAudioSettings(importer);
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
                              path.EndsWith("/circle_badge.png");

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

        public static void ApplyAudioSettings(AudioImporter importer)
        {
            importer.forceToMono = false;
            importer.loadInBackground = false;
            importer.ambisonic = false;

            var settings = importer.defaultSampleSettings;
            settings.loadType = AudioClipLoadType.DecompressOnLoad;
            settings.compressionFormat = AudioCompressionFormat.PCM;
            settings.preloadAudioData = true;
            settings.sampleRateSetting = AudioSampleRateSetting.PreserveSampleRate;
            importer.defaultSampleSettings = settings;
        }
    }
}
