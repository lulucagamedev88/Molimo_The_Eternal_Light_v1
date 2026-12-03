using TMPro;
using UnityEngine;

namespace MolimoByLulucaGameDev
{
    /// <summary>
    /// Tooltip flutuante em Pixel Art que apresenta nome, categoria/raridade e descrição do item.
    /// </summary>
    public class MolimoTooltipController : MonoBehaviour
    {
        [Header("Referências UI")]
        [SerializeField] private GameObject tooltipRoot;
        [SerializeField] private RectTransform tooltipRect;
        [SerializeField] private RectTransform canvasRect;
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private TMP_Text subtitleText;
        [SerializeField] private TMP_Text bodyText;
        [SerializeField] private Vector2 cursorOffset = new Vector2(24f, -24f);

        private void Awake()
        {
            Hide();
        }

        public void Show(MolimoItemSO item, Vector2 screenPosition)
        {
            if (item == null || tooltipRoot == null) return;

            if (titleText != null) titleText.text = item.DisplayName;
            if (subtitleText != null)
            {
                string firstStat = item.Stats.Count > 0 ? $" · {item.Stats[0].label}: {item.Stats[0].value}" : string.Empty;
                subtitleText.text = $"{MolimoPalette.GetCategoryLabel(item.Category)} · {MolimoPalette.GetRarityLabel(item.Rarity)}{firstStat}";
                subtitleText.color = MolimoPalette.GetRarityAccent(item.Rarity);
            }
            if (bodyText != null) bodyText.text = item.Description;

            tooltipRoot.SetActive(true);
            UpdatePosition(screenPosition);
        }

        public void UpdatePosition(Vector2 screenPosition)
        {
            if (tooltipRoot == null || !tooltipRoot.activeSelf || tooltipRect == null || canvasRect == null)
            {
                return;
            }

            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, screenPosition, null, out Vector2 localPoint))
            {
                Vector2 targetPos = localPoint + cursorOffset;
                Vector2 halfCanvas = canvasRect.rect.size * 0.5f;
                Vector2 tipSize = tooltipRect.rect.size;

                float clampedX = Mathf.Clamp(targetPos.x, -halfCanvas.x + 16f, halfCanvas.x - tipSize.x - 16f);
                float clampedY = Mathf.Clamp(targetPos.y, -halfCanvas.y + tipSize.y + 16f, halfCanvas.y - 16f);

                tooltipRect.anchoredPosition = new Vector2(clampedX, clampedY);
            }
        }

        public void Hide()
        {
            if (tooltipRoot != null)
            {
                tooltipRoot.SetActive(false);
            }
        }
    }
}
