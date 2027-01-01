using TMPro;
using UnityEngine;

namespace MolimoByLulucaGameDev
{
    /// <summary>
    /// Atualiza automaticamente textos de prompts de ação consoante o dispositivo ativo
    /// (Gamepad Xbox/PlayStation, Keyboard ou Mouse).
    /// </summary>
    public class MolimoInputPromptBinder : MonoBehaviour
    {
        [Header("Referência de Texto")]
        [SerializeField] private TMP_Text targetText;

        [Header("Textos por Modo de Entrada")]
        [SerializeField] private string xboxPromptText = "[A] Confirmar  ·  [B] Voltar";
        [SerializeField] private string playStationPromptText = "[✕] Confirmar  ·  [○] Voltar";
        [SerializeField] private string keyboardPromptText = "[Enter] Confirmar  ·  [Esc] Voltar";
        [SerializeField] private string mousePromptText = "[Clique] Confirmar  ·  [Esc] Voltar";

        private void Awake()
        {
            if (targetText == null) targetText = GetComponent<TMP_Text>();
        }

        private void OnEnable()
        {
            if (MolimoInputManager.Instance != null)
            {
                MolimoInputManager.Instance.OnActiveInputModeChanged -= HandleModeChanged;
                MolimoInputManager.Instance.OnActiveInputModeChanged += HandleModeChanged;

                if (MolimoInputManager.Instance.GamepadHandler != null)
                {
                    MolimoInputManager.Instance.GamepadHandler.OnGamepadFamilyChanged -= HandleFamilyChanged;
                    MolimoInputManager.Instance.GamepadHandler.OnGamepadFamilyChanged += HandleFamilyChanged;
                }
            }
            RefreshPrompt();
        }

        private void OnDisable()
        {
            if (MolimoInputManager.Instance != null)
            {
                MolimoInputManager.Instance.OnActiveInputModeChanged -= HandleModeChanged;
                if (MolimoInputManager.Instance.GamepadHandler != null)
                {
                    MolimoInputManager.Instance.GamepadHandler.OnGamepadFamilyChanged -= HandleFamilyChanged;
                }
            }
        }

        public void ConfigurePrompts(string xbox, string playStation, string keyboard, string mouse)
        {
            xboxPromptText = xbox;
            playStationPromptText = playStation;
            keyboardPromptText = keyboard;
            mousePromptText = mouse;
            RefreshPrompt();
        }

        public void RefreshPrompt()
        {
            if (targetText == null) return;

            MolimoInputManager mgr = MolimoInputManager.Instance;
            MolimoActiveInputMode mode = mgr != null ? mgr.ActiveInputMode : MolimoActiveInputMode.Keyboard;

            switch (mode)
            {
                case MolimoActiveInputMode.Gamepad:
                    GamepadFamily family = mgr != null && mgr.GamepadHandler != null
                        ? mgr.GamepadHandler.ActiveFamily
                        : GamepadFamily.Xbox;
                    targetText.text = family == GamepadFamily.PlayStation ? playStationPromptText : xboxPromptText;
                    break;

                case MolimoActiveInputMode.Mouse:
                    targetText.text = mousePromptText;
                    break;

                default:
                    targetText.text = keyboardPromptText;
                    break;
            }
        }

        private void HandleModeChanged(MolimoActiveInputMode mode) => RefreshPrompt();
        private void HandleFamilyChanged(GamepadFamily family) => RefreshPrompt();
    }
}
