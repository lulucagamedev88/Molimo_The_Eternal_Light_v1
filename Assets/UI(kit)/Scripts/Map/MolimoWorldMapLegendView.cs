using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MolimoByLulucaGameDev
{
    /// <summary>
    /// Controlador configurável da Legenda (Map Legend) do World Map.
    /// </summary>
    public class MolimoWorldMapLegendView : MonoBehaviour
    {
        [Serializable]
        public class LegendItemRow
        {
            public string itemId;
            public string label;
            public Sprite symbolSprite;
            public bool visible = true;
            public GameObject rowRoot;
            public Image iconImage;
            public TMP_Text labelText;
        }

        [SerializeField] private GameObject legendContainer;
        [SerializeField] private List<LegendItemRow> entries = new List<LegendItemRow>();
        [SerializeField] private bool isExpanded = true;

        private void Awake()
        {
            ApplyLegendConfiguration();
            SetLegendVisible(isExpanded);
        }

        public void SetLegendVisible(bool visible)
        {
            isExpanded = visible;
            if (legendContainer != null)
            {
                legendContainer.SetActive(visible);
            }
        }

        public void ToggleLegend()
        {
            SetLegendVisible(!isExpanded);
        }

        public void SetEntryVisible(string itemId, bool visible)
        {
            LegendItemRow row = entries.Find(e => e.itemId == itemId);
            if (row == null) return;
            row.visible = visible;
            if (row.rowRoot != null) row.rowRoot.SetActive(visible);
        }

        public void ApplyLegendConfiguration()
        {
            foreach (LegendItemRow row in entries)
            {
                if (row.rowRoot != null) row.rowRoot.SetActive(row.visible);
                if (row.iconImage != null && row.symbolSprite != null) row.iconImage.sprite = row.symbolSprite;
                if (row.labelText != null) row.labelText.text = row.label;
            }
        }
    }
}
