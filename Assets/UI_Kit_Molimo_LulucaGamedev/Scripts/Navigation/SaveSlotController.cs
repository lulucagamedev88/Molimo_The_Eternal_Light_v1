using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MolimoByLulucaGameDev
{
    /// <summary>
    /// Cartão individual de Save Slot (Slot 1..4) no estilo ancestral real futurista.
    /// Apresenta estado EMPTY ou dados completos com feedback visual claro de Normal, Hover, Selected, Pressed e Disabled.
    /// </summary>
    public class SaveSlotController : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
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
        [SerializeField] private Image cardBackgroundImage;
        [SerializeField] private Image cardBorderImage;
        [SerializeField] private GameObject selectedHighlightOverlay;

        [Header("Cores dos Estados do Cartão")]
        [SerializeField] private Color emptyCardColor = new Color(0.055f, 0.043f, 0.035f, 0.88f);
        [SerializeField] private Color occupiedCardColor = new Color(0.086f, 0.067f, 0.051f, 0.94f);
        [SerializeField] private Color hoveredCardColor = new Color(0.145f, 0.114f, 0.082f, 0.98f);
        [SerializeField] private Color selectedCardColor = new Color(0.184f, 0.141f, 0.094f, 1.00f);
        [SerializeField] private Color disabledCardColor = new Color(0.040f, 0.035f, 0.030f, 0.65f);
        [SerializeField] private Color normalBorderColor = new Color(0.478f, 0.369f, 0.231f, 0.65f);
        [SerializeField] private Color activeBorderColor = new Color(0.910f, 0.804f, 0.541f, 1f);

        [Header("Botões de Ação")]
        [SerializeField] private Button primarySlotButton;
        [SerializeField] private TMP_Text primaryButtonLabel;
        [SerializeField] private Button overwriteButton;

        private SaveSlotData _boundData;
        private Action<SaveSlotData> _onPrimaryRequested;
        private Action<SaveSlotData> _onOverwriteRequested;
        private bool _isCardSelected;
        private bool _isCardHovered;
        private bool _isCardDisabled;

        public int SlotId => slotId;
        public SaveSlotData BoundData => _boundData;
        public Button PrimaryButton => primarySlotButton;
        public Button OverwriteButton => overwriteButton;

        public event Action<SaveSlotController> OnSlotActivatedOrFocused;
        public event Action<SaveSlotController> OnSlotPointerExited;

        private void Awake()
        {
            if (cardBackgroundImage == null)
            {
                cardBackgroundImage = GetComponent<Image>();
            }

            if (primarySlotButton != null)
            {
                primarySlotButton.onClick.AddListener(HandlePrimaryClick);
                AttachChildFocusRelay(primarySlotButton.gameObject);
            }
            if (overwriteButton != null)
            {
                overwriteButton.onClick.AddListener(HandleOverwriteClick);
                AttachChildFocusRelay(overwriteButton.gameObject);
            }
        }

        private void OnDisable()
        {
            _isCardSelected = false;
            _isCardHovered = false;
            RefreshCardVisuals();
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
                if (primarySlotButton != null)
                {
                    RectTransform prt = primarySlotButton.GetComponent<RectTransform>();
                    if (prt != null) { prt.anchoredPosition = new Vector2(-66f, -104f); prt.sizeDelta = new Vector2(124f, 42f); }
                }
                if (overwriteButton != null)
                {
                    overwriteButton.gameObject.SetActive(true);
                    RectTransform ort = overwriteButton.GetComponent<RectTransform>();
                    if (ort != null) { ort.anchoredPosition = new Vector2(66f, -104f); ort.sizeDelta = new Vector2(124f, 42f); }
                }
            }
            else
            {
                if (playerNameText != null) playerNameText.text = "EMPTY";
                if (levelText != null) levelText.text = "Pronto para nova jornada";
                if (metadataText != null) metadataText.text = "Sem gravação";
                if (progressText != null) progressText.text = "EMPTY";
                if (primaryButtonLabel != null) primaryButtonLabel.text = "NEW SAVE";
                if (primarySlotButton != null)
                {
                    RectTransform prt = primarySlotButton.GetComponent<RectTransform>();
                    if (prt != null) { prt.anchoredPosition = new Vector2(0f, -104f); prt.sizeDelta = new Vector2(258f, 42f); }
                }
                if (overwriteButton != null) overwriteButton.gameObject.SetActive(false);
            }

            primarySlotButton?.GetComponent<MolimoSciFiButtonAnimator>()?.SyncInteractableVisuals();
            overwriteButton?.GetComponent<MolimoSciFiButtonAnimator>()?.SyncInteractableVisuals();
            RefreshCardVisuals();
        }

        public void SetCardState(bool selected, bool hovered = false, bool disabled = false)
        {
            _isCardSelected = selected;
            _isCardHovered = hovered;
            _isCardDisabled = disabled;

            if (primarySlotButton != null) primarySlotButton.interactable = !disabled;
            if (overwriteButton != null && overwriteButton.gameObject.activeSelf) overwriteButton.interactable = !disabled;

            RefreshCardVisuals();
        }

        public void ClearVisualHighlight()
        {
            _isCardSelected = false;
            _isCardHovered = false;
            RefreshCardVisuals();
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            _isCardHovered = true;
            RefreshCardVisuals();
            OnSlotActivatedOrFocused?.Invoke(this);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            _isCardHovered = false;
            RefreshCardVisuals();
            OnSlotPointerExited?.Invoke(this);
        }

        private void NotifyChildFocused(bool selected, bool hovered)
        {
            if (selected) _isCardSelected = true;
            if (hovered) _isCardHovered = true;
            RefreshCardVisuals();
            if (selected || hovered)
            {
                OnSlotActivatedOrFocused?.Invoke(this);
            }
        }

        private void NotifyChildUnfocused(bool deselected, bool pointerExited)
        {
            if (deselected) _isCardSelected = false;
            if (pointerExited) _isCardHovered = false;
            RefreshCardVisuals();
            if (pointerExited && !_isCardSelected)
            {
                OnSlotPointerExited?.Invoke(this);
            }
        }

        private void RefreshCardVisuals()
        {
            bool occupied = _boundData != null && _boundData.isOccupied && !string.IsNullOrWhiteSpace(_boundData.playerName);
            bool highlighted = !_isCardDisabled && (_isCardSelected || _isCardHovered);

            if (cardBackgroundImage != null)
            {
                if (_isCardDisabled)
                    cardBackgroundImage.color = disabledCardColor;
                else if (_isCardSelected)
                    cardBackgroundImage.color = selectedCardColor;
                else if (_isCardHovered)
                    cardBackgroundImage.color = hoveredCardColor;
                else
                    cardBackgroundImage.color = occupied ? occupiedCardColor : emptyCardColor;
            }

            if (cardBorderImage != null)
            {
                cardBorderImage.color = _isCardDisabled
                    ? new Color(0.28f, 0.24f, 0.19f, 0.45f)
                    : (highlighted ? activeBorderColor : normalBorderColor);
            }

            if (selectedHighlightOverlay != null)
            {
                selectedHighlightOverlay.SetActive(highlighted);
            }

            if (slotHeaderText != null)
            {
                slotHeaderText.color = _isCardDisabled
                    ? new Color(0.45f, 0.40f, 0.34f, 1f)
                    : (highlighted ? MolimoPalette.RoyalIvory : MolimoPalette.ChampagneGold);
            }
        }

        private void HandlePrimaryClick()
        {
            if (_boundData == null || _isCardDisabled) return;
            UIAudioManager.Instance?.PlayEnter();
            _onPrimaryRequested?.Invoke(_boundData);
        }

        private void HandleOverwriteClick()
        {
            if (_boundData == null || !_boundData.isOccupied || _isCardDisabled) return;
            UIAudioManager.Instance?.PlayEnter();
            _onOverwriteRequested?.Invoke(_boundData);
        }

        private void AttachChildFocusRelay(GameObject targetGo)
        {
            if (targetGo == null) return;
            SlotChildFocusRelay relay = targetGo.GetComponent<SlotChildFocusRelay>();
            if (relay == null) relay = targetGo.AddComponent<SlotChildFocusRelay>();
            relay.Owner = this;
        }

        private sealed class SlotChildFocusRelay : MonoBehaviour,
            ISelectHandler,
            IDeselectHandler,
            IPointerEnterHandler,
            IPointerExitHandler
        {
            public SaveSlotController Owner;

            public void OnSelect(BaseEventData eventData) => Owner?.NotifyChildFocused(selected: true, hovered: false);
            public void OnDeselect(BaseEventData eventData) => Owner?.NotifyChildUnfocused(deselected: true, pointerExited: false);
            public void OnPointerEnter(PointerEventData eventData) => Owner?.NotifyChildFocused(selected: false, hovered: true);
            public void OnPointerExit(PointerEventData eventData) => Owner?.NotifyChildUnfocused(deselected: false, pointerExited: true);
        }
    }
}
