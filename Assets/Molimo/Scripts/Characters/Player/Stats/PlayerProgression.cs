using System;
using UnityEngine;

namespace MolimoByLulucaGameDev
{

    /// <summary>
    /// Progresso do Player: XP coletado via Loot e desbloqueio do segundo combo
    /// (K_Combo04_1/2/3). O primeiro combo (K_Combo01) é livre desde o início.
    /// Fonte única de verdade do XP — a HUD e o PlayerCombat apenas consomem.
    /// </summary>
    public class PlayerProgression : MonoBehaviour
    {
        [Header("XP")]
        [Tooltip("XP máximo da barra ( enchimento completo da XP_Fill ).")]
        [SerializeField, Min(1f)] private float maxXp = 100f;

        [Tooltip("XP atual. Enchida pela coleta de Loot com xpValue > 0.")]
        [SerializeField, Min(0f)] private float currentXp = 0f;

        [Header("Combo 04 (K_Combo04_1/2/3)")]
        [Tooltip("Custo em XP para desbloquear o segundo combo (~5 abates a 20 XP).")]
        [SerializeField, Min(0)] private int combo04Cost = 100;

        [Tooltip("Segundo combo já desbloqueado? (persistido em cena; o desbloqueio é automático ao atingir o custo).")]
        [SerializeField] private bool combo04Unlocked = false;

        /// <summary>(currentXp, maxXp) — a HUD usa para a XP_Fill.</summary>
        public event Action<float, float> OnXpChanged;

        /// <summary>Disparado uma vez quando o Combo04 é desbloqueado.</summary>
        public event Action OnCombo04Unlocked;

        public float CurrentXp => currentXp;
        public float MaxXp => maxXp;
        public int Combo04Cost => combo04Cost;
        public bool IsCombo04Unlocked => combo04Unlocked;

        /// <summary>
        /// Notifica a HUD com o estado inicial (currentXp começa em 0) — garante que
        /// a barra de XP nunca arranca com valor residual (ex.: fillAmount 1 na cena).
        /// </summary>
        private void OnEnable()
        {
            if (maxXp < 1f) maxXp = 100f;
            currentXp = Mathf.Clamp(currentXp, 0f, maxXp);
            OnXpChanged?.Invoke(currentXp, maxXp);
        }

        /// <summary>Adiciona XP (chamado pelo LootPickup ao coletar um loot com xpValue).</summary>
        public void AddXp(int amount)
        {
            if (amount <= 0) return;
            SetXp(currentXp + amount);
        }

        /// <summary>
        /// Tenta comprar o Combo04 subtraindo o custo. Devolve false se já está
        /// desbloqueado ou se o XP não chega. Usado pelo desbloqueio automático
        /// ao encher a barra (e disponível para uma loja futura).
        /// </summary>
        public bool TryUnlockCombo04(int cost = 100)
        {
            if (combo04Unlocked) return true;

            int effectiveCost = cost >= 0 ? cost : combo04Cost;
            if (currentXp < effectiveCost) return false;

            SetXp(currentXp - effectiveCost);
            combo04Unlocked = true;
            OnCombo04Unlocked?.Invoke();
            Debug.Log($"[Progression] Combo 04 (K_Combo04) desbloqueado por {effectiveCost} XP.", this);
            return true;
        }

        /// <summary>Define o XP (clamp 0..max), notifica a HUD e compra o Combo04 automaticamente ao atingir o custo.</summary>
        public void SetXp(float value)
        {
            float clamped = Mathf.Clamp(value, 0f, maxXp);
            if (Mathf.Approximately(clamped, currentXp)) return;

            currentXp = clamped;
            OnXpChanged?.Invoke(currentXp, maxXp);

            if (!combo04Unlocked && combo04Cost > 0 && currentXp >= combo04Cost)
                TryUnlockCombo04(combo04Cost);
        }
    }
}
