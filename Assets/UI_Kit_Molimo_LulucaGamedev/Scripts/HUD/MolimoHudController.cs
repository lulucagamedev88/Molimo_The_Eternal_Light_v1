using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MolimoByLulucaGameDev
{
    /// <summary>
    /// Controlador oficial e compacto do HUD de MOLIMO (v2):
    /// Apenas Retrato do jogador, Vida (com rasto de dano animado), Stamina e XP/Nível.
    /// Diálogo inicia sempre OCULTO e é exibido apenas sob demanda.
    /// </summary>
    public class MolimoHudController : MonoBehaviour
    {
        [Header("Retrato do Jogador")]
        [SerializeField] private Image portraitImage;
        [SerializeField] private Image portraitFrameImage;
        [SerializeField] private Sprite normalFrameSprite;
        [SerializeField] private Sprite criticalFrameSprite;

        [Header("Barras Compactas")]
        [SerializeField] private MolimoHealthDrainBar healthBar;
        [SerializeField] private MolimoStaminaBar staminaBar;
        [SerializeField] private MolimoXPBar xpBar;

        [Header("Diálogo Sob Demanda (Oculto por padrão)")]
        [SerializeField] private GameObject dialogueRoot;
        [SerializeField] private TMP_Text dialogueSpeakerText;
        [SerializeField] private TMP_Text dialogueLineText;

        [Header("Configuração")]
        [SerializeField] [Range(0.1f, 0.5f)] private float criticalHealthThreshold = 0.25f;

        public MolimoHealthDrainBar HealthBar => healthBar;
        public MolimoStaminaBar StaminaBar => staminaBar;
        public MolimoXPBar XPBar => xpBar;

        private void Awake()
        {
            if (dialogueRoot != null) dialogueRoot.SetActive(false);
        }

        public void Configure(
            Image portrait,
            Image portraitFrame,
            MolimoHealthDrainBar hp,
            MolimoStaminaBar stamina,
            MolimoXPBar xp,
            Sprite normalFrame = null,
            Sprite critFrame = null)
        {
            portraitImage = portrait;
            portraitFrameImage = portraitFrame;
            healthBar = hp;
            staminaBar = stamina;
            xpBar = xp;
            if (normalFrame != null) normalFrameSprite = normalFrame;
            if (critFrame != null) criticalFrameSprite = critFrame;
            SyncPortraitFrame();
        }

        public void SetPortraitSprite(Sprite officialPortrait)
        {
            if (portraitImage != null && officialPortrait != null)
            {
                portraitImage.sprite = officialPortrait;
            }
        }

        public void SetVitality(int current, int max, bool instant = false)
        {
            if (healthBar == null) return;
            healthBar.SetCriticalThreshold(criticalHealthThreshold);
            healthBar.SetValue(current, max, instant);
            SyncPortraitFrame();
        }

        public void ApplyDamage(int damageAmount)
        {
            if (healthBar == null) return;
            healthBar.ApplyDamage(damageAmount);
            SyncPortraitFrame();
        }

        public void RestoreVitality(int amount)
        {
            if (healthBar == null) return;
            healthBar.Heal(amount);
            SyncPortraitFrame();
        }

        public void SetStamina(float current, float max, bool instant = false)
        {
            staminaBar?.SetValue(current, max, instant);
        }

        public void ConsumeStamina(float amount)
        {
            staminaBar?.Consume(amount);
        }

        public void RestoreEnergy(float amount)
        {
            staminaBar?.Restore(amount);
        }

        public void AddXP(int amount)
        {
            xpBar?.AddXP(amount);
        }

        public void SetXP(int xp, int maxXp, int level, bool instant = false)
        {
            xpBar?.SetXP(xp, maxXp, level, instant);
        }

        public void ShowDialogue(string speaker, string line)
        {
            if (dialogueRoot == null) return;
            if (dialogueSpeakerText != null) dialogueSpeakerText.text = speaker;
            if (dialogueLineText != null) dialogueLineText.text = line;
            dialogueRoot.SetActive(true);
        }

        public void HideDialogue()
        {
            if (dialogueRoot != null) dialogueRoot.SetActive(false);
        }

        private void SyncPortraitFrame()
        {
            if (portraitFrameImage == null || healthBar == null) return;
            bool crit = healthBar.IsCritical;
            if (crit && criticalFrameSprite != null) portraitFrameImage.sprite = criticalFrameSprite;
            else if (!crit && normalFrameSprite != null) portraitFrameImage.sprite = normalFrameSprite;
            portraitFrameImage.color = crit ? new Color(0.85f, 0.35f, 0.35f, 1f) : Color.white;
        }
    }
}
