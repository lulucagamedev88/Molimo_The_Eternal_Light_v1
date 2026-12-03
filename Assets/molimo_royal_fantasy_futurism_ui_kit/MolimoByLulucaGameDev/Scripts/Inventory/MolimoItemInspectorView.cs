using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MolimoByLulucaGameDev
{
    /// <summary>
    /// Painel inspetor do item selecionado no Inventário.
    /// </summary>
    public class MolimoItemInspectorView : MonoBehaviour
    {
        [Header("Identificação")]
        [SerializeField] private Image itemIconImage;
        [SerializeField] private TMP_Text itemNameText;
        [SerializeField] private TMP_Text metaLineText;
        [SerializeField] private TMP_Text priceText;
        [SerializeField] private TMP_Text descriptionText;

        [Header("Tabela de Atributos")]
        [SerializeField] private Transform statsContainer;
        [SerializeField] private TMP_Text statRowPrefabText;

        [Header("Ações")]
        [SerializeField] private Button primaryActionButton;
        [SerializeField] private TMP_Text primaryActionLabel;
        [SerializeField] private Button inspectActionButton;
        [SerializeField] private Button discardActionButton;
        [SerializeField] private TMP_Text feedbackText;

        private readonly List<TMP_Text> _spawnedStatRows = new List<TMP_Text>();
        private MolimoItemSO _currentItem;

        public event Action<MolimoItemSO> OnPrimaryActionClicked;
        public event Action<MolimoItemSO> OnInspectActionClicked;
        public event Action<MolimoItemSO> OnDiscardActionClicked;

        private void Awake()
        {
            if (primaryActionButton != null)
                primaryActionButton.onClick.AddListener(() => OnPrimaryActionClicked?.Invoke(_currentItem));
            if (inspectActionButton != null)
                inspectActionButton.onClick.AddListener(() => OnInspectActionClicked?.Invoke(_currentItem));
            if (discardActionButton != null)
                discardActionButton.onClick.AddListener(() => OnDiscardActionClicked?.Invoke(_currentItem));
        }

        public void ShowItem(MolimoItemSO item)
        {
            _currentItem = item;
            bool hasItem = item != null;

            if (itemIconImage != null)
            {
                itemIconImage.sprite = hasItem ? item.Icon : null;
                itemIconImage.enabled = hasItem && item.Icon != null;
            }

            if (!hasItem)
            {
                if (itemNameText != null) itemNameText.text = "Nenhum Item Selecionado";
                if (metaLineText != null) metaLineText.text = "Selecione um espaço na mochila";
                if (priceText != null) priceText.text = "Valor: 0";
                if (descriptionText != null) descriptionText.text = string.Empty;
                ClearStatRows();
                SetActionButtonsInteractable(false);
                return;
            }

            if (itemNameText != null) itemNameText.text = item.DisplayName;
            if (metaLineText != null)
            {
                metaLineText.text = $"{MolimoPalette.GetCategoryLabel(item.Category)} · {MolimoPalette.GetRarityLabel(item.Rarity)}";
                metaLineText.color = MolimoPalette.GetRarityAccent(item.Rarity);
            }
            if (priceText != null) priceText.text = $"Valor: {item.Price}";
            if (descriptionText != null) descriptionText.text = item.Description;

            if (primaryActionLabel != null)
            {
                primaryActionLabel.text = item.IsConsumable ? "Usar Item" : "Equipar";
            }

            SetActionButtonsInteractable(true);
            RebuildStatRows(item);
        }

        public void ShowFeedback(string message)
        {
            if (feedbackText == null) return;
            feedbackText.gameObject.SetActive(!string.IsNullOrEmpty(message));
            feedbackText.text = message;
        }

        private void SetActionButtonsInteractable(bool interactable)
        {
            if (primaryActionButton != null)
            {
                bool canUseOrEquip = interactable && _currentItem != null &&
                    (_currentItem.IsConsumable || _currentItem.EquipSlot != EquipmentSlotType.None);
                primaryActionButton.interactable = canUseOrEquip;
            }
            if (inspectActionButton != null) inspectActionButton.interactable = interactable;
            if (discardActionButton != null) discardActionButton.interactable = interactable;
        }

        private void RebuildStatRows(MolimoItemSO item)
        {
            ClearStatRows();
            if (statsContainer == null || statRowPrefabText == null) return;

            for (int i = 0; i < item.Stats.Count; i++)
            {
                ItemStatEntry stat = item.Stats[i];
                TMP_Text row = Instantiate(statRowPrefabText, statsContainer);
                row.gameObject.SetActive(true);
                row.text = $"{stat.label}:  {stat.value}";
                _spawnedStatRows.Add(row);
            }
        }

        private void ClearStatRows()
        {
            for (int i = 0; i < _spawnedStatRows.Count; i++)
            {
                if (_spawnedStatRows[i] != null) Destroy(_spawnedStatRows[i].gameObject);
            }
            _spawnedStatRows.Clear();
        }
    }
}
