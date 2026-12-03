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

        private static int _activeModalCount;

        private Action _onConfirm;
        private Action _onCancel;
        private bool _countedAsOpen;

        public static bool HasActiveModal => _activeModalCount > 0;
        public bool IsOpen => modalRoot != null && modalRoot.activeSelf;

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

        private void OnEnable()
        {
            if (MolimoInputManager.Instance != null)
            {
                MolimoInputManager.Instance.OnUICancelPressed -= HandleGamepadCancel;
                MolimoInputManager.Instance.OnUICancelPressed += HandleGamepadCancel;
            }
        }

        private void OnDisable()
        {
            if (MolimoInputManager.Instance != null)
            {
                MolimoInputManager.Instance.OnUICancelPressed -= HandleGamepadCancel;
            }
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
                if (!_countedAsOpen)
                {
                    _countedAsOpen = true;
                    _activeModalCount++;
                }
                GameObject target = cancelButton != null ? cancelButton.gameObject : (confirmButton != null ? confirmButton.gameObject : modalRoot);
                MolimoUIInputController.Instance?.PushFocusAndSelect(target, modalRoot);
            }
        }

        public void Hide()
        {
            bool wasOpen = modalRoot != null && modalRoot.activeSelf;
            if (modalRoot != null)
            {
                modalRoot.SetActive(false);
            }
            if (_countedAsOpen)
            {
                _countedAsOpen = false;
                _activeModalCount = Mathf.Max(0, _activeModalCount - 1);
            }
            _onConfirm = null;
            _onCancel = null;
            if (wasOpen)
            {
                MolimoUIInputController.Instance?.PopAndRestoreFocus();
            }
        }

        private void HandleGamepadCancel()
        {
            if (IsOpen)
            {
                MolimoInputManager.Instance?.ConsumeInputsForCurrentFrame();
                HandleCancelClicked();
            }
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
