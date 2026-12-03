using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MolimoByLulucaGameDev
{
    /// <summary>
    /// Painel de Créditos do Main Menu com campos editáveis no Inspector sem inventar nomes.
    /// </summary>
    public class MolimoCreditsPanel : MonoBehaviour
    {
        [Header("Campos Editáveis")]
        [SerializeField] private string gameTitle = "MOLIMO — A Luz Eterna";
        [SerializeField] private string gameDeveloper = "Luluca GameDev";
        [SerializeField] private string programming = "A preencher";
        [SerializeField] private string artDirection = "A preencher";
        [SerializeField] private string musicAndSound = "A preencher";
        [SerializeField] private string specialThanks = "A preencher";

        [Header("Referências TextMeshPro")]
        [SerializeField] private TMP_Text gameTitleText;
        [SerializeField] private TMP_Text gameDeveloperText;
        [SerializeField] private TMP_Text programmingText;
        [SerializeField] private TMP_Text artDirectionText;
        [SerializeField] private TMP_Text musicAndSoundText;
        [SerializeField] private TMP_Text specialThanksText;
        [SerializeField] private Button backButton;

        public event Action OnClosed;

        private void Awake()
        {
            if (backButton != null)
            {
                backButton.onClick.AddListener(Close);
            }
        }

        public void Open()
        {
            RefreshText();
            gameObject.SetActive(true);
            if (backButton != null)
            {
                MolimoUIInputController.Instance?.SetFocus(backButton.gameObject, gameObject);
            }
        }

        public void Close()
        {
            UIAudioManager.Instance?.Play(UISoundId.UI_Back);
            gameObject.SetActive(false);
            MolimoUIInputController.Instance?.PopAndRestoreFocus();
            OnClosed?.Invoke();
        }

        public void RefreshText()
        {
            if (gameTitleText != null) gameTitleText.text = gameTitle;
            if (gameDeveloperText != null) gameDeveloperText.text = gameDeveloper;
            if (programmingText != null) programmingText.text = programming;
            if (artDirectionText != null) artDirectionText.text = artDirection;
            if (musicAndSoundText != null) musicAndSoundText.text = musicAndSound;
            if (specialThanksText != null) specialThanksText.text = specialThanks;
        }
    }
}
