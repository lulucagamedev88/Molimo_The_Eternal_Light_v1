using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace MolimoByLulucaGameDev
{
    /// <summary>
    /// 06. Inventário (Split 7:5 — grelha 5×4 à esquerda, inspetor tático à direita).
    /// Abas Todos/Armas/Escudos/Armaduras/Relíquias/Consumíveis, saldo em Aurum e ações Equipar/Usar/Detalhes/Descartar.
    /// </summary>
    public class UIKitInventoryController : MonoBehaviour
    {
        private static readonly string[] Categories =
        {
            "Todos", "Armas", "Escudos", "Armaduras", "Relíquias", "Consumíveis"
        };

        [Header("Dados")]
        public UIKitAssetCatalog catalog;

        [Header("Cabeçalho & Abas")]
        public TextMeshProUGUI aurumText;
        public TextMeshProUGUI slotsCountText;
        public Button[] categoryButtons = new Button[6];

        [Header("Grelha 5×4 (20 Espaços)")]
        public List<Button> slotButtons = new List<Button>();
        public List<Image> slotBorderImages = new List<Image>();
        public List<Image> slotIconImages = new List<Image>();
        public List<TextMeshProUGUI> slotQtyTexts = new List<TextMeshProUGUI>();
        public List<TextMeshProUGUI> slotEmptyDiamonds = new List<TextMeshProUGUI>();
        public List<Graphic> slotEmptyMarkers = new List<Graphic>();

        [Header("Inspetor Lateral")]
        public Image inspectorIcon;
        public TextMeshProUGUI inspectorNameText;
        public TextMeshProUGUI inspectorMetaText;
        public TextMeshProUGUI inspectorValueText;
        public TextMeshProUGUI inspectorDescText;
        public TextMeshProUGUI inspectorStatsText;
        public Button primaryActionButton;
        public TextMeshProUGUI primaryActionLabel;
        public Button detailsButton;
        public Button discardButton;
        public TextMeshProUGUI feedbackText;

        private readonly List<UIKitItemData> _filtered = new List<UIKitItemData>();
        private readonly StringBuilder _statsSb = new StringBuilder(160);
        private List<UIKitItemData> _allItems = new List<UIKitItemData>();
        private string _activeCategory = "Todos";
        private string _selectedId;
        private bool _hasSelected;

        private void Start()
        {
            if (UIKitSession.Instance != null)
            {
                UIKitSession.Instance.EnsureDatabaseLoaded();
                _allItems = UIKitSession.Instance.inventoryItems;
                UIKitSession.Instance.OnSessionChanged += RefreshHeader;
            }
            else if (catalog != null)
            {
                _allItems = catalog.LoadItems().items;
            }

            if (_allItems.Count > 0)
                _selectedId = _allItems[0].id;

            for (int i = 0; i < categoryButtons.Length && i < Categories.Length; i++)
            {
                string cat = Categories[i];
                if (categoryButtons[i] != null)
                    categoryButtons[i].onClick.AddListener(() => SelectCategory(cat));
            }

            for (int i = 0; i < slotButtons.Count; i++)
            {
                int idx = i;
                if (slotButtons[i] != null)
                    slotButtons[i].onClick.AddListener(() => SelectSlot(idx));
            }

            if (primaryActionButton != null) primaryActionButton.onClick.AddListener(OnPrimaryAction);
            if (detailsButton != null) detailsButton.onClick.AddListener(() => OnDetails(false));
            if (discardButton != null) discardButton.onClick.AddListener(() => OnDiscard(false));

            RebuildFiltered();
            RefreshAll();
        }

        private void OnDestroy()
        {
            if (UIKitSession.Instance != null)
                UIKitSession.Instance.OnSessionChanged -= RefreshHeader;
        }

        private void Update()
        {
            if (UIKitSession.Instance != null && UIKitSession.Instance.IsPauseMenuOpen) return;

            if (Gamepad.current != null)
            {
                if (Gamepad.current.leftShoulder.wasPressedThisFrame) { UIKitAudioManager.PlaySafe(UIKitSoundId.TabSwitch); StepCategory(-1); }
                if (Gamepad.current.rightShoulder.wasPressedThisFrame) { UIKitAudioManager.PlaySafe(UIKitSoundId.TabSwitch); StepCategory(1); }
                if (Gamepad.current.buttonNorth.wasPressedThisFrame) OnDetails(true);
                if (Gamepad.current.buttonWest.wasPressedThisFrame) OnDiscard(true);
            }
            if (Keyboard.current != null)
            {
                if (Keyboard.current.yKey.wasPressedThisFrame) OnDetails(true);
                if (Keyboard.current.xKey.wasPressedThisFrame) OnDiscard(true);
            }
        }

        public void SelectCategory(string category)
        {
            _activeCategory = category;
            RebuildFiltered();
            RefreshAll();
        }

        private void StepCategory(int step)
        {
            int idx = System.Array.IndexOf(Categories, _activeCategory);
            if (idx < 0) idx = 0;
            SelectCategory(Categories[(idx + step + Categories.Length) % Categories.Length]);
        }

        private void RebuildFiltered()
        {
            _filtered.Clear();
            for (int i = 0; i < _allItems.Count; i++)
            {
                if (_activeCategory == "Todos" || _allItems[i].category == _activeCategory)
                    _filtered.Add(_allItems[i]);
            }
        }

        private void SelectSlot(int index)
        {
            if (index < 0 || index >= _filtered.Count) return;
            _hasSelected = true;
            _selectedId = _filtered[index].id;
            if (feedbackText != null) feedbackText.text = "";
            RefreshAll();
        }

        private UIKitItemData GetSelectedItem()
        {
            for (int i = 0; i < _filtered.Count; i++)
                if (_filtered[i].id == _selectedId) return _filtered[i];
            if (_filtered.Count > 0) return _filtered[0];
            if (_allItems.Count > 0) return _allItems[0];
            return null;
        }

        private void OnPrimaryAction()
        {
            var sel = GetSelectedItem();
            if (sel == null) return;
            if (feedbackText != null)
            {
                feedbackText.text = sel.category == "Consumíveis"
                    ? $"Consumido: {sel.name}"
                    : $"Equipado: {sel.name}";
            }
            if (UIKitSession.Instance != null && !string.IsNullOrEmpty(sel.equipSlot))
                UIKitSession.Instance.SetEquippedItem(sel.equipSlot, sel.id);
        }

        private void OnDetails(bool playSound)
        {
            var sel = GetSelectedItem();
            if (sel == null) return;
            if (playSound) UIKitAudioManager.PlaySafe(UIKitSoundId.Select);
            _hasSelected = true;
            if (feedbackText != null) feedbackText.text = $"Inspecionado: {sel.name}";
            RefreshAll();
        }

        private void OnDiscard(bool playSound)
        {
            var sel = GetSelectedItem();
            if (sel == null) return;
            if (playSound) UIKitAudioManager.PlaySafe(UIKitSoundId.Exit);
            _hasSelected = true;
            if (feedbackText != null) feedbackText.text = $"Marcado para descarte: {sel.name}";
            RefreshAll();
        }

        private void RefreshHeader()
        {
            int aurum = UIKitSession.Instance != null ? UIKitSession.Instance.aurumBalance : 1450;
            if (aurumText != null) aurumText.text = $"{aurum:N0} AURUM".Replace(",", ".");
            if (slotsCountText != null) slotsCountText.text = $"{_allItems.Count} / 20 espaços";
        }

        private void RefreshAll()
        {
            RefreshHeader();

            for (int i = 0; i < categoryButtons.Length && i < Categories.Length; i++)
            {
                if (categoryButtons[i] == null) continue;
                var fx = categoryButtons[i].GetComponent<UIKitButtonFX>();
                if (fx != null) fx.SetSelected(Categories[i] == _activeCategory);
            }

            var sel = GetSelectedItem();

            for (int i = 0; i < slotButtons.Count; i++)
            {
                bool hasItem = i < _filtered.Count;
                UIKitItemData item = hasItem ? _filtered[i] : null;
                bool isSel = hasItem && _hasSelected && sel != null && item.id == sel.id;

                if (slotButtons[i] != null)
                {
                    slotButtons[i].interactable = hasItem;
                    var fx = slotButtons[i].GetComponent<UIKitButtonFX>();
                    Color baseBorder = hasItem
                        ? (item.rarity == "Sagrado"
                            ? new Color(0.902f, 0.827f, 0.639f, 0.78f)
                            : (item.rarity == "Nobre"
                                ? new Color(0.784f, 0.635f, 0.353f, 0.68f)
                                : new Color(0.651f, 0.525f, 0.314f, 0.55f)))
                        : new Color(0.478f, 0.369f, 0.231f, 0.30f);
                    if (fx != null)
                    {
                        if (hasItem)
                        {
                            Color stoneHover = new Color(0.184f, 0.149f, 0.114f, 1f);
                            Color borderHover = new Color(0.784f, 0.635f, 0.353f, 0.82f);
                            fx.SetColors(UIKitPalette.Stone, stoneHover, baseBorder, borderHover, UIKitPalette.Ivory, UIKitPalette.Ivory);
                        }
                        else
                        {
                            Color emptyBg = new Color(0.078f, 0.067f, 0.055f, 0.62f);
                            fx.SetColors(emptyBg, emptyBg, baseBorder, baseBorder, UIKitPalette.SandMuted, UIKitPalette.SandMuted);
                        }
                        fx.SetSelected(isSel);
                    }
                    else if (i < slotBorderImages.Count && slotBorderImages[i] != null)
                    {
                        slotBorderImages[i].color = isSel ? new Color(0.847f, 0.753f, 0.541f, 1f) : baseBorder;
                    }
                }
                if (i < slotIconImages.Count && slotIconImages[i] != null)
                {
                    slotIconImages[i].enabled = hasItem && item.cachedSprite != null;
                    slotIconImages[i].sprite = hasItem ? item.cachedSprite : null;
                    slotIconImages[i].preserveAspect = true;
                }
                if (i < slotQtyTexts.Count && slotQtyTexts[i] != null)
                {
                    slotQtyTexts[i].text = hasItem && item.quantity > 1 ? item.quantity.ToString() : "";
                    slotQtyTexts[i].color = UIKitPalette.Ivory;
                }
                if (i < slotEmptyDiamonds.Count && slotEmptyDiamonds[i] != null)
                {
                    slotEmptyDiamonds[i].gameObject.SetActive(!hasItem);
                }
                if (i < slotEmptyMarkers.Count && slotEmptyMarkers[i] != null)
                {
                    slotEmptyMarkers[i].gameObject.SetActive(!hasItem);
                }
            }

            if (sel != null)
            {
                if (inspectorIcon != null)
                {
                    inspectorIcon.sprite = sel.cachedSprite;
                    inspectorIcon.enabled = sel.cachedSprite != null;
                    inspectorIcon.preserveAspect = true;
                }
                if (inspectorNameText != null) inspectorNameText.text = sel.name;
                if (inspectorMetaText != null) inspectorMetaText.text = $"{sel.category} · {sel.rarity}";
                if (inspectorValueText != null) inspectorValueText.text = $"Valor: {sel.price} Aurum";
                if (inspectorDescText != null) inspectorDescText.text = sel.description;
                if (inspectorStatsText != null)
                {
                    _statsSb.Clear();
                    if (sel.stats != null)
                    {
                        for (int i = 0; i < sel.stats.Count; i++)
                            _statsSb.Append(sel.stats[i].label).Append(":   <color=#EFE3C8>").Append(sel.stats[i].value).AppendLine("</color>");
                    }
                    inspectorStatsText.text = _statsSb.ToString();
                }
                if (primaryActionLabel != null)
                    primaryActionLabel.text = sel.category == "Consumíveis" ? "Usar Item" : "Equipar";
            }
        }
    }
}
