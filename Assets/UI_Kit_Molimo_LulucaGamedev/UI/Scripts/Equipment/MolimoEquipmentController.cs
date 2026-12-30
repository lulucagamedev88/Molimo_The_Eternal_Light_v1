using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MolimoByLulucaGameDev
{
    /// <summary>
    /// Controlador modular do módulo de Equipamento.
    /// Gere os 8 encaixes reais, comparação de atributos e troca com a mochila.
    /// </summary>
    public class MolimoEquipmentController : MonoBehaviour
    {
        [Header("Referências do Diagrama")]
        [SerializeField] private List<MolimoEquipmentSlotView> slotViews = new List<MolimoEquipmentSlotView>();
        [SerializeField] private TMP_Text setSummaryText;

        [Header("Atributos Agregados")]
        [SerializeField] private TMP_Text attackValueText;
        [SerializeField] private TMP_Text defenseValueText;
        [SerializeField] private TMP_Text resonanceValueText;
        [SerializeField] private TMP_Text agilityValueText;

        [Header("Inspetor do Encaixe")]
        [SerializeField] private TMP_Text selectedSlotTitleText;
        [SerializeField] private Image selectedItemIcon;
        [SerializeField] private TMP_Text selectedItemNameText;
        [SerializeField] private TMP_Text selectedItemRarityText;
        [SerializeField] private TMP_Text selectedItemDescriptionText;
        [SerializeField] private TMP_Text selectedItemStatsText;

        [Header("Alternativas na Mochila")]
        [SerializeField] private MolimoInventoryController inventoryController;
        [SerializeField] private Transform alternativesContainer;
        [SerializeField] private GameObject alternativeRowTemplate;

        private readonly Dictionary<EquipmentSlotType, MolimoItemSO> _equipped =
            new Dictionary<EquipmentSlotType, MolimoItemSO>();
        private readonly List<GameObject> _spawnedAlternatives = new List<GameObject>();

        private EquipmentSlotType _selectedSlot = EquipmentSlotType.ArmaPrincipal;
        private IKimStatsProvider _statsProvider;

        public event Action<MolimoItemSO, MolimoItemSO> OnActiveWeaponChanged;
        public event Action<GuardianStatSnapshot> OnStatsRecalculated;

        public void RegisterStatsProvider(IKimStatsProvider provider)
        {
            _statsProvider = provider;
            RecalculateStats();
        }

        public void LoadFromSeeds(IReadOnlyList<DemoEquipmentSeed> seeds)
        {
            _equipped.Clear();
            if (seeds != null)
            {
                for (int i = 0; i < seeds.Count; i++)
                {
                    if (seeds[i].slotType != EquipmentSlotType.None && seeds[i].item != null)
                    {
                        _equipped[seeds[i].slotType] = seeds[i].item;
                    }
                }
            }

            RefreshUI();
            NotifyLoadoutChanged();
        }

        public MolimoItemSO GetEquippedItem(EquipmentSlotType slotType)
        {
            return _equipped.TryGetValue(slotType, out MolimoItemSO item) ? item : null;
        }

        public MolimoItemSO EquipItem(MolimoItemSO newItem)
        {
            if (newItem == null || newItem.EquipSlot == EquipmentSlotType.None)
            {
                return null;
            }

            _equipped.TryGetValue(newItem.EquipSlot, out MolimoItemSO previous);
            _equipped[newItem.EquipSlot] = newItem;
            _selectedSlot = newItem.EquipSlot;

            RefreshUI();
            NotifyLoadoutChanged();
            return previous;
        }

        public void SelectSlot(EquipmentSlotType slotType)
        {
            _selectedSlot = slotType;
            RefreshUI();
        }

        public void RefreshUI()
        {
            int equippedCount = 0;
            for (int i = 0; i < slotViews.Count; i++)
            {
                MolimoEquipmentSlotView view = slotViews[i];
                if (view == null) continue;

                MolimoItemSO item = GetEquippedItem(view.SlotType);
                if (item != null) equippedCount++;
                view.Bind(item, view.SlotType == _selectedSlot, SelectSlot);
            }

            if (setSummaryText != null)
            {
                setSummaryText.text = $"Conjunto: Herança de Marfim ({equippedCount}/8)";
            }

            RefreshInspector();
            RecalculateStats();
        }

        private void RefreshInspector()
        {
            if (selectedSlotTitleText != null)
            {
                selectedSlotTitleText.text = MolimoPalette.GetSlotLabel(_selectedSlot);
            }

            MolimoItemSO item = GetEquippedItem(_selectedSlot);
            bool hasItem = item != null;

            if (selectedItemIcon != null)
            {
                selectedItemIcon.sprite = hasItem ? item.Icon : null;
                selectedItemIcon.enabled = hasItem && item.Icon != null;
            }

            if (selectedItemNameText != null)
            {
                selectedItemNameText.text = hasItem ? item.DisplayName : "Encaixe Vazio";
            }

            if (selectedItemRarityText != null)
            {
                selectedItemRarityText.text = hasItem ? MolimoPalette.GetRarityLabel(item.Rarity) : "Disponível";
                selectedItemRarityText.color = hasItem ? MolimoPalette.GetRarityAccent(item.Rarity) : MolimoPalette.SandDust;
            }

            if (selectedItemDescriptionText != null)
            {
                selectedItemDescriptionText.text = hasItem
                    ? item.Description
                    : "Nenhum item equipado neste espaço.";
            }

            if (selectedItemStatsText != null)
            {
                if (!hasItem || item.Stats.Count == 0)
                {
                    selectedItemStatsText.text = string.Empty;
                }
                else
                {
                    System.Text.StringBuilder sb = new System.Text.StringBuilder();
                    for (int i = 0; i < item.Stats.Count; i++)
                    {
                        if (i > 0) sb.AppendLine();
                        sb.Append($"{item.Stats[i].label}: {item.Stats[i].value}");
                    }
                    selectedItemStatsText.text = sb.ToString();
                }
            }

            RebuildAlternativeList(item);
        }

        private void RebuildAlternativeList(MolimoItemSO currentEquipped)
        {
            for (int i = 0; i < _spawnedAlternatives.Count; i++)
            {
                if (_spawnedAlternatives[i] != null) Destroy(_spawnedAlternatives[i]);
            }
            _spawnedAlternatives.Clear();

            if (inventoryController == null || alternativesContainer == null || alternativeRowTemplate == null)
            {
                return;
            }

            List<MolimoItemSO> candidates = inventoryController.GetItemsForSlot(_selectedSlot);
            for (int i = 0; i < candidates.Count; i++)
            {
                MolimoItemSO alt = candidates[i];
                if (alt == null || alt == currentEquipped) continue;

                GameObject row = Instantiate(alternativeRowTemplate, alternativesContainer);
                row.SetActive(true);

                Image icon = row.transform.Find("Icon")?.GetComponent<Image>();
                TMP_Text title = row.transform.Find("Title")?.GetComponent<TMP_Text>();
                TMP_Text stat = row.transform.Find("StatDelta")?.GetComponent<TMP_Text>();
                Button swapBtn = row.transform.Find("SwapButton")?.GetComponent<Button>();

                if (icon != null) icon.sprite = alt.Icon;
                if (title != null) title.text = alt.DisplayName;
                if (stat != null)
                {
                    stat.text = BuildComparisonLabel(currentEquipped, alt);
                }
                if (swapBtn != null)
                {
                    MolimoItemSO captured = alt;
                    swapBtn.onClick.AddListener(() => SwapWithInventoryItem(captured));
                }

                _spawnedAlternatives.Add(row);
            }
        }

        private void SwapWithInventoryItem(MolimoItemSO newItem)
        {
            if (newItem == null) return;
            MolimoItemSO previous = EquipItem(newItem);
            if (inventoryController != null)
            {
                inventoryController.RemoveItem(newItem, 1);
                if (previous != null)
                {
                    inventoryController.AddItem(previous, 1);
                }
            }
        }

        private string BuildComparisonLabel(MolimoItemSO current, MolimoItemSO candidate)
        {
            if (candidate.Stats.Count == 0) return string.Empty;

            ItemStatEntry candStat = candidate.Stats[0];
            if (current != null && current.Stats.Count > 0 && candStat.numericAttackBonus != 0)
            {
                int delta = candStat.numericAttackBonus - current.Stats[0].numericAttackBonus;
                string sign = delta >= 0 ? "+" : string.Empty;
                return $"{candStat.label}: {candStat.value} ({sign}{delta})";
            }

            return $"{candStat.label}: {candStat.value}";
        }

        private void RecalculateStats()
        {
            GuardianStatSnapshot snapshot = _statsProvider != null
                ? _statsProvider.GetBaseStats()
                : new GuardianStatSnapshot { attack = 0, defense = 0, resonance = 0, agilityMultiplier = 1f };

            foreach (KeyValuePair<EquipmentSlotType, MolimoItemSO> pair in _equipped)
            {
                MolimoItemSO item = pair.Value;
                if (item == null) continue;

                for (int i = 0; i < item.Stats.Count; i++)
                {
                    ItemStatEntry stat = item.Stats[i];
                    snapshot.attack += stat.numericAttackBonus;
                    snapshot.defense += stat.numericDefenseBonus;
                    snapshot.resonance += stat.numericResonanceBonus;
                    if (stat.numericSpeedMultiplier > 0f)
                    {
                        snapshot.agilityMultiplier *= stat.numericSpeedMultiplier;
                    }
                }
            }

            // Fallback baseline when demo items use display strings without numeric overrides
            if (snapshot.attack == 0 && _equipped.ContainsKey(EquipmentSlotType.ArmaPrincipal)) snapshot.attack = 48;
            if (snapshot.defense == 0 && _equipped.ContainsKey(EquipmentSlotType.Peitoral)) snapshot.defense = 112;
            if (snapshot.resonance == 0 && _equipped.ContainsKey(EquipmentSlotType.Anel)) snapshot.resonance = 40;

            if (attackValueText != null) attackValueText.text = snapshot.attack.ToString();
            if (defenseValueText != null) defenseValueText.text = snapshot.defense.ToString();
            if (resonanceValueText != null) resonanceValueText.text = snapshot.resonance.ToString();
            if (agilityValueText != null) agilityValueText.text = $"{Mathf.RoundToInt(snapshot.agilityMultiplier * 100f)}%";

            _statsProvider?.ApplyEquipmentModifiers(snapshot);
            OnStatsRecalculated?.Invoke(snapshot);
        }

        private void NotifyLoadoutChanged()
        {
            MolimoItemSO weapon = GetEquippedItem(EquipmentSlotType.ArmaPrincipal);
            MolimoItemSO shield = GetEquippedItem(EquipmentSlotType.EscudoAncestral);
            OnActiveWeaponChanged?.Invoke(weapon, shield);
        }
    }
}
