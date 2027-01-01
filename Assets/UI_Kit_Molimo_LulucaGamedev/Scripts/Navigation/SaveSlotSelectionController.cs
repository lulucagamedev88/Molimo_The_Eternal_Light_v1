using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace MolimoByLulucaGameDev
{
    /// <summary>
    /// Ecrã oficial de seleção de Save Slot (4 slots fixos) ao iniciar NEW GAME ou gerir saves.
    /// Garante foco exclusivo por slot, limpeza segura do EventSystem ao fechar e confirmação segura em Overwrite.
    /// </summary>
    public class SaveSlotSelectionController : MonoBehaviour
    {
        [Header("Slots (1 a 4)")]
        [SerializeField] private List<SaveSlotController> slotControllers = new List<SaveSlotController>();

        [Header("Navegação & Modal de Substituição")]
        [SerializeField] private Button backButton;
        [SerializeField] private MolimoConfirmationModal overwriteConfirmModal;

        public event Action OnClosed;
        public event Action<int> OnSlotChosenForNewNameEntry;
        public event Action<int> OnSlotChosenForContinue;

        private SaveSlotData _pendingOverwriteSlot;
        private SaveSlotController _activeHighlightedSlot;
        private bool _hooksBound;

        public bool IsModalOpen => overwriteConfirmModal != null && overwriteConfirmModal.IsOpen;

        private void Awake()
        {
            if (backButton != null)
                backButton.onClick.AddListener(CloseToMenu);

            BindSlotFocusHooks();
        }

        private void OnDisable()
        {
            ClearAllSlotHighlights();
            if (overwriteConfirmModal != null && overwriteConfirmModal.IsOpen)
            {
                overwriteConfirmModal.Hide(restoreFocus: false);
            }
        }

        private void OnDestroy()
        {
            UnbindSlotFocusHooks();
        }

        public void Open()
        {
            gameObject.SetActive(true);
            EnsureFourSlotRowLayout();
            BindSlotFocusHooks();
            RefreshSlots();
            MolimoInputManager.Instance?.SetState(MolimoInputState.SaveSlots);

            SaveSlotController firstSlot = slotControllers.Count > 0 ? slotControllers[0] : null;
            HighlightSingleSlot(firstSlot, hovered: false);

            GameObject focusTarget = firstSlot != null && firstSlot.PrimaryButton != null
                ? firstSlot.PrimaryButton.gameObject
                : (backButton != null ? backButton.gameObject : gameObject);
            MolimoUIInputController.Instance?.SetFocus(focusTarget, gameObject);
        }

        public void CloseToMenu()
        {
            if (IsModalOpen)
            {
                CancelOverwrite();
                overwriteConfirmModal.Hide(restoreFocus: true);
                return;
            }

            UIAudioManager.Instance?.PlayExit();
            ClearAllSlotHighlights();
            MolimoUIInputController.Instance?.ClearSelection();

            UITransitionController.EnsureExists().FadeBetweenUIActions(() =>
            {
                gameObject.SetActive(false);
                OnClosed?.Invoke();
            });
        }


        private void EnsureFourSlotRowLayout()
        {
            const float slotWidth = 302f;
            const float slotHeight = 304f;
            const float spacing = 22f;
            int count = slotControllers.Count;
            if (count == 0) return;

            Transform slotsParent = slotControllers[0] != null ? slotControllers[0].transform.parent : null;
            if (slotsParent != null)
            {
                HorizontalLayoutGroup hlg = slotsParent.GetComponent<HorizontalLayoutGroup>();
                if (hlg != null) hlg.enabled = false;
            }

            float totalWidth = count * slotWidth + (count - 1) * spacing;
            float startX = -totalWidth * 0.5f + slotWidth * 0.5f;
            for (int i = 0; i < count; i++)
            {
                if (slotControllers[i] == null) continue;
                RectTransform rt = slotControllers[i].GetComponent<RectTransform>();
                if (rt == null) continue;
                rt.anchorMin = new Vector2(0.5f, 0.5f);
                rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.sizeDelta = new Vector2(slotWidth, slotHeight);
                rt.anchoredPosition = new Vector2(startX + i * (slotWidth + spacing), 0f);
                slotControllers[i].gameObject.SetActive(true);
            }
        }

        public void RefreshSlots()
        {
            SaveSystemManager saveMgr = SaveSystemManager.EnsureExists();
            IReadOnlyList<SaveSlotData> all = saveMgr.GetAllSlots();

            for (int i = 0; i < slotControllers.Count; i++)
            {
                if (slotControllers[i] == null) continue;
                SaveSlotData slot = i < all.Count ? all[i] : saveMgr.GetSlot(i + 1);
                slotControllers[i].Bind(slot, HandleSlotPrimary, HandleSlotOverwriteRequest);
            }
        }

        private void BindSlotFocusHooks()
        {
            if (_hooksBound) return;
            for (int i = 0; i < slotControllers.Count; i++)
            {
                SaveSlotController slot = slotControllers[i];
                if (slot == null) continue;
                slot.OnSlotActivatedOrFocused += HandleSlotHighlighted;
                slot.OnSlotPointerExited += HandleSlotPointerExited;
            }
            _hooksBound = true;
        }

        private void UnbindSlotFocusHooks()
        {
            if (!_hooksBound) return;
            for (int i = 0; i < slotControllers.Count; i++)
            {
                SaveSlotController slot = slotControllers[i];
                if (slot == null) continue;
                slot.OnSlotActivatedOrFocused -= HandleSlotHighlighted;
                slot.OnSlotPointerExited -= HandleSlotPointerExited;
            }
            _hooksBound = false;
        }

        private void HandleSlotHighlighted(SaveSlotController activeSlot)
        {
            HighlightSingleSlot(activeSlot, hovered: MolimoInputManager.Instance != null && MolimoInputManager.Instance.ActiveInputMode == MolimoActiveInputMode.Mouse);
        }

        private void HandleSlotPointerExited(SaveSlotController exitedSlot)
        {
            if (_activeHighlightedSlot == exitedSlot &&
                MolimoInputManager.Instance != null &&
                MolimoInputManager.Instance.ActiveInputMode == MolimoActiveInputMode.Mouse)
            {
                exitedSlot.ClearVisualHighlight();
                _activeHighlightedSlot = null;
            }
        }

        private void HighlightSingleSlot(SaveSlotController target, bool hovered)
        {
            _activeHighlightedSlot = target;
            for (int i = 0; i < slotControllers.Count; i++)
            {
                SaveSlotController slot = slotControllers[i];
                if (slot == null) continue;
                if (slot == target)
                {
                    slot.SetCardState(selected: !hovered, hovered: hovered, disabled: false);
                }
                else
                {
                    slot.ClearVisualHighlight();
                }
            }
        }

        private void ClearAllSlotHighlights()
        {
            _activeHighlightedSlot = null;
            for (int i = 0; i < slotControllers.Count; i++)
            {
                slotControllers[i]?.ClearVisualHighlight();
            }
        }

        private void HandleSlotPrimary(SaveSlotData slot)
        {
            if (slot == null) return;

            if (!slot.isOccupied || string.IsNullOrWhiteSpace(slot.playerName))
            {
                ProceedToNameEntry(slot.slotId);
                return;
            }

            SaveSystemManager.EnsureExists().SelectExistingSlot(slot.slotId);
            OnSlotChosenForContinue?.Invoke(slot.slotId);
            GameSessionManager.EnsureExists().ContinueSlotAsync(slot.slotId);
        }

        private void HandleSlotOverwriteRequest(SaveSlotData slot)
        {
            if (slot == null) return;
            _pendingOverwriteSlot = slot;

            if (overwriteConfirmModal != null)
            {
                overwriteConfirmModal.Show(
                    "SUBSTITUIR GRAVAÇÃO",
                    $"O Slot 0{slot.slotId} contém a jornada de {slot.playerName}. Deseja substituir este save?",
                    "SUBSTITUIR",
                    "CANCELAR",
                    onConfirm: ConfirmOverwrite,
                    onCancel: CancelOverwrite);
            }
            else
            {
                ConfirmOverwrite();
            }
        }

        private void ConfirmOverwrite()
        {
            if (_pendingOverwriteSlot == null) return;
            int id = _pendingOverwriteSlot.slotId;
            _pendingOverwriteSlot = null;
            ProceedToNameEntry(id);
        }

        private void CancelOverwrite()
        {
            int restoreId = _pendingOverwriteSlot != null ? _pendingOverwriteSlot.slotId : 1;
            _pendingOverwriteSlot = null;
            RefreshSlots();

            SaveSlotController targetSlot = slotControllers.Find(s => s != null && s.SlotId == restoreId);
            if (targetSlot != null && targetSlot.PrimaryButton != null)
            {
                HighlightSingleSlot(targetSlot, hovered: false);
                MolimoUIInputController.Instance?.SetFocus(targetSlot.PrimaryButton.gameObject, gameObject);
            }
        }

        private void ProceedToNameEntry(int slotId)
        {
            SaveSystemManager.EnsureExists().SetPendingSlotId(slotId);
            OnSlotChosenForNewNameEntry?.Invoke(slotId);
            GameSessionManager.EnsureExists().OpenPlayerRegistrationForSlotAsync(slotId);
        }
    }
}
