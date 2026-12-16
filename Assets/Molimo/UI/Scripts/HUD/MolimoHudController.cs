using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MolimoByLulucaGameDev
{
    /// <summary>
    /// Controlador oficial do HUD de Kim:
    /// Retrato (à esquerda), Barra de Vida (Rubi Escuro), Barra de Stamina (Verde-oliva)
    /// e Carga da Habilidade Especial (Ouro Champanhe / Marfim, apenas por derrotas confirmadas).
    /// </summary>
    public class MolimoHudController : MonoBehaviour
    {
        [Header("Retrato da Guardiã — Kim")]
        [SerializeField] private Image portraitImage;
        [SerializeField] private Image portraitFrameImage;
        [SerializeField] private GameObject criticalFrameOverlay;

        [Header("Barras Principais")]
        [SerializeField] private MolimoSegmentedBar healthBar;
        [SerializeField] private MolimoSegmentedBar staminaBar;
        [SerializeField] private MolimoSpecialChargeBar specialChargeBar;

        [Header("Limites Configuráveis")]
        [SerializeField] [Range(0.1f, 0.5f)] private float criticalHealthThreshold = 0.25f;
        [SerializeField] [Range(0.1f, 0.5f)] private float lowStaminaThreshold = 0.25f;

        [Header("Indicadores de Estado & Região")]
        [SerializeField] private TMP_Text conditionLabel;
        [SerializeField] private TMP_Text regionTitleText;
        [SerializeField] private TMP_Text regionSubtitleText;
        [SerializeField] private TMP_Text aurumBalanceText;
        [SerializeField] private TMP_Text interactionPromptText;
        [SerializeField] private TMP_Text activeWeaponNameText;
        [SerializeField] private TMP_Text stanceLabelText;

        [Header("Slots Rápidos & Indicador Especial")]
        [SerializeField] private MolimoQuickSlotView primaryWeaponSlot;
        [SerializeField] private MolimoQuickSlotView shieldSlot;
        [SerializeField] private MolimoQuickSlotView elixirSlot;
        [SerializeField] private TMP_Text specialReadyStatusText;
        [SerializeField] private Image specialReadyBadgeFrame;

        private int _currentHp = 85;
        private int _maxHp = 100;
        private int _currentStamina = 70;
        private int _maxStamina = 100;
        private HudStateMode _currentMode = HudStateMode.Combate;

        public HudStateMode CurrentMode => _currentMode;
        public MolimoSpecialChargeBar SpecialChargeBar => specialChargeBar;

        public void SetPortraitSprite(Sprite officialKimPortrait)
        {
            if (portraitImage != null && officialKimPortrait != null)
            {
                portraitImage.sprite = officialKimPortrait;
            }
        }

        public void ApplyHudState(HudStateMode mode)
        {
            _currentMode = mode;

            switch (mode)
            {
                case HudStateMode.Exploracao:
                    SetVitality(100, 100);
                    SetStamina(100, 100);
                    if (specialChargeBar != null)
                        specialChargeBar.SetChargeImmediate(Mathf.Max(1, Mathf.RoundToInt(specialChargeBar.RequiredDefeats * 0.4f)), specialChargeBar.RequiredDefeats);
                    SetCondition("EXPLORAÇÃO", MolimoPalette.ChampagneGold);
                    SetInteractionPrompt("[A] Examinar Altar da Luz Eterna");
                    SetStance("Equilibrada");
                    break;

                case HudStateMode.Combate:
                    SetVitality(85, 100);
                    SetStamina(70, 100);
                    if (specialChargeBar != null)
                        specialChargeBar.SetChargeImmediate(Mathf.Max(1, Mathf.RoundToInt(specialChargeBar.RequiredDefeats * 0.6f)), specialChargeBar.RequiredDefeats);
                    SetCondition("EM COMBATE", MolimoPalette.ChampagneGold);
                    SetInteractionPrompt("[LB] Aparar Golpe Ancestral");
                    SetStance("Guarda Ativa");
                    break;

                case HudStateMode.Critico:
                    SetVitality(20, 100);
                    SetStamina(55, 100);
                    SetCondition("VIDA CRÍTICA", MolimoPalette.CriticalAlert);
                    SetInteractionPrompt("[D-Pad ↑] Consumir Seiva Real (Urgente)");
                    SetStance("Postura Defensiva");
                    break;

                case HudStateMode.HabilidadeDisponivel:
                    SetVitality(85, 100);
                    SetStamina(80, 100);
                    specialChargeBar?.SetChargeImmediate(specialChargeBar.RequiredDefeats, specialChargeBar.RequiredDefeats);
                    SetCondition("HABILIDADE PRONTA", MolimoPalette.RoyalIvory);
                    SetInteractionPrompt("[Y] Libertar Luz da Guardiã");
                    SetStance("Aura Real");
                    break;

                case HudStateMode.StaminaBaixa:
                    SetVitality(75, 100);
                    SetStamina(15, 100);
                    SetCondition("STAMINA BAIXA", MolimoPalette.SandDust);
                    SetInteractionPrompt("Aguardar recuperação de resistência");
                    SetStance("Fôlego Reduzido");
                    break;
            }

            RefreshSpecialStatusWidget();
        }

        public void SetVitality(int current, int max)
        {
            _maxHp = Mathf.Max(1, max);
            _currentHp = Mathf.Clamp(current, 0, _maxHp);

            float ratio = (float)_currentHp / _maxHp;
            bool isCritical = ratio <= criticalHealthThreshold;

            if (healthBar != null)
            {
                healthBar.SetTone(isCritical ? ProgressBarTone.Clay : ProgressBarTone.Ruby);
                healthBar.SetValue(_currentHp, _maxHp, isCritical ? "CRÍTICA" : string.Empty);
            }

            if (criticalFrameOverlay != null)
            {
                criticalFrameOverlay.SetActive(isCritical);
            }
        }

        public void ApplyDamage(int damageAmount)
        {
            // Regra: Dano recebido NUNCA aumenta a carga especial.
            SetVitality(_currentHp - Mathf.Max(0, damageAmount), _maxHp);
        }

        public void RestoreVitality(int amount)
        {
            SetVitality(_currentHp + Mathf.Max(0, amount), _maxHp);
        }

        public void SetStamina(int current, int max)
        {
            _maxStamina = Mathf.Max(1, max);
            _currentStamina = Mathf.Clamp(current, 0, _maxStamina);

            float ratio = (float)_currentStamina / _maxStamina;
            bool isLow = ratio <= lowStaminaThreshold;

            if (staminaBar != null)
            {
                staminaBar.SetTone(ProgressBarTone.Olive);
                staminaBar.SetValue(_currentStamina, _maxStamina, isLow ? "BAIXA" : string.Empty);
            }
        }

        public void ConsumeStamina(int amount)
        {
            SetStamina(_currentStamina - Mathf.Max(0, amount), _maxStamina);
        }

        public void RestoreEnergy(int amount)
        {
            SetStamina(_currentStamina + Mathf.Max(0, amount), _maxStamina);
        }

        public void RegisterEnemyDefeated()
        {
            specialChargeBar?.RegisterConfirmedEnemyDefeat();
            RefreshSpecialStatusWidget();
        }

        public bool UseSpecialSkill()
        {
            bool used = specialChargeBar != null && specialChargeBar.TryConsumeSpecialSkill();
            RefreshSpecialStatusWidget();
            return used;
        }

        /// <summary>
        /// Sincroniza o indicador inferior direito "Luz da Guardiã" com o estado atual da Carga Especial.
        /// </summary>
        public void RefreshSpecialStatusWidget()
        {
            if (specialChargeBar == null) return;
            bool ready = specialChargeBar.IsReady;
            if (specialReadyStatusText != null)
            {
                specialReadyStatusText.text = ready
                    ? "DISPONÍVEL · [Y]"
                    : $"Carga: {specialChargeBar.CurrentDefeats}/{specialChargeBar.RequiredDefeats} derrotas";
                specialReadyStatusText.color = ready ? MolimoPalette.RoyalIvory : MolimoPalette.AgedParchment;
            }
            if (specialReadyBadgeFrame != null)
            {
                specialReadyBadgeFrame.color = ready ? MolimoPalette.RoyalIvory : MolimoPalette.DeepBronze;
            }
        }

        public void SetCondition(string text, Color color)
        {
            if (conditionLabel == null) return;
            conditionLabel.text = text;
            conditionLabel.color = color;
        }

        public void SetRegion(string title, string subtitle)
        {
            if (regionTitleText != null) regionTitleText.text = title;
            if (regionSubtitleText != null) regionSubtitleText.text = subtitle;
        }

        public void SetAurum(int amount)
        {
            if (aurumBalanceText != null)
            {
                aurumBalanceText.text = $"{amount:N0} Aurum";
            }
        }

        public void SetInteractionPrompt(string prompt)
        {
            if (interactionPromptText != null)
            {
                interactionPromptText.text = prompt;
            }
        }

        public void SetStance(string stance)
        {
            if (stanceLabelText != null)
            {
                stanceLabelText.text = $"Postura: {stance}";
            }
        }

        public void SetEquippedLoadout(MolimoItemSO weapon, MolimoItemSO shield)
        {
            if (primaryWeaponSlot != null)
            {
                primaryWeaponSlot.SetItem(weapon, 1, weapon != null);
            }
            if (shieldSlot != null)
            {
                shieldSlot.SetItem(shield, 1, false);
            }
            if (activeWeaponNameText != null)
            {
                activeWeaponNameText.text = weapon != null ? weapon.DisplayName : "Desarmada";
            }
        }

        public void SetQuickConsumable(MolimoItemSO elixir, int quantity)
        {
            if (elixirSlot != null)
            {
                elixirSlot.SetItem(elixir, quantity, false);
            }
        }
    }
}
