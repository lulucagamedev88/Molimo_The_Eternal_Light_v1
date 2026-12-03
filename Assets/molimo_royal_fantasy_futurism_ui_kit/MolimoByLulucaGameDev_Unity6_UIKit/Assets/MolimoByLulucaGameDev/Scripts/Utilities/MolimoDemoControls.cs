using UnityEngine;
using UnityEngine.UI;

namespace MolimoByLulucaGameDev
{
    /// <summary>
    /// Barra de controlo isolada da cena Molimo_UI_Demo para testar módulos e estados do HUD.
    /// </summary>
    public class MolimoDemoControls : MonoBehaviour
    {
        [SerializeField] private MolimoUIManager uiManager;
        [SerializeField] private MolimoHudController hudController;

        [Header("Botões de Módulos")]
        [SerializeField] private Button showHudButton;
        [SerializeField] private Button toggleInventoryButton;
        [SerializeField] private Button toggleEquipmentButton;
        [SerializeField] private Button toggleShopButton;
        [SerializeField] private Button toggleMapButton;
        [SerializeField] private Button togglePauseButton;
        [SerializeField] private Button toggleVeinsButton;

        [Header("Botões de Estado do HUD (5 Estados)")]
        [SerializeField] private Button explorationStateButton;
        [SerializeField] private Button combatStateButton;
        [SerializeField] private Button criticalStateButton;
        [SerializeField] private Button specialReadyStateButton;
        [SerializeField] private Button lowStaminaStateButton;

        [Header("Ações de Simulação HUD")]
        [SerializeField] private Button registerEnemyDefeatButton;
        [SerializeField] private Button useSpecialSkillButton;

        private void Awake()
        {
            if (showHudButton != null && uiManager != null)
                showHudButton.onClick.AddListener(uiManager.ShowHudOnly);
            if (toggleInventoryButton != null && uiManager != null)
                toggleInventoryButton.onClick.AddListener(uiManager.ToggleInventory);
            if (toggleEquipmentButton != null && uiManager != null)
                toggleEquipmentButton.onClick.AddListener(uiManager.ToggleEquipment);
            if (toggleShopButton != null && uiManager != null)
                toggleShopButton.onClick.AddListener(uiManager.ToggleShop);
            if (toggleMapButton != null && uiManager != null)
                toggleMapButton.onClick.AddListener(uiManager.ToggleMap);
            if (togglePauseButton != null && uiManager != null)
                togglePauseButton.onClick.AddListener(uiManager.TogglePauseMenu);
            if (toggleVeinsButton != null && uiManager != null)
                toggleVeinsButton.onClick.AddListener(() => uiManager.SetVeinsEnabled(!uiManager.VeinsEnabled));

            if (explorationStateButton != null && hudController != null)
                explorationStateButton.onClick.AddListener(() => hudController.ApplyHudState(HudStateMode.Exploracao));
            if (combatStateButton != null && hudController != null)
                combatStateButton.onClick.AddListener(() => hudController.ApplyHudState(HudStateMode.Combate));
            if (criticalStateButton != null && hudController != null)
                criticalStateButton.onClick.AddListener(() => hudController.ApplyHudState(HudStateMode.Critico));
            if (specialReadyStateButton != null && hudController != null)
                specialReadyStateButton.onClick.AddListener(() => hudController.ApplyHudState(HudStateMode.HabilidadeDisponivel));
            if (lowStaminaStateButton != null && hudController != null)
                lowStaminaStateButton.onClick.AddListener(() => hudController.ApplyHudState(HudStateMode.StaminaBaixa));

            if (registerEnemyDefeatButton != null && hudController != null)
                registerEnemyDefeatButton.onClick.AddListener(hudController.RegisterEnemyDefeated);
            if (useSpecialSkillButton != null && hudController != null)
                useSpecialSkillButton.onClick.AddListener(() => hudController.UseSpecialSkill());
        }

        private void Start()
        {
            if (hudController != null)
            {
                hudController.ApplyHudState(HudStateMode.Combate);
                hudController.SetRegion("Santuário de Solis", "Setor Exterior · Nível II");
            }
        }
    }
}
