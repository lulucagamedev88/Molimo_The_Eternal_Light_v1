#if UNITY_EDITOR
using UnityEditor;

namespace MolimoByLulucaGameDev.Editor
{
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
}
#endif
