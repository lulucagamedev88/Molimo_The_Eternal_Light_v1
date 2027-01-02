using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace MolimoByLulucaGameDev
{
    /// <summary>
    /// 08. Loja · Relicário do Nómade (Comprar / Vender).
    /// Cálculo em tempo real de "Saldo após operação", botão Comprar/Vender (X Aurum),
    /// e inversão Champanhe (#DFCFA6 / #0D0B09) e Rubi (#8C2D2D) igual ao GameView.
    /// </summary>
    public class UIKitShopController : MonoBehaviour
    {
        private static readonly List<UIKitItemData> EmptyList = new List<UIKitItemData>();

        [Header("Cabeçalho & Abas")]
        public TextMeshProUGUI balanceHeaderText;
        public Button buyTabButton;
        public Button sellTabButton;

        [Header("Catálogo (Esquerda)")]
        public List<Button> rowButtons = new List<Button>();
        public List<Image> rowBorders = new List<Image>();
        public List<Image> rowIcons = new List<Image>();
        public List<TextMeshProUGUI> rowTitleTexts = new List<TextMeshProUGUI>();
        public List<TextMeshProUGUI> rowMetaTexts = new List<TextMeshProUGUI>();
        public List<TextMeshProUGUI> rowPriceTexts = new List<TextMeshProUGUI>();

        [Header("Inspetor de Transação (Direita)")]
        public Image inspectorIcon;
        public TextMeshProUGUI inspectorNameText;
        public TextMeshProUGUI inspectorMetaText;
        public TextMeshProUGUI inspectorDescText;
        public TextMeshProUGUI balanceAfterText;
        public Button transactButton;
        public TextMeshProUGUI transactButtonLabel;
        public TextMeshProUGUI noticeText;

        private bool _buyMode = true;
        private int _selectedIndex;
        private bool _hasSelected;

        private void Start()
        {
            if (UIKitSession.Instance != null)
            {
                UIKitSession.Instance.EnsureDatabaseLoaded();
                UIKitSession.Instance.OnSessionChanged += RefreshAll;
            }

            if (buyTabButton != null) buyTabButton.onClick.AddListener(() => SetMode(true));
            if (sellTabButton != null) sellTabButton.onClick.AddListener(() => SetMode(false));
            if (transactButton != null) transactButton.onClick.AddListener(Transact);

            for (int i = 0; i < rowButtons.Count; i++)
            {
                int idx = i;
                if (rowButtons[i] != null)
                    rowButtons[i].onClick.AddListener(() => SelectRow(idx));
            }

            RefreshAll();
        }

        private void OnDestroy()
        {
            if (UIKitSession.Instance != null)
                UIKitSession.Instance.OnSessionChanged -= RefreshAll;
        }

        private void Update()
        {
            if (UIKitSession.Instance != null && UIKitSession.Instance.IsGameplayPaused) return;

            if (Gamepad.current != null)
            {
                if (Gamepad.current.leftShoulder.wasPressedThisFrame || Gamepad.current.rightShoulder.wasPressedThisFrame)
                {
                    UIKitAudioManager.PlaySafe(UIKitSoundId.TabSwitch);
                    SetMode(!_buyMode);
                }
                if (Gamepad.current.buttonWest.wasPressedThisFrame)
                    Transact();
            }
            if (Keyboard.current != null && Keyboard.current.xKey.wasPressedThisFrame)
                Transact();
        }

        public void SetMode(bool buyMode)
        {
            _buyMode = buyMode;
            _selectedIndex = 0;
            if (noticeText != null) noticeText.text = "";
            RefreshAll();
        }

        private void SelectRow(int index)
        {
            _hasSelected = true;
            _selectedIndex = index;
            if (noticeText != null) noticeText.text = "";
            RefreshAll();
        }

        public void Transact()
        {
            var session = UIKitSession.Instance;
            if (session == null) return;
            var list = GetCurrentList();
            if (list.Count == 0) return;
            int idx = Mathf.Clamp(_selectedIndex, 0, list.Count - 1);
            var item = list[idx];

            string msg;
            if (_buyMode)
                session.TryBuyItem(item, out msg);
            else
                session.TrySellItem(item, out msg);

            if (noticeText != null) noticeText.text = msg;
            RefreshAll();
        }

        private List<UIKitItemData> GetCurrentList()
        {
            if (UIKitSession.Instance == null) return EmptyList;
            return _buyMode ? UIKitSession.Instance.shopStock : UIKitSession.Instance.sellableItems;
        }

        private void RefreshAll()
        {
            var session = UIKitSession.Instance;
            if (session == null) return;

            if (balanceHeaderText != null)
                balanceHeaderText.text = $"{session.aurumBalance} AURUM";

            UpdateTabFX(buyTabButton, _buyMode);
            UpdateTabFX(sellTabButton, !_buyMode);

            var list = GetCurrentList();
            for (int i = 0; i < rowButtons.Count; i++)
            {
                bool has = i < list.Count;
                if (rowButtons[i] != null) rowButtons[i].gameObject.SetActive(has);
                if (!has) continue;

                var item = list[i];
                int price = _buyMode ? item.price : Mathf.FloorToInt(item.price * session.sellPriceMultiplier);
                int count = _buyMode ? item.stock : item.quantity;
                bool isSel = _hasSelected && i == _selectedIndex;
                bool insufficient = _buyMode && session.aurumBalance < price;

                if (rowButtons[i] != null)
                {
                    var fx = rowButtons[i].GetComponent<UIKitButtonFX>();
                    if (fx != null)
                    {
                        fx.SetActiveColors(UIKitPalette.ChampagneStam, UIKitPalette.ChampagneBright, UIKitPalette.Obsidian);
                        fx.SetSelected(isSel);
                    }
                    else if (i < rowBorders.Count && rowBorders[i] != null)
                    {
                        rowBorders[i].color = isSel ? UIKitPalette.ChampagneBright : UIKitPalette.HairlineBronze;
                    }
                }
                if (i < rowIcons.Count && rowIcons[i] != null)
                {
                    rowIcons[i].sprite = item.cachedSprite;
                    rowIcons[i].enabled = item.cachedSprite != null;
                    rowIcons[i].preserveAspect = true;
                }
                if (i < rowTitleTexts.Count && rowTitleTexts[i] != null)
                {
                    rowTitleTexts[i].text = item.name;
                    rowTitleTexts[i].color = isSel ? UIKitPalette.Obsidian : UIKitPalette.Ivory;
                }
                if (i < rowMetaTexts.Count && rowMetaTexts[i] != null)
                {
                    rowMetaTexts[i].text = $"{item.category} · Estoque: {count}";
                    rowMetaTexts[i].color = isSel ? new Color(0.24f, 0.19f, 0.13f, 0.9f) : UIKitPalette.Sand;
                }
                if (i < rowPriceTexts.Count && rowPriceTexts[i] != null)
                {
                    rowPriceTexts[i].text = price.ToString();
                    if (insufficient)
                        rowPriceTexts[i].color = isSel ? UIKitPalette.Ruby : UIKitPalette.RubyHighlight;
                    else
                        rowPriceTexts[i].color = isSel ? UIKitPalette.Obsidian : UIKitPalette.Champagne;
                }
            }

            if (list.Count > 0)
            {
                _selectedIndex = Mathf.Clamp(_selectedIndex, 0, list.Count - 1);
                var sel = list[_selectedIndex];
                int unitPrice = _buyMode ? sel.price : Mathf.FloorToInt(sel.price * session.sellPriceMultiplier);
                int afterBalance = _buyMode ? session.aurumBalance - unitPrice : session.aurumBalance + unitPrice;
                bool canTransact = _buyMode
                    ? (session.aurumBalance >= unitPrice && sel.stock > 0)
                    : (sel.quantity > 0);

                if (inspectorIcon != null)
                {
                    inspectorIcon.sprite = sel.cachedSprite;
                    inspectorIcon.enabled = sel.cachedSprite != null;
                    inspectorIcon.preserveAspect = true;
                }
                if (inspectorNameText != null) inspectorNameText.text = sel.name;
                if (inspectorMetaText != null) inspectorMetaText.text = $"{sel.category} · {sel.rarity}";
                if (inspectorDescText != null) inspectorDescText.text = sel.description;
                if (balanceAfterText != null)
                {
                    balanceAfterText.text = $"{afterBalance} Aurum";
                    balanceAfterText.color = afterBalance < 0 ? UIKitPalette.RubyHighlight : UIKitPalette.Champagne;
                }
                if (transactButton != null) transactButton.interactable = canTransact;
                if (transactButtonLabel != null)
                    transactButtonLabel.text = _buyMode ? $"Comprar ({unitPrice} Aurum)" : $"Vender ({unitPrice} Aurum)";
            }
            else
            {
                if (transactButton != null) transactButton.interactable = false;
                if (transactButtonLabel != null) transactButtonLabel.text = _buyMode ? "Sem Estoque" : "Sem Itens";
                if (balanceAfterText != null) balanceAfterText.text = $"{session.aurumBalance} Aurum";
            }
        }

        private static void UpdateTabFX(Button btn, bool active)
        {
            if (btn == null) return;
            var fx = btn.GetComponent<UIKitButtonFX>();
            if (fx != null) fx.SetSelected(active);
        }
    }
}
