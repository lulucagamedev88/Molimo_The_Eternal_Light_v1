using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MolimoByLulucaGameDev
{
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
            UIAudioManager.Instance?.PlayEnter();
            OnConfirmedQuit?.Invoke();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        public void Cancel()
        {
            UIAudioManager.Instance?.PlayExit();
            gameObject.SetActive(false);
            MolimoUIInputController.Instance?.PopAndRestoreFocus();
            OnCancelled?.Invoke();
        }
    }
}
