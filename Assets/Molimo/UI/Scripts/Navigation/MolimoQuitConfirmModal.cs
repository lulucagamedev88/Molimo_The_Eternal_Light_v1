using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MolimoByLulucaGameDev
{
    /// <summary>
    /// Janela de confirmação para QUIT GAME ("Are you sure you want to quit?" · YES / NO).
    /// </summary>
    public class MolimoQuitConfirmModal : MonoBehaviour
    {
        [SerializeField] private TMP_Text messageText;
        [SerializeField] private Button yesButton;
        [SerializeField] private Button noButton;

        public event Action OnConfirmedQuit;
        public event Action OnCancelled;

        private void Awake()
        {
            if (messageText != null)
            {
                messageText.text = "Are you sure you want to quit?";
            }
            if (yesButton != null) yesButton.onClick.AddListener(ConfirmQuit);
            if (noButton != null) noButton.onClick.AddListener(Cancel);
        }

        public void Open()
        {
            if (messageText != null)
            {
                messageText.text = "Are you sure you want to quit?";
            }
            gameObject.SetActive(true);
            GameObject safeDefault = noButton != null ? noButton.gameObject : gameObject;
            MolimoUIInputController.Instance?.PushFocusAndSelect(safeDefault, gameObject);
        }

        public void ConfirmQuit()
        {
            UIAudioManager.Instance?.Play(UISoundId.UI_Confirm);
            OnConfirmedQuit?.Invoke();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        public void Cancel()
        {
            UIAudioManager.Instance?.Play(UISoundId.UI_Cancel);
            gameObject.SetActive(false);
            MolimoUIInputController.Instance?.PopAndRestoreFocus();
            OnCancelled?.Invoke();
        }
    }
}
