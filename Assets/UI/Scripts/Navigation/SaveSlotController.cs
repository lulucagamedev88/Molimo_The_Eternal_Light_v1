using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MolimoByLulucaGameDev
{
    /// <summary>
    /// Cartão individual de Save Slot (Slot 1..4) no estilo ancestral real futurista.
    /// Apresenta estado EMPTY ou dados completos da gravação com botões Continue e Overwrite.
    /// </summary>
    public class SaveSlotController : MonoBehaviour
    {
        [Header("Dados do Slot")]
        [SerializeField] private int slotId = 1;

        [Header("Referências Visuais")]
        [SerializeField] private TMP_Text slotHeaderText;
        [SerializeField] private TMP_Text playerNameText;
        [SerializeField] private TMP_Text levelText;
        [SerializeField] private TMP_Text metadataText;
        [SerializeField] private TMP_Text progressText;
        [SerializeField] private GameObject emptyIndicator;
        [SerializeField] private GameObject occupiedContainer;

        [Header("Botões de Ação")]
        [SerializeField] private Button primarySlotButton;
        [SerializeField] private TMP_Text primaryButtonLabel;
        [SerializeField] private Button overwriteButton;

        private SaveSlotData _boundData;
        private Action<SaveSlotData> _onPrimaryRequested;
        private Action<SaveSlotData> _onOverwriteRequested;

        public Button PrimaryButton => primarySlotButton;
        public Button OverwriteButton => overwriteButton;

        private void Awake()
        {
            if (primarySlotButton != null)
                primarySlotButton.onClick.AddListener(HandlePrimaryClick);
            if (overwriteButton != null)
                overwriteButton.onClick.AddListener(HandleOverwriteClick);
        }

        public void Bind(
            SaveSlotData data,
            Action<SaveSlotData> onPrimaryRequested,
            Action<SaveSlotData> onOverwriteRequested)
        {
            _boundData = data;
            _onPrimaryRequested = onPrimaryRequested;
            _onOverwriteRequested = onOverwriteRequested;

            if (data == null) return;
            slotId = data.slotId;

            if (slotHeaderText != null)
                slotHeaderText.text = $"SLOT 0{data.slotId}";

            bool occupied = data.isOccupied && !string.IsNullOrWhiteSpace(data.playerName);
            if (emptyIndicator != null) emptyIndicator.SetActive(!occupied);
            if (occupiedContainer != null) occupiedContainer.SetActive(occupied);

            if (occupied)
            {
                if (playerNameText != null) playerNameText.text = data.playerName;
                if (levelText != null) levelText.text = data.currentLevelDisplayName;
                if (metadataText != null)
                    metadataText.text = $"{data.FormattedPlaytime}  ·  {data.FormattedDate}  ·  {data.aurumBalance} Aurum";
                if (progressText != null) progressText.text = $"{data.progressPercent}%";
                if (primaryButtonLabel != null) primaryButtonLabel.text = "CONTINUE";
                if (overwriteButton != null) overwriteButton.gameObject.SetActive(true);
            }
            else
            {
                if (playerNameText != null) playerNameText.text = "EMPTY";
                if (levelText != null) levelText.text = "Pronto para nova jornada";
                if (metadataText != null) metadataText.text = "Sem gravação";
                if (progressText != null) progressText.text = "0%";
                if (primaryButtonLabel != null) primaryButtonLabel.text = "NEW SAVE";
                if (overwriteButton != null) overwriteButton.gameObject.SetActive(false);
            }
        }

        private void HandlePrimaryClick()
        {
            if (_boundData == null) return;
            UIAudioManager.Instance?.PlayEnter();
            _onPrimaryRequested?.Invoke(_boundData);
        }

        private void HandleOverwriteClick()
        {
            if (_boundData == null || !_boundData.isOccupied) return;
            UIAudioManager.Instance?.PlayEnter();
            _onOverwriteRequested?.Invoke(_boundData);
        }
    }
}
