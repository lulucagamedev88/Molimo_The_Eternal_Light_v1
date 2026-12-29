using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MolimoByLulucaGameDev
{
    /// <summary>
    /// Controlador interativo da Scene UITest.unity para validar manualmente:
    /// 1) 3 modos de entrada (Gamepad, Keyboard, Mouse) e estados dos botões;
    /// 2) Barras segmentadas em 5 blocos discretos (Vida, Stamina e Carga Especial);
    /// 3) Controlos minimalistas (< > ↑ ↓), drag direto e zoom do Mapa do Mundo;
    /// 4) Abertura segura de Modal de Confirmação sem conflito de foco.
    /// </summary>
    public class MolimoUITestHarness : MonoBehaviour
    {
        [Header("Leitura de Entrada & Foco")]
        [SerializeField] private TMP_Text activeInputModeText;
        [SerializeField] private TMP_Text currentSelectionText;

        [Header("Teste dos 5 Estados de Botão")]
        [SerializeField] private Button primaryDemoButton;
        [SerializeField] private Button secondaryDemoButton;
        [SerializeField] private Button disabledDemoButton;
        [SerializeField] private Button toggleDisabledButton;
        [SerializeField] private TMP_Text buttonStateFeedbackText;

        [Header("Teste das Barras HUD (5 Blocos por Padrão)")]
        [SerializeField] private MolimoSegmentedBar healthBar;
        [SerializeField] private MolimoSegmentedBar staminaBar;
        [SerializeField] private MolimoSpecialChargeBar specialChargeBar;
        [SerializeField] private Button damageButton;
        [SerializeField] private Button healButton;
        [SerializeField] private Button defeatEnemyButton;
        [SerializeField] private Button consumeSpecialButton;
        [SerializeField] private Button toggleBlocksButton;
        [SerializeField] private TMP_Text hudMetricsText;

        [Header("Teste do Mapa do Mundo & Modal")]
        [SerializeField] private MolimoWorldMapController worldMapController;
        [SerializeField] private Button mapZoomInButton;
        [SerializeField] private Button mapZoomOutButton;
        [SerializeField] private Button mapCenterKimButton;
        [SerializeField] private Button openModalTestButton;
        [SerializeField] private Button returnMainMenuButton;
        [SerializeField] private MolimoConfirmationModal confirmationModal;

        private int _currentHp = 80;
        private int _currentStamina = 60;
        private int _currentBlocks = 5;

        private void Awake()
        {
            if (primaryDemoButton != null)
                primaryDemoButton.onClick.AddListener(() => SetButtonFeedback("Primário acionado (Enter / A / Clique)"));
            if (secondaryDemoButton != null)
                secondaryDemoButton.onClick.AddListener(() => SetButtonFeedback("Secundário acionado (Enter / A / Clique)"));
            if (toggleDisabledButton != null)
                toggleDisabledButton.onClick.AddListener(ToggleDisabledButtonState);

            if (damageButton != null) damageButton.onClick.AddListener(() => AdjustHealth(-20));
            if (healButton != null) healButton.onClick.AddListener(() => AdjustHealth(20));
            if (defeatEnemyButton != null) defeatEnemyButton.onClick.AddListener(TriggerEnemyDefeat);
            if (consumeSpecialButton != null) consumeSpecialButton.onClick.AddListener(TriggerConsumeSpecial);
            if (toggleBlocksButton != null) toggleBlocksButton.onClick.AddListener(ToggleHudSegmentCount);

            if (mapZoomInButton != null && worldMapController != null)
                mapZoomInButton.onClick.AddListener(() => worldMapController.ZoomIn());
            if (mapZoomOutButton != null && worldMapController != null)
                mapZoomOutButton.onClick.AddListener(() => worldMapController.ZoomOut());
            if (mapCenterKimButton != null && worldMapController != null)
                mapCenterKimButton.onClick.AddListener(() => worldMapController.CenterOnKim());

            if (openModalTestButton != null) openModalTestButton.onClick.AddListener(OpenConfirmationTest);
            if (returnMainMenuButton != null) returnMainMenuButton.onClick.AddListener(ReturnToMainMenu);
        }

        private void OnEnable()
        {
            if (MolimoInputManager.Instance != null)
            {
                MolimoInputManager.Instance.SetInputState(MolimoInputState.Map);
                MolimoInputManager.Instance.OnActiveInputModeChanged -= HandleInputModeChanged;
                MolimoInputManager.Instance.OnActiveInputModeChanged += HandleInputModeChanged;
            }

            if (disabledDemoButton != null)
            {
                disabledDemoButton.interactable = false;
                disabledDemoButton.GetComponent<PixelButtonVisuals>()?.SyncInteractableVisuals();
            }

            ApplyHudValues();
            RefreshInputReadout();
        }

        private void OnDisable()
        {
            if (MolimoInputManager.Instance != null)
            {
                MolimoInputManager.Instance.OnActiveInputModeChanged -= HandleInputModeChanged;
            }
        }

        private void Update()
        {
            RefreshSelectionReadout();
        }

        private void HandleInputModeChanged(MolimoActiveInputMode _)
        {
            RefreshInputReadout();
        }

        private void RefreshInputReadout()
        {
            if (activeInputModeText == null) return;
            MolimoActiveInputMode mode = MolimoInputManager.Instance != null
                ? MolimoInputManager.Instance.ActiveInputMode
                : MolimoActiveInputMode.Keyboard;
            activeInputModeText.text = $"MODO ATIVO: {mode.ToString().ToUpperInvariant()}";
        }

        private void RefreshSelectionReadout()
        {
            if (currentSelectionText == null) return;
            GameObject selected = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
            currentSelectionText.text = selected != null ? $"SELEÇÃO: {selected.name}" : "SELEÇÃO: Nenhuma (Hover / Mouse)";
        }

        private void SetButtonFeedback(string message)
        {
            if (buttonStateFeedbackText != null)
            {
                buttonStateFeedbackText.text = message;
            }
        }

        private void ToggleDisabledButtonState()
        {
            if (disabledDemoButton == null) return;
            disabledDemoButton.interactable = !disabledDemoButton.interactable;
            disabledDemoButton.GetComponent<PixelButtonVisuals>()?.SyncInteractableVisuals();
            SetButtonFeedback(disabledDemoButton.interactable
                ? "Botão de demonstração ATIVADO (Normal/Hover/Selected)"
                : "Botão de demonstração DESATIVADO (estado Disabled)");
        }

        private void AdjustHealth(int delta)
        {
            _currentHp = Mathf.Clamp(_currentHp + delta, 0, 100);
            _currentStamina = Mathf.Clamp(_currentStamina + (delta < 0 ? -15 : 20), 0, 100);
            ApplyHudValues();
        }

        private void TriggerEnemyDefeat()
        {
            if (specialChargeBar != null)
            {
                specialChargeBar.RegisterConfirmedEnemyDefeat();
            }
            ApplyHudValues();
        }

        private void TriggerConsumeSpecial()
        {
            if (specialChargeBar != null && !specialChargeBar.TryConsumeSpecialSkill())
            {
                SetButtonFeedback("Carga Especial ainda não está completa.");
            }
            ApplyHudValues();
        }

        private void ToggleHudSegmentCount()
        {
            _currentBlocks = _currentBlocks == 5 ? 8 : 5;
            if (healthBar != null) healthBar.SetSegmentCount(_currentBlocks);
            if (staminaBar != null) staminaBar.SetSegmentCount(_currentBlocks);
            if (specialChargeBar != null)
            {
                specialChargeBar.SetSegmentCount(_currentBlocks);
                specialChargeBar.SetRequiredDefeats(_currentBlocks);
            }
            ApplyHudValues();
        }

        private void ApplyHudValues()
        {
            if (healthBar != null)
            {
                healthBar.SetTone(_currentHp <= 25 ? ProgressBarTone.Clay : ProgressBarTone.Ruby);
                healthBar.SetValue(_currentHp, 100);
            }
            if (staminaBar != null)
            {
                staminaBar.SetValue(_currentStamina, 100);
            }
            if (hudMetricsText != null)
            {
                int hpBlocks = healthBar != null ? healthBar.FilledSegmentCount : 0;
                int stamBlocks = staminaBar != null ? staminaBar.FilledSegmentCount : 0;
                int defeats = specialChargeBar != null ? specialChargeBar.CurrentDefeats : 0;
                int req = specialChargeBar != null ? specialChargeBar.RequiredDefeats : _currentBlocks;
                hudMetricsText.text = $"Blocos: {_currentBlocks}  ·  Vida: {hpBlocks}/{_currentBlocks}  ·  Stamina: {stamBlocks}/{_currentBlocks}  ·  Carga: {defeats}/{req}";
            }
        }

        private void OpenConfirmationTest()
        {
            if (confirmationModal == null) return;
            confirmationModal.Show(
                "Validar Modal & Foco",
                "Teste de foco isolado: confirme ou pressione Cancel (B / Esc) para restaurar a seleção anterior.",
                "Confirmar",
                "Voltar",
                () => SetButtonFeedback("Modal confirmado — foco restaurado"),
                () => SetButtonFeedback("Modal cancelado — foco restaurado"));
        }

        private void ReturnToMainMenu()
        {
            if (GameSessionManager.Instance != null)
            {
                GameSessionManager.Instance.ReturnToMainMenu();
            }
        }
    }
}
