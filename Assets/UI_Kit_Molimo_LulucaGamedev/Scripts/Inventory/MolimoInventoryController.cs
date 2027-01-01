using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MolimoByLulucaGameDev
{
    [Serializable]
    public class InventoryEntry
    {
        public MolimoItemSO item;
        public int quantity;
    }

    [Serializable]
    public struct CategoryTabBinding
    {
        public ItemCategory category;
        public Button button;
        public Image background;
        public TMP_Text label;
    }

    /// <summary>
    /// Controlador modular do Inventário (20 slots, filtros por categoria, seleção e gestão de itens).
    /// </summary>
    public class MolimoInventoryController : MonoBehaviour
    {
        [Header("Configuração da Grelha")]
        [SerializeField] private int totalSlots = 20;
        [SerializeField] private List<MolimoInventorySlotView> slotViews = new List<MolimoInventorySlotView>();
        [SerializeField] private TMP_Text capacityText;
        [SerializeField] private TMP_Text aurumText;

        [Header("Filtros & Inspetor")]
        [SerializeField] private List<CategoryTabBinding> categoryTabs = new List<CategoryTabBinding>();
        [SerializeField] private Sprite activeTabSprite;
        [SerializeField] private Sprite inactiveTabSprite;
        [SerializeField] private MolimoItemInspectorView inspectorView;
        [SerializeField] private MolimoConfirmationModal confirmationModal;
        [SerializeField] private MolimoTooltipController tooltipController;

        private readonly List<InventoryEntry> _entries = new List<InventoryEntry>();
        private readonly List<InventoryEntry> _filtered = new List<InventoryEntry>();
        private ItemCategory _activeCategory = ItemCategory.Todos;
        private string _selectedItemId;

        public IReadOnlyList<InventoryEntry> Entries => _entries;

        public event Action<MolimoItemSO> OnItemEquipRequested;
        public event Action<MolimoItemSO> OnItemConsumed;
        public event Action OnInventoryChanged;

        private void Awake()
        {
            for (int i = 0; i < categoryTabs.Count; i++)
            {
                ItemCategory cat = categoryTabs[i].category;
                if (categoryTabs[i].button != null)
                {
                    categoryTabs[i].button.onClick.AddListener(() => SetCategory(cat));
                }
            }

            if (inspectorView != null)
            {
                inspectorView.OnPrimaryActionClicked += HandlePrimaryAction;
                inspectorView.OnInspectActionClicked += HandleInspectAction;
                inspectorView.OnDiscardActionClicked += HandleDiscardRequested;
                inspectorView.ShowFeedback(string.Empty);
            }
        }

        private void OnDestroy()
        {
            if (inspectorView != null)
            {
                inspectorView.OnPrimaryActionClicked -= HandlePrimaryAction;
                inspectorView.OnInspectActionClicked -= HandleInspectAction;
                inspectorView.OnDiscardActionClicked -= HandleDiscardRequested;
            }
        }

        public void LoadFromSeeds(IReadOnlyList<DemoInventorySeed> seeds)
        {
            _entries.Clear();
            if (seeds != null)
            {
                for (int i = 0; i < seeds.Count; i++)
                {
                    if (seeds[i].item != null && seeds[i].quantity > 0)
                    {
                        _entries.Add(new InventoryEntry
                        {
                            item = seeds[i].item,
                            quantity = seeds[i].quantity
                        });
                    }
                }
            }

            _selectedItemId = _entries.Count > 0 ? _entries[0].item.ItemId : null;
            RefreshUI();
        }

        public void CycleCategory(int delta)
        {
            if (categoryTabs == null || categoryTabs.Count == 0) return;
            int idx = categoryTabs.FindIndex(t => t.category == _activeCategory);
            if (idx < 0) idx = 0;
            int next = (idx + delta + categoryTabs.Count) % categoryTabs.Count;
            SetCategory(categoryTabs[next].category);
        }

        public void SetCategory(ItemCategory category)
        {
            _activeCategory = category;
            RebuildFilteredList();

            if (_filtered.Count > 0)
            {
                bool currentStillVisible = _filtered.Exists(e => e.item.ItemId == _selectedItemId);
                if (!currentStillVisible)
                {
                    _selectedItemId = _filtered[0].item.ItemId;
                }
            }

            RefreshUI();
        }

        public void SetAurumDisplay(int aurum)
        {
            if (aurumText != null)
            {
                aurumText.text = $"{aurum:N0} Aurum";
            }
        }

        public bool AddItem(MolimoItemSO item, int amount = 1)
        {
            if (item == null || amount <= 0) return false;

            if (item.MaxStack > 1)
            {
                InventoryEntry existing = _entries.Find(e => e.item == item && e.quantity < item.MaxStack);
                if (existing != null)
                {
                    existing.quantity = Mathf.Min(item.MaxStack, existing.quantity + amount);
                    RefreshUI();
                    OnInventoryChanged?.Invoke();
                    return true;
                }
            }

            if (_entries.Count >= totalSlots) return false;

            _entries.Add(new InventoryEntry { item = item, quantity = amount });
            if (string.IsNullOrEmpty(_selectedItemId))
            {
                _selectedItemId = item.ItemId;
            }

            RefreshUI();
            OnInventoryChanged?.Invoke();
            return true;
        }

        public bool RemoveItem(MolimoItemSO item, int amount = 1)
        {
            if (item == null || amount <= 0) return false;

            int index = _entries.FindIndex(e => e.item == item);
            if (index < 0) return false;

            _entries[index].quantity -= amount;
            if (_entries[index].quantity <= 0)
            {
                _entries.RemoveAt(index);
            }

            RefreshUI();
            OnInventoryChanged?.Invoke();
            return true;
        }

        public List<MolimoItemSO> GetItemsForSlot(EquipmentSlotType slotType)
        {
            List<MolimoItemSO> result = new List<MolimoItemSO>();
            for (int i = 0; i < _entries.Count; i++)
            {
                if (_entries[i].item != null && _entries[i].item.EquipSlot == slotType)
                {
                    result.Add(_entries[i].item);
                }
            }
            return result;
        }

        public void RefreshUI()
        {
            RebuildFilteredList();
            UpdateTabVisuals();

            if (capacityText != null)
            {
                capacityText.text = $"Capacidade: {_entries.Count} / {totalSlots} espaços";
            }

            MolimoItemSO selectedItem = null;
            for (int i = 0; i < slotViews.Count; i++)
            {
                MolimoInventorySlotView slot = slotViews[i];
                if (slot == null) continue;

                if (i < _filtered.Count)
                {
                    InventoryEntry entry = _filtered[i];
                    bool isSelected = entry.item.ItemId == _selectedItemId;
                    if (isSelected) selectedItem = entry.item;

                    slot.Bind(i, entry.item, entry.quantity, isSelected, HandleSlotClicked, tooltipController);
                }
                else
                {
                    slot.Bind(i, null, 0, false, null, null);
                }
            }

            if (selectedItem == null && _filtered.Count > 0)
            {
                selectedItem = _filtered[0].item;
                _selectedItemId = selectedItem.ItemId;
            }

            if (inspectorView != null)
            {
                inspectorView.ShowItem(selectedItem);
            }
        }

        private void RebuildFilteredList()
        {
            _filtered.Clear();
            for (int i = 0; i < _entries.Count; i++)
            {
                InventoryEntry entry = _entries[i];
                if (entry.item == null) continue;
                if (_activeCategory == ItemCategory.Todos || entry.item.Category == _activeCategory)
                {
                    _filtered.Add(entry);
                }
            }
        }

        private void UpdateTabVisuals()
        {
            for (int i = 0; i < categoryTabs.Count; i++)
            {
                CategoryTabBinding tab = categoryTabs[i];
                bool active = tab.category == _activeCategory;
                if (tab.background != null)
                {
                    tab.background.sprite = active ? activeTabSprite : inactiveTabSprite;
                }
                if (tab.label != null)
                {
                    tab.label.color = active ? MolimoPalette.ObsidianVoid : MolimoPalette.AgedParchment;
                }
            }
        }

        private void HandleSlotClicked(int index)
        {
            if (index < 0 || index >= _filtered.Count) return;
            _selectedItemId = _filtered[index].item.ItemId;
            if (inspectorView != null) inspectorView.ShowFeedback(string.Empty);
            RefreshUI();
        }

        private void HandlePrimaryAction(MolimoItemSO item)
        {
            if (item == null) return;

            if (item.IsConsumable)
            {
                if (RemoveItem(item, 1))
                {
                    inspectorView?.ShowFeedback($"Consumido: {item.DisplayName}");
                    OnItemConsumed?.Invoke(item);
                }
            }
            else if (item.EquipSlot != EquipmentSlotType.None)
            {
                inspectorView?.ShowFeedback($"Equipado: {item.DisplayName}");
                OnItemEquipRequested?.Invoke(item);
            }
        }

        private void HandleInspectAction(MolimoItemSO item)
        {
            if (item == null) return;
            inspectorView?.ShowFeedback($"Inspecionado: {item.DisplayName}");
        }

        private void HandleDiscardRequested(MolimoItemSO item)
        {
            if (item == null) return;

            if (confirmationModal != null)
            {
                confirmationModal.Show(
                    "Confirmar Descarte",
                    $"Deseja descartar uma unidade de {item.DisplayName}?",
                    item.Icon,
                    () =>
                    {
                        if (RemoveItem(item, 1))
                        {
                            inspectorView?.ShowFeedback($"Descartado: {item.DisplayName}");
                        }
                    },
                    null,
                    "Descartar"
                );
            }
            else if (RemoveItem(item, 1))
            {
                inspectorView?.ShowFeedback($"Descartado: {item.DisplayName}");
            }
        }
    }
}
