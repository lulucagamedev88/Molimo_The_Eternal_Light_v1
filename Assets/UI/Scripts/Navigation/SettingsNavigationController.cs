using System;
using UnityEngine;
using UnityEngine.UI;

namespace MolimoByLulucaGameDev
{
    /// <summary>
    /// Controlador de navegação por categorias do menu Settings:
    /// CONTROL | AUDIO | LANGUAGE | DISPLAY.
    /// </summary>
    public class SettingsNavigationController : MonoBehaviour
    {
        [Header("Botões de Categoria")]
        [SerializeField] private Button controlTabButton;
        [SerializeField] private Button audioTabButton;
        [SerializeField] private Button languageTabButton;
        [SerializeField] private Button displayTabButton;

        [Header("Painéis de Secção")]
        [SerializeField] private GameObject controlSection;
        [SerializeField] private GameObject audioSection;
        [SerializeField] private GameObject languageSection;
        [SerializeField] private GameObject displaySection;

        private MolimoSettingsCategory _activeCategory = MolimoSettingsCategory.Control;

        public MolimoSettingsCategory ActiveCategory => _activeCategory;
        public event Action<MolimoSettingsCategory> OnCategoryChanged;

        private void Awake()
        {
            if (controlTabButton != null) controlTabButton.onClick.AddListener(() => SelectCategory(MolimoSettingsCategory.Control, true));
            if (audioTabButton != null) audioTabButton.onClick.AddListener(() => SelectCategory(MolimoSettingsCategory.Audio, true));
            if (languageTabButton != null) languageTabButton.onClick.AddListener(() => SelectCategory(MolimoSettingsCategory.Language, true));
            if (displayTabButton != null) displayTabButton.onClick.AddListener(() => SelectCategory(MolimoSettingsCategory.Display, true));
        }

        public void SelectCategory(MolimoSettingsCategory category, bool playAudio = false)
        {
            _activeCategory = category;

            if (controlSection != null) controlSection.SetActive(category == MolimoSettingsCategory.Control);
            if (audioSection != null) audioSection.SetActive(category == MolimoSettingsCategory.Audio);
            if (languageSection != null) languageSection.SetActive(category == MolimoSettingsCategory.Language);
            if (displaySection != null) displaySection.SetActive(category == MolimoSettingsCategory.Display);

            if (playAudio) UIAudioManager.Instance?.PlaySelect();
            OnCategoryChanged?.Invoke(category);
        }

        public void CycleCategory(int delta)
        {
            int count = 4;
            int next = (((int)_activeCategory + delta) % count + count) % count;
            SelectCategory((MolimoSettingsCategory)next, true);
        }

        public GameObject GetFirstFocusTarget()
        {
            return controlTabButton != null ? controlTabButton.gameObject : gameObject;
        }
    }
}
