using UnityEngine;

namespace MolimoByLulucaGameDev
{
    public class MolimoHudBridge : MonoBehaviour
    {
        [SerializeField] private MolimoHudController hud;
        [SerializeField] private PlayerHealth playerHealth;

        private void Awake()
        {
            if (hud == null) hud = FindAnyObjectByType<MolimoHudController>();
            if (playerHealth == null)
            {
                GameObject player = GameObject.FindGameObjectWithTag("Player");
                if (player != null) playerHealth = player.GetComponent<PlayerHealth>();
            }
        }

        private void OnEnable()
        {
            if (playerHealth == null) return;

            playerHealth.OnHealthChanged += HandleHealthChanged;
            playerHealth.OnStaminaChanged += HandleStaminaChanged;
            playerHealth.OnDeath += HandleDeath;

            HandleHealthChanged(playerHealth.CurrentHealth, playerHealth.MaxHealth);
            HandleStaminaChanged(playerHealth.CurrentStamina, playerHealth.MaxStamina);
        }

        private void OnDisable()
        {
            if (playerHealth == null) return;

            playerHealth.OnHealthChanged -= HandleHealthChanged;
            playerHealth.OnStaminaChanged -= HandleStaminaChanged;
            playerHealth.OnDeath -= HandleDeath;
        }

        private void HandleHealthChanged(float current, float max)
        {
            if (hud == null) return;
            hud.SetVitality(Mathf.RoundToInt(current), Mathf.RoundToInt(max));
        }

        private void HandleStaminaChanged(float current, float max)
        {
            if (hud == null) return;
            hud.SetStamina(Mathf.RoundToInt(current), Mathf.RoundToInt(max));
        }

        private void HandleDeath()
        {
            HandleHealthChanged(0f, playerHealth.MaxHealth);
        }
    }
}
