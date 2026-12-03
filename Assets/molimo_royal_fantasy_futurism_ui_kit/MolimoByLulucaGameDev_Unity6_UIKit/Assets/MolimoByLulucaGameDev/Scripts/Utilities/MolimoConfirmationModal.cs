using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MolimoByLulucaGameDev
{
    /// <summary>
    /// Janela de confirmação cerimonial reutilizável (Compra, Venda e Descarte).
    /// </summary>
    public class MolimoConfirmationModal : MonoBehaviour
    {
        [Header("Referências UI")]
        [SerializeField] private GameObject modalRoot;
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private TMP_Text messageText;
        [SerializeField] private Image itemIconImage;
        [SerializeField] private Button confirmButton;
        [SerializeField] private Button cancelButton;
        [SerializeField] private TMP_Text confirmButtonLabel;

        private Action _onConfirm;
        private Action _onCancel;

        private void Awake()
        {
            if (confirmButton != null)
            {
                confirmButton.onClick.AddListener(HandleConfirmClicked);
            }
            if (cancelButton != null)
            {
                cancelButton.onClick.AddListener(HandleCancelClicked);
            }
            Hide();
        }

        private void OnDestroy()
        {
            if (confirmButton != null) confirmButton.onClick.RemoveListener(HandleConfirmClicked);
            if (cancelButton != null) cancelButton.onClick.RemoveListener(HandleCancelClicked);
        }

        public void Show(
            string title,
            string message,
            Sprite icon,
            Action onConfirm,
            Action onCancel = null,
            string confirmLabel = "Confirmar")
        {
            _onConfirm = onConfirm;
            _onCancel = onCancel;

            if (titleText != null) titleText.text = title;
            if (messageText != null) messageText.text = message;
            if (confirmButtonLabel != null) confirmButtonLabel.text = confirmLabel;

            if (itemIconImage != null)
            {
                itemIconImage.sprite = icon;
                itemIconImage.enabled = icon != null;
            }

            if (modalRoot != null)
            {
                modalRoot.SetActive(true);
            }
        }

        public void Hide()
        {
            if (modalRoot != null)
            {
                modalRoot.SetActive(false);
            }
            _onConfirm = null;
            _onCancel = null;
        }

        private void HandleConfirmClicked()
        {
            Action callback = _onConfirm;
            Hide();
            callback?.Invoke();
        }

        private void HandleCancelClicked()
        {
            Action callback = _onCancel;
            Hide();
            callback?.Invoke();
        }
    }
}
