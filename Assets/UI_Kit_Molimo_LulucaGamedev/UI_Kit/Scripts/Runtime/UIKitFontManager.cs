using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace MolimoByLulucaGameDev
{
    /// <summary>
    /// Gestão dinâmica das tipografias oficiais do MOLIMO (Cinzel / Plus Jakarta Sans / JetBrains Mono)
    /// em runtime sem depender de TMP_FontAsset pré-baked para evitar referências partidas.
    /// </summary>
    public static class UIKitFontManager
    {
        private static readonly Dictionary<Font, TMP_FontAsset> Cache = new Dictionary<Font, TMP_FontAsset>();

        public static TMP_FontAsset GetOrCreateFontAsset(Font sourceFont)
        {
            if (sourceFont == null) return null;
            if (Cache.TryGetValue(sourceFont, out TMP_FontAsset existing) && existing != null)
                return existing;

            var created = TMP_FontAsset.CreateFontAsset(sourceFont);
            if (created != null)
            {
                created.name = sourceFont.name + "_TMP_Dynamic";
                Cache[sourceFont] = created;
            }
            return created;
        }

        public static void ApplyCatalogFontsToScene(UIKitAssetCatalog catalog)
        {
            if (catalog == null) return;

            var labels = Object.FindObjectsByType<TextMeshProUGUI>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < labels.Length; i++)
            {
                var tmp = labels[i];
                if (tmp == null) continue;

                UIKitFontRole role = InferRole(tmp);
                bool isBold = (tmp.fontStyle & FontStyles.Bold) != 0;
                bool isSemiBold = !isBold && tmp.fontSize >= 15f && role == UIKitFontRole.Display;
                Font targetFont = catalog.GetFont(role, isBold, isSemiBold);
                var tmpAsset = GetOrCreateFontAsset(targetFont);
#if UNITY_EDITOR
                if (!Application.isPlaying && tmpAsset != null && !UnityEditor.EditorUtility.IsPersistent(tmpAsset))
                    tmpAsset = null;
#endif
                if (tmpAsset != null && tmp.font != tmpAsset)
                    tmp.font = tmpAsset;
            }

            var inputs = Object.FindObjectsByType<TMP_InputField>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < inputs.Length; i++)
            {
                var inp = inputs[i];
                if (inp == null || inp.textComponent == null) continue;
                bool isDisplay = inp.gameObject.name.Contains("Name");
                Font targetFont = catalog.GetFont(isDisplay ? UIKitFontRole.Display : UIKitFontRole.Body, isDisplay, false);
                var tmpAsset = GetOrCreateFontAsset(targetFont);
#if UNITY_EDITOR
                if (!Application.isPlaying && tmpAsset != null && !UnityEditor.EditorUtility.IsPersistent(tmpAsset))
                    tmpAsset = null;
#endif
                if (tmpAsset != null)
                {
                    inp.fontAsset = tmpAsset;
                    inp.textComponent.font = tmpAsset;
                }
            }
        }

        private static UIKitFontRole InferRole(TextMeshProUGUI tmp)
        {
            string goName = tmp.gameObject.name;
            string parentName = tmp.transform.parent != null ? tmp.transform.parent.name : "";

            // Elementos mono tabulares (códigos, preços, cronómetro, valores, badges de tecla, subtítulo de pausa, filtros/nós/dica do mapa)
            if (goName == "Val" || goName == "Meta" || goName == "SettingsMeta" || goName == "ResolutionMeta" ||
                goName == "Subtitle" || goName == "Timer" || goName == "CharCount" || goName == "CharCountInline" ||
                goName == "LangCode" || goName == "AurumBalance" || goName == "AurumHeader" ||
                goName == "BalanceAfterVal" || goName == "Price" || goName == "Qty" || goName == "Badge" ||
                goName == "ZoomText" || goName == "Code" || goName == "TabCode" || goName == "SlotPct" ||
                goName == "SlotMeta" || goName == "KeyBadge" || goName == "Key" || goName == "RegionCodeValue" ||
                goName == "HintText" || goName == "StateText" ||
                (goName == "Label" && (parentName.StartsWith("Filter_") || parentName == "Btn_Routes" || parentName.StartsWith("Node_"))) ||
                goName == "Value" && (parentName.StartsWith("Stat_") || goName == "Value") ||
                goName == "Note" || goName == "HpHeader")
            {
                if (parentName.Contains("Stepper") || parentName.Contains("Selector"))
                    return UIKitFontRole.Display;
                return UIKitFontRole.Mono;
            }

            // Textos de corpo legível (descrições, legendas, diálogos, avisos, modais, objetivo do mapa)
            if (goName == "Desc" || goName == "DescText" || goName == "ObjText" || goName == "SubtitleText" ||
                goName == "Body" || goName == "Stats" || goName == "LangNote" ||
                goName == "Feedback" || goName == "Notice" || goName == "ControlInfo" ||
                goName == "ActionLabel" || goName == "CueLabel")
            {
                return UIKitFontRole.Body;
            }

            // Tudo o resto (títulos, abas chanfradas, botões, nav, rótulos de opção) usa Cinzel
            return UIKitFontRole.Display;
        }
    }
}
