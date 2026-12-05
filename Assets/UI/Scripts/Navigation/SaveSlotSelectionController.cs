using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace MolimoByLulucaGameDev
{
    /// <summary>
    /// Ecrã oficial de seleção de Save Slot (4 slots fixos) ao iniciar NEW GAME ou gerir saves.
    /// Inclui confirmação segura ao substituir um slot ocupado e navegação Back por Fade UI silencioso.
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

        private void Awake()
        {
            if (backButton != null)
                backButton.onClick.AddListener(CloseToMenu);
        }

        public void Open()
        {
            gameObject.SetActive(true);
            RefreshSlots();
            MolimoInputManager.Instance?.SetState(MolimoInputState.SaveSlots);

            GameObject focusTarget = slotControllers.Count > 0 && slotControllers[0] != null && slotControllers[0].PrimaryButton != null
                ? slotControllers[0].PrimaryButton.gameObject
                : (backButton != null ? backButton.gameObject : gameObject);
            MolimoUIInputController.Instance?.SetFocus(focusTarget, gameObject);
        }

        public void CloseToMenu()
        {
            UIAudioManager.Instance?.PlayExit();
            UITransitionController.EnsureExists().FadeBetweenUIActions(() =>
            {
                gameObject.SetActive(false);
                OnClosed?.Invoke();
            });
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

        private void HandleSlotPrimary(SaveSlotData slot)
        {
            if (slot == null) return;

            if (!slot.isOccupied || string.IsNullOrWhiteSpace(slot.playerName))
            {
                ProceedToNameEntry(slot.slotId);
                return;
            }

            // Slot ocupado: CONTINUE diretamente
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
            _pendingOverwriteSlot = null;
            RefreshSlots();
        }

        private void ProceedToNameEntry(int slotId)
        {
            SaveSystemManager.EnsureExists().SetPendingSlotId(slotId);
            OnSlotChosenForNewNameEntry?.Invoke(slotId);
            GameSessionManager.EnsureExists().OpenPlayerRegistrationForSlotAsync(slotId);
        }
    }
}
