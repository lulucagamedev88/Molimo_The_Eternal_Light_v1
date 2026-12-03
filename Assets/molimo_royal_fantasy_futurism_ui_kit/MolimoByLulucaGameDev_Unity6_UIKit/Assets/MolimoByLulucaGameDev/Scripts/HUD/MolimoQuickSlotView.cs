using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MolimoByLulucaGameDev
{
    /// <summary>
    /// Slot de acesso rápido no HUD (Arma equipada, Égide e Consumível).
    /// </summary>
    public class MolimoQuickSlotView : MonoBehaviour
    {
        [SerializeField] private Image frameImage;
        [SerializeField] private Image iconImage;
        [SerializeField] private Image selectionOverlay;
        [SerializeField] private TMP_Text keybindText;
        [SerializeField] private TMP_Text quantityText;
        [SerializeField] private GameObject quantityBadge;

        [Header("Frames por Raridade")]
        [SerializeField] private Sprite commonFrame;
        [SerializeField] private Sprite nobleFrame;
        [SerializeField] private Sprite sacredFrame;

        public void SetItem(MolimoItemSO item, int quantity = 1, bool selected = false)
        {
            if (iconImage != null)
            {
                iconImage.sprite = item != null ? item.Icon : null;
                iconImage.enabled = item != null && item.Icon != null;
            }

            if (frameImage != null && item != null)
            {
                frameImage.sprite = item.Rarity switch
                {
                    ItemRarity.Sagrado => sacredFrame != null ? sacredFrame : commonFrame,
                    ItemRarity.Nobre => nobleFrame != null ? nobleFrame : commonFrame,
                    _ => commonFrame
                };
            }

            if (selectionOverlay != null)
            {
                selectionOverlay.enabled = selected;
            }

            bool showQty = item != null && quantity > 1;
            if (quantityBadge != null) quantityBadge.SetActive(showQty);
            if (quantityText != null)
            {
                quantityText.gameObject.SetActive(showQty);
                if (showQty) quantityText.text = quantity.ToString();
            }
        }

        public void SetKeybindLabel(string label)
        {
            if (keybindText != null) keybindText.text = label;
        }
    }
}
