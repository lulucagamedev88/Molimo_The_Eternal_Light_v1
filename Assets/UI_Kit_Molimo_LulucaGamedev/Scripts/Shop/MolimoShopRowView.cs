using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MolimoByLulucaGameDev
{
    /// <summary>
    /// Linha de produto individual no balcão da Loja (Relicário do Nômade).
    /// </summary>
    public class MolimoShopRowView : MonoBehaviour
    {
        [SerializeField] private Button button;
        [SerializeField] private Image rowBackground;
        [SerializeField] private Image slotFrame;
        [SerializeField] private Image itemIcon;
        [SerializeField] private TMP_Text itemNameText;
        [SerializeField] private TMP_Text metadataText;
        [SerializeField] private TMP_Text priceText;

        [Header("Sprites de Estado")]
        [SerializeField] private Sprite normalRowSprite;
        [SerializeField] private Sprite selectedRowSprite;
        [SerializeField] private Sprite commonSlotSprite;
        [SerializeField] private Sprite nobleSlotSprite;
        [SerializeField] private Sprite sacredSlotSprite;

        private string _itemId;
        private Action<string> _onSelected;

        private void Awake()
        {
            if (button == null) button = GetComponent<Button>();
            if (button != null)
            {
                button.onClick.AddListener(HandleClicked);
            }
        }

        private void OnDestroy()
        {
            if (button != null)
            {
                button.onClick.RemoveListener(HandleClicked);
            }
        }

        public void ConfigureSprites(
            Sprite rowNormal,
            Sprite rowSelected,
            Sprite slotCommon,
            Sprite slotNoble,
            Sprite slotSacred)
        {
            normalRowSprite = rowNormal;
            selectedRowSprite = rowSelected;
            commonSlotSprite = slotCommon;
            nobleSlotSprite = slotNoble;
            sacredSlotSprite = slotSacred;
        }

        public void Bind(
            MolimoItemSO item,
            int price,
            int availableCount,
            bool selected,
            bool affordable,
            Action<string> onSelected)
        {
            if (item == null) return;

            _itemId = item.ItemId;
            _onSelected = onSelected;

            if (rowBackground != null)
            {
                rowBackground.sprite = selected ? selectedRowSprite : normalRowSprite;
            }

            if (slotFrame != null)
            {
                slotFrame.sprite = item.Rarity switch
                {
                    ItemRarity.Sagrado => sacredSlotSprite != null ? sacredSlotSprite : commonSlotSprite,
                    ItemRarity.Nobre => nobleSlotSprite != null ? nobleSlotSprite : commonSlotSprite,
                    _ => commonSlotSprite
                };
            }

            if (itemIcon != null)
            {
                itemIcon.sprite = item.Icon;
                itemIcon.enabled = item.Icon != null;
            }

            if (itemNameText != null)
            {
                itemNameText.text = item.DisplayName;
            }

            if (metadataText != null)
            {
                metadataText.text = $"{MolimoPalette.GetCategoryLabel(item.Category)} · Estoque: {availableCount}";
            }

            if (priceText != null)
            {
                priceText.text = price.ToString();
                priceText.color = affordable ? MolimoPalette.ChampagneGold : MolimoPalette.CriticalAlert;
            }
        }

        private void HandleClicked()
        {
            _onSelected?.Invoke(_itemId);
        }
    }
}
