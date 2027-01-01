using UnityEngine;

namespace MolimoByLulucaGameDev
{
    [DisallowMultipleComponent]
    public class UIKitPlayerStatsBridge : MonoBehaviour
    {
        [SerializeField] private UIKitHudController hud;
        [SerializeField] private PlayerHealth health;
        [SerializeField] private PlayerProgression progression;
        [SerializeField] private bool autoCreateProgression = true;

        private float _healthPercent;
        private float _staminaPercent;
        private float _xpPercent;

        private void OnEnable()
        {
            ResolveReferences();
            Subscribe();
        }

        private void Start()
        {
            ResolveReferences();
            Subscribe();
            ConfigureHud();
            PushAll();

            if (health == null || hud == null)
                Debug.LogWarning("[UIKitPlayerStatsBridge] PlayerHealth ou UIKitHudController não encontrado no Core.", this);
        }

        private void OnDisable()
        {
            Unsubscribe();
        }

        private void ResolveReferences()
        {
            if (hud == null)
                hud = FindAnyObjectByType<UIKitHudController>(FindObjectsInactive.Exclude);
            if (health == null)
                health = FindAnyObjectByType<PlayerHealth>(FindObjectsInactive.Exclude);

            if (health == null || progression != null)
                return;

            progression = health.GetComponentInParent<PlayerProgression>();
            if (progression == null)
                progression = health.GetComponentInChildren<PlayerProgression>();
            if (progression == null)
                progression = FindAnyObjectByType<PlayerProgression>(FindObjectsInactive.Include);
            if (progression == null && autoCreateProgression)
                progression = health.gameObject.AddComponent<PlayerProgression>();
        }

        private void Subscribe()
        {
            if (health != null)
            {
                health.OnHealthChanged -= HandleHealthChanged;
                health.OnHealthChanged += HandleHealthChanged;
                health.OnStaminaChanged -= HandleStaminaChanged;
                health.OnStaminaChanged += HandleStaminaChanged;
            }

            if (progression != null)
            {
                progression.OnXpChanged -= HandleXpChanged;
                progression.OnXpChanged += HandleXpChanged;
            }
        }

        private void Unsubscribe()
        {
            if (health != null)
            {
                health.OnHealthChanged -= HandleHealthChanged;
                health.OnStaminaChanged -= HandleStaminaChanged;
            }

            if (progression != null)
                progression.OnXpChanged -= HandleXpChanged;
        }

        private void ConfigureHud()
        {
            if (hud == null)
                return;

            hud.autoRecover = false;
            if (hud.damageButton != null) hud.damageButton.interactable = false;
            if (hud.healButton != null) hud.healButton.interactable = false;
            if (hud.staminaCostButton != null) hud.staminaCostButton.interactable = false;
            if (hud.xpGainButton != null) hud.xpGainButton.interactable = false;
            if (hud.autoRecoverToggle != null)
            {
                hud.autoRecoverToggle.SetIsOnWithoutNotify(false);
                hud.autoRecoverToggle.interactable = false;
            }
        }

        private void PushAll()
        {
            if (health != null)
            {
                _healthPercent = ToPercent(health.CurrentHealth, health.MaxHealth);
                _staminaPercent = ToPercent(health.CurrentStamina, health.MaxStamina);
            }

            if (progression != null)
                _xpPercent = ToPercent(progression.CurrentXp, progression.MaxXp);

            PushSession();
        }

        private void HandleHealthChanged(float current, float max)
        {
            _healthPercent = ToPercent(current, max);
            PushSession();
        }

        private void HandleStaminaChanged(float current, float max)
        {
            _staminaPercent = ToPercent(current, max);
            PushSession();
        }

        private void HandleXpChanged(float current, float max)
        {
            _xpPercent = ToPercent(current, max);
            PushSession();
        }

        private void PushSession()
        {
            if (UIKitSession.Instance != null)
            {
                UIKitSession.Instance.SetPlayerStats(_healthPercent, _staminaPercent, _xpPercent);
                return;
            }

            if (hud != null)
            {
                hud.targetHp = _healthPercent;
                hud.targetStamina = _staminaPercent;
                hud.targetXp = _xpPercent;
            }
        }

        private static float ToPercent(float current, float max)
        {
            return max > 0f ? Mathf.Clamp01(current / max) * 100f : 0f;
        }
    }
}
