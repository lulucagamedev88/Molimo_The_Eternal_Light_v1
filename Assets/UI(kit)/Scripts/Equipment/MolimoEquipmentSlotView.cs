using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MolimoByLulucaGameDev
{
    /// <summary>
    /// Representa um encaixe individual no módulo de Equipamento (Diadema, Peitoral, Arma, Escudo, etc.).
    /// </summary>
    public class MolimoEquipmentSlotView : MonoBehaviour
    {
        [SerializeField] private EquipmentSlotType slotType;
        [SerializeField] private Button button;
        [SerializeField] private Image frameImage;
        [SerializeField] private Image iconImage;
        [SerializeField] private Image selectionRing;
        [SerializeField] private TMP_Text slotTitleText;
        [SerializeField] private TMP_Text itemNameText;

        [Header("Sprites de Raridade")]
        [SerializeField] private Sprite commonSlotSprite;
        [SerializeField] private Sprite nobleSlotSprite;
        [SerializeField] private Sprite sacredSlotSprite;

        private Action<EquipmentSlotType> _onClicked;

        public EquipmentSlotType SlotType => slotType;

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

        public void Configure(EquipmentSlotType type, Sprite common, Sprite noble, Sprite sacred)
        {
            slotType = type;
            commonSlotSprite = common;
            nobleSlotSprite = noble;
            sacredSlotSprite = sacred;
        }

        public void Bind(MolimoItemSO item, bool selected, Action<EquipmentSlotType> onClicked)
        {
            _onClicked = onClicked;

            if (slotTitleText != null)
            {
                slotTitleText.text = MolimoPalette.GetSlotLabel(slotType);
            }

            bool hasItem = item != null;

            if (itemNameText != null)
            {
                itemNameText.text = hasItem ? item.DisplayName : "Vazio";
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
                selectionRing.enabled = selected;
            }
        }

        private void HandleClick()
        {
            _onClicked?.Invoke(slotType);
        }
    }
}
