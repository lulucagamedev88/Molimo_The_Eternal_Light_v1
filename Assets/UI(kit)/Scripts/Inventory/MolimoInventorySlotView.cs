using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MolimoByLulucaGameDev
{
    /// <summary>
    /// Célula individual da grelha de inventário em Pixel Art com suporte completo por Gamepad.
    /// </summary>
    public class MolimoInventorySlotView : MonoBehaviour, ISelectHandler, IDeselectHandler
    {
        [SerializeField] private Button button;
        [SerializeField] private Image frameImage;
        [SerializeField] private Image iconImage;
        [SerializeField] private Image selectionRing;
        [SerializeField] private GameObject emptyDot;
        [SerializeField] private GameObject quantityBadge;
        [SerializeField] private TMP_Text quantityText;

        [Header("Sprites de Raridade")]
        [SerializeField] private Sprite commonSlotSprite;
        [SerializeField] private Sprite nobleSlotSprite;
        [SerializeField] private Sprite sacredSlotSprite;

        private MolimoItemSO _item;
        private int _slotIndex;
        private MolimoTooltipController _tooltip;
        private Action<int> _onClicked;

        private void Awake()
        {
            if (button == null) button = GetComponent<Button>();
            if (button != null)
            {
                button.onClick.AddListener(HandleClick);
            }
        }

        private void OnDestroy()
        {
            if (button != null)
            {
                button.onClick.RemoveListener(HandleClick);
            }
        }

        public void ConfigureSlotSprites(Sprite common, Sprite noble, Sprite sacred)
        {
            commonSlotSprite = common;
            nobleSlotSprite = noble;
            sacredSlotSprite = sacred;
        }

        public void Bind(
            int index,
            MolimoItemSO item,
            int quantity,
            bool selected,
            Action<int> onClicked,
            MolimoTooltipController tooltip = null)
        {
            _slotIndex = index;
            _item = item;
            _onClicked = onClicked;
            _tooltip = tooltip;

            bool hasItem = item != null;

            if (button != null)
            {
                button.interactable = hasItem;
            }

            if (emptyDot != null)
            {
                emptyDot.SetActive(!hasItem);
            }

            if (iconImage != null)
            {
                iconImage.sprite = hasItem ? item.Icon : null;
                iconImage.enabled = hasItem && item.Icon != null;
            }

            if (frameImage != null)
            {
                if (!hasItem)
                {
                    frameImage.sprite = commonSlotSprite;
                }
                else
                {
                    frameImage.sprite = item.Rarity switch
                    {
                        ItemRarity.Sagrado => sacredSlotSprite != null ? sacredSlotSprite : commonSlotSprite,
                        ItemRarity.Nobre => nobleSlotSprite != null ? nobleSlotSprite : commonSlotSprite,
                        _ => commonSlotSprite
                    };
                }
            }

            if (selectionRing != null)
            {
                selectionRing.enabled = hasItem && selected;
            }

            bool showQty = hasItem && quantity > 1;
            if (quantityBadge != null) quantityBadge.SetActive(showQty);
            if (quantityText != null)
            {
                quantityText.gameObject.SetActive(showQty);
                if (showQty) quantityText.text = quantity.ToString();
            }
        }

        public void OnSelect(BaseEventData eventData)
        {
            if (_item != null && _tooltip != null)
            {
                Vector2 screenPos = RectTransformUtility.WorldToScreenPoint(null, transform.position);
                _tooltip.Show(_item, screenPos);
            }
        }

        public void OnDeselect(BaseEventData eventData)
        {
            if (_tooltip != null)
            {
                _tooltip.Hide();
            }
        }

        private void HandleClick()
        {
            _onClicked?.Invoke(_slotIndex);
        }
    }
}
