using System;
using UnityEngine;

namespace MolimoByLulucaGameDev
{

    /// <summary>
    /// Progresso do Player: XP coletado via Loot e o segundo combo (K_Combo04_1/2/3)
    /// como combo CONSUMÍVEL por carga de barra cheia.
    /// Regras: encher a barra (maxXp) ganha 1 carga; executar o Combo04 até ao fim
    /// consome a carga e esvazia a barra; sem carga, o Combo04 fica bloqueado.
    /// O primeiro combo (K_Combo01) é livre desde o início.
    /// Fonte única de verdade do XP — a HUD e o PlayerCombat apenas consomem.
    /// </summary>
    public class PlayerProgression : MonoBehaviour
    {
        [Header("XP")]
        [Tooltip("XP máximo da barra ( enchimento completo da XP_Fill ).")]
        [SerializeField, Min(1f)] private float maxXp = 100f;

        [Tooltip("XP atual. Enchido diretamente pelos inimigos no Die() (XP por abate).")]
        [SerializeField, Min(0f)] private float currentXp = 0f;

        [Header("Combo 04 (K_Combo04_1/2/3) — consumível")]
        [Tooltip("Carga do Combo04 disponível? Ganha automaticamente ao encher a barra; " +
                 "gasta ao terminar o Combo04. (Persistido em cena.)")]
        [SerializeField] private bool combo04ChargeAvailable = false;

        /// <summary>(currentXp, maxXp) — a HUD usa para a XP_Fill.</summary>
        public event Action<float, float> OnXpChanged;

        /// <summary>Disparado quando a barra enche e a carga do Combo04 fica disponível.</summary>
        public event Action OnCombo04Unlocked;

        public float CurrentXp => currentXp;
        public float MaxXp => maxXp;
        public bool IsCombo04Unlocked => combo04ChargeAvailable;
        public bool HasCombo04Charge => combo04ChargeAvailable;

        /// <summary>Notifica a HUD com o estado inicial (currentXp começa em 0) — garante que
        /// a barra de XP nunca arranca com valor residual (ex.: fillAmount 1 na cena).</summary>
        private void OnEnable()
        {
            if (maxXp < 1f) maxXp = 100f;
            currentXp = Mathf.Clamp(currentXp, 0f, maxXp);
            OnXpChanged?.Invoke(currentXp, maxXp);
        }

        /// <summary>Adiciona XP (chamado pelos inimigos no Die() — XP direto por abate).</summary>
        public void AddXp(int amount)
        {
            if (amount <= 0) return;
            SetXp(currentXp + amount);
        }

        /// <summary>
        /// Consome a carga do Combo04: gasta a carga, zera o XP (a barra esvazia via
        /// OnXpChanged(0, maxXp)) e bloqueia o Combo04 até a barra encher de novo.
        /// Devolve false se não houver carga (guarda anti-gasto-duplo do chamador).
        /// </summary>
        public bool TryConsumeCombo04Charge()
        {
            if (!combo04ChargeAvailable) return false;

            combo04ChargeAvailable = false;
            SetXp(0f);
            Debug.Log("[Progression] Carga do Combo 04 consumida — barra esvaziada, Combo 04 bloqueado até encher de novo.", this);
            return true;
        }

        /// <summary>Define o XP (clamp 0..max), notifica a HUD e ganha a carga ao encher a barra.</summary>
        public void SetXp(float value)
        {
            float clamped = Mathf.Clamp(value, 0f, maxXp);
            currentXp = clamped;
            OnXpChanged?.Invoke(currentXp, maxXp);

            // Barra cheia = 1 carga do Combo04 disponível (só anuncia a primeira vez).
            if (!combo04ChargeAvailable && currentXp >= maxXp)
            {
                combo04ChargeAvailable = true;
                OnCombo04Unlocked?.Invoke();
                Debug.Log("[Progression] Barra de XP cheia — Combo 04 disponível (1 carga).", this);
            }
        }
    }
}
