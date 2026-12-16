using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MolimoByLulucaGameDev
{
    [Serializable]
    public class ShopStockEntry
    {
        public MolimoItemSO item;
        public int stock;
    }

    /// <summary>
    /// Controlador modular da Loja (Comprar / Vender, saldo de Aurum, confirmação e mensagens de retorno).
    /// </summary>
    public class MolimoShopController : MonoBehaviour
    {
        [Header("Dependências")]
        [SerializeField] private MolimoUIManager uiManager;
        [SerializeField] private MolimoInventoryController inventoryController;
        [SerializeField] private MolimoConfirmationModal confirmationModal;

        [Header("Controlo de Modo & Saldo")]
        [SerializeField] private Button buyModeButton;
        [SerializeField] private Button sellModeButton;
        [SerializeField] private Image buyModeBg;
        [SerializeField] private Image sellModeBg;
        [SerializeField] private TMP_Text buyModeLabel;
        [SerializeField] private TMP_Text sellModeLabel;
        [SerializeField] private Sprite activeTabSprite;
        [SerializeField] private Sprite inactiveTabSprite;
        [SerializeField] private TMP_Text balanceText;

        [Header("Lista de Produtos")]
        [SerializeField] private Transform listContainer;
        [SerializeField] private MolimoShopRowView rowTemplate;
        [SerializeField] private GameObject emptyListMessage;

        [Header("Inspetor de Transação")]
        [SerializeField] private Image selectedIcon;
        [SerializeField] private TMP_Text selectedNameText;
        [SerializeField] private TMP_Text selectedMetaText;
        [SerializeField] private TMP_Text selectedDescriptionText;
        [SerializeField] private TMP_Text unitPriceLabelText;
        [SerializeField] private TMP_Text unitPriceValueText;
        [SerializeField] private TMP_Text projectedBalanceText;
        [SerializeField] private Button transactionButton;
        [SerializeField] private TMP_Text transactionButtonLabel;
        [SerializeField] private TMP_Text feedbackText;

        private readonly List<ShopStockEntry> _merchantStock = new List<ShopStockEntry>();
        private readonly List<MolimoShopRowView> _spawnedRows = new List<MolimoShopRowView>();

        private ShopTransactionMode _mode = ShopTransactionMode.Comprar;
        private string _selectedItemId;

        private void Awake()
        {
            if (buyModeButton != null) buyModeButton.onClick.AddListener(() => SetMode(ShopTransactionMode.Comprar));
            if (sellModeButton != null) sellModeButton.onClick.AddListener(() => SetMode(ShopTransactionMode.Vender));
            if (transactionButton != null) transactionButton.onClick.AddListener(RequestTransaction);
        }

        private void OnEnable()
        {
            if (uiManager != null) uiManager.OnAurumChanged += HandleAurumChanged;
            if (inventoryController != null) inventoryController.OnInventoryChanged += RefreshUI;
            RefreshUI();
        }

        private void OnDisable()
        {
            if (uiManager != null) uiManager.OnAurumChanged -= HandleAurumChanged;
            if (inventoryController != null) inventoryController.OnInventoryChanged -= RefreshUI;
        }

        public void LoadFromSeeds(IReadOnlyList<DemoShopSeed> seeds)
        {
            _merchantStock.Clear();
            if (seeds != null)
            {
                for (int i = 0; i < seeds.Count; i++)
                {
                    if (seeds[i].item != null)
                    {
                        _merchantStock.Add(new ShopStockEntry
                        {
                            item = seeds[i].item,
                            stock = seeds[i].stock
                        });
                    }
                }
            }

            _selectedItemId = _merchantStock.Count > 0 ? _merchantStock[0].item.ItemId : null;
            RefreshUI();
        }

        public void SetMode(ShopTransactionMode newMode)
        {
            _mode = newMode;
            _selectedItemId = null;
            ShowFeedback(string.Empty, isError: false);
            RefreshUI();
        }

        public void RefreshUI()
        {
            int balance = uiManager != null ? uiManager.AurumBalance : 0;
            if (balanceText != null)
            {
                balanceText.text = balance.ToString("N0");
            }

            UpdateModeTabVisuals();
            RebuildRows(balance);
            RefreshInspector(balance);
        }

        private void UpdateModeTabVisuals()
        {
            bool isBuy = _mode == ShopTransactionMode.Comprar;

            if (buyModeBg != null) buyModeBg.sprite = isBuy ? activeTabSprite : inactiveTabSprite;
            if (sellModeBg != null) sellModeBg.sprite = !isBuy ? activeTabSprite : inactiveTabSprite;
            if (buyModeLabel != null) buyModeLabel.color = isBuy ? MolimoPalette.ObsidianVoid : MolimoPalette.AgedParchment;
            if (sellModeLabel != null) sellModeLabel.color = !isBuy ? MolimoPalette.ObsidianVoid : MolimoPalette.AgedParchment;
        }

        private void RebuildRows(int balance)
        {
            for (int i = 0; i < _spawnedRows.Count; i++)
            {
                if (_spawnedRows[i] != null) Destroy(_spawnedRows[i].gameObject);
            }
            _spawnedRows.Clear();

            if (listContainer == null || rowTemplate == null) return;

            if (_mode == ShopTransactionMode.Comprar)
            {
                if (string.IsNullOrEmpty(_selectedItemId) && _merchantStock.Count > 0)
                {
                    _selectedItemId = _merchantStock[0].item.ItemId;
                }

                for (int i = 0; i < _merchantStock.Count; i++)
                {
                    ShopStockEntry entry = _merchantStock[i];
                    if (entry.item == null) continue;

                    MolimoShopRowView row = Instantiate(rowTemplate, listContainer);
                    row.gameObject.SetActive(true);
                    bool selected = entry.item.ItemId == _selectedItemId;
                    bool affordable = balance >= entry.item.Price;

                    row.Bind(entry.item, entry.item.Price, entry.stock, selected, affordable, SelectItem);
                    _spawnedRows.Add(row);
                }
            }
            else
            {
                IReadOnlyList<InventoryEntry> bag = inventoryController != null ? inventoryController.Entries : Array.Empty<InventoryEntry>();
                if (string.IsNullOrEmpty(_selectedItemId) && bag.Count > 0)
                {
                    _selectedItemId = bag[0].item.ItemId;
                }

                for (int i = 0; i < bag.Count; i++)
                {
                    InventoryEntry entry = bag[i];
                    if (entry.item == null) continue;

                    MolimoShopRowView row = Instantiate(rowTemplate, listContainer);
                    row.gameObject.SetActive(true);
                    bool selected = entry.item.ItemId == _selectedItemId;

                    row.Bind(entry.item, entry.item.SellPrice, entry.quantity, selected, true, SelectItem);
                    _spawnedRows.Add(row);
                }
            }

            if (emptyListMessage != null)
            {
                emptyListMessage.SetActive(_spawnedRows.Count == 0);
            }
        }

        private void RefreshInspector(int balance)
        {
            MolimoItemSO item = ResolveSelectedItem(out int availableCount);
            bool hasItem = item != null;

            if (selectedIcon != null)
            {
                selectedIcon.sprite = hasItem ? item.Icon : null;
                selectedIcon.enabled = hasItem && item.Icon != null;
            }

            if (!hasItem)
            {
                if (selectedNameText != null) selectedNameText.text = "Selecione um Produto";
                if (selectedMetaText != null) selectedMetaText.text = string.Empty;
                if (selectedDescriptionText != null) selectedDescriptionText.text = "Escolha um artigo na lista ao lado.";
                if (unitPriceValueText != null) unitPriceValueText.text = "0 Aurum";
                if (projectedBalanceText != null) projectedBalanceText.text = $"{balance:N0} Aurum";
                if (transactionButton != null) transactionButton.interactable = false;
                return;
            }

            bool isBuy = _mode == ShopTransactionMode.Comprar;
            int unitPrice = isBuy ? item.Price : item.SellPrice;
            bool canAfford = !isBuy || balance >= unitPrice;
            bool hasStock = availableCount > 0;
            int projected = isBuy ? balance - unitPrice : balance + unitPrice;

            if (selectedNameText != null) selectedNameText.text = item.DisplayName;
            if (selectedMetaText != null)
            {
                selectedMetaText.text = $"{MolimoPalette.GetRarityLabel(item.Rarity)} · {MolimoPalette.GetCategoryLabel(item.Category)}";
                selectedMetaText.color = MolimoPalette.GetRarityAccent(item.Rarity);
            }
            if (selectedDescriptionText != null) selectedDescriptionText.text = item.Description;
            if (unitPriceLabelText != null) unitPriceLabelText.text = isBuy ? "Preço de Compra" : "Valor de Retorno";
            if (unitPriceValueText != null) unitPriceValueText.text = $"{unitPrice} Aurum";
            if (projectedBalanceText != null) projectedBalanceText.text = $"{Mathf.Max(0, projected):N0} Aurum";

            if (transactionButton != null)
            {
                transactionButton.interactable = canAfford && hasStock;
            }

            if (transactionButtonLabel != null)
            {
                if (!hasStock)
                    transactionButtonLabel.text = "Esgotado";
                else if (!canAfford)
                    transactionButtonLabel.text = "Aurum Insuficiente";
                else
                    transactionButtonLabel.text = isBuy ? $"Comprar por {unitPrice}" : $"Vender por {unitPrice}";
            }
        }

        private void SelectItem(string itemId)
        {
            _selectedItemId = itemId;
            ShowFeedback(string.Empty, isError: false);
            RefreshUI();
        }

        private void RequestTransaction()
        {
            MolimoItemSO item = ResolveSelectedItem(out int availableCount);
            if (item == null || availableCount <= 0)
            {
                ShowFeedback("Artigo indisponível para operação.", isError: true);
                return;
            }

            bool isBuy = _mode == ShopTransactionMode.Comprar;
            int price = isBuy ? item.Price : item.SellPrice;
            int balance = uiManager != null ? uiManager.AurumBalance : 0;

            if (isBuy && balance < price)
            {
                ShowFeedback("Saldo de Aurum insuficiente.", isError: true);
                return;
            }

            string title = isBuy ? "Confirmar Aquisição" : "Confirmar Venda";
            string verb = isBuy ? "adquirir" : "vender";
            string msg = $"Deseja {verb} {item.DisplayName} por {price} Aurum?";

            if (confirmationModal != null)
            {
                confirmationModal.Show(title, msg, item.Icon, () => ExecuteTransaction(item, price, isBuy));
            }
            else
            {
                ExecuteTransaction(item, price, isBuy);
            }
        }

        private void ExecuteTransaction(MolimoItemSO item, int price, bool isBuy)
        {
            if (isBuy)
            {
                if (uiManager == null || !uiManager.TrySpendAurum(price))
                {
                    ShowFeedback("Falha ao debitar Aurum.", isError: true);
                    return;
                }

                if (inventoryController != null && !inventoryController.AddItem(item, 1))
                {
                    uiManager.AddAurum(price);
                    ShowFeedback("Mochila cheia: não foi possível guardar o item.", isError: true);
                    return;
                }

                ShopStockEntry stockEntry = _merchantStock.Find(s => s.item == item);
                if (stockEntry != null)
                {
                    stockEntry.stock = Mathf.Max(0, stockEntry.stock - 1);
                }

                ShowFeedback($"Adquirido: {item.DisplayName} (-{price} Aurum)", isError: false);
            }
            else
            {
                if (inventoryController == null || !inventoryController.RemoveItem(item, 1))
                {
                    ShowFeedback("Item não encontrado na mochila.", isError: true);
                    return;
                }

                uiManager?.AddAurum(price);
                ShowFeedback($"Vendido: {item.DisplayName} (+{price} Aurum)", isError: false);
            }

            RefreshUI();
        }

        private MolimoItemSO ResolveSelectedItem(out int availableCount)
        {
            availableCount = 0;

            if (_mode == ShopTransactionMode.Comprar)
            {
                ShopStockEntry entry = _merchantStock.Find(e => e.item != null && e.item.ItemId == _selectedItemId);
                if (entry == null && _merchantStock.Count > 0) entry = _merchantStock[0];
                if (entry == null) return null;

                availableCount = entry.stock;
                return entry.item;
            }
            else
            {
                if (inventoryController == null) return null;
                IReadOnlyList<InventoryEntry> bag = inventoryController.Entries;
                for (int i = 0; i < bag.Count; i++)
                {
                    if (bag[i].item != null && bag[i].item.ItemId == _selectedItemId)
                    {
                        availableCount = bag[i].quantity;
                        return bag[i].item;
                    }
                }
                if (bag.Count > 0 && bag[0].item != null)
                {
                    availableCount = bag[0].quantity;
                    return bag[0].item;
                }
                return null;
            }
        }

        private void ShowFeedback(string message, bool isError)
        {
            if (feedbackText == null) return;
            feedbackText.gameObject.SetActive(!string.IsNullOrEmpty(message));
            feedbackText.text = message;
            feedbackText.color = isError ? MolimoPalette.CriticalAlert : MolimoPalette.GuardianSage;
        }

        private void HandleAurumChanged(int newBalance)
        {
            RefreshUI();
        }
    }
}
