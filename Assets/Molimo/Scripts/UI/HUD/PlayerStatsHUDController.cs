using UnityEngine;
using UnityEngine.UI;

namespace MolimoByLulucaGameDev
{

    public class PlayerStatsHUDController : MonoBehaviour
    {

        [Header("reference of the player")]
        [Tooltip("leave empty is localizar the Health of the object with the tag Player.")]
        [SerializeField] private PlayerHealth health;

        [Header("reference of the progression (XP)")]
        [Tooltip("Progressão do Player (XP / desbloqueio do Combo04). Resolve-se automaticamente se ficar vazio.")]
        [SerializeField] private PlayerProgression progression;

        [Header("reference of Molimo")]
        [Tooltip("leave empty is localizar the MolimoHealthContainer in the scene.")]
        [SerializeField] private MolimoHealthContainer healthContainer;

        [Header("Barras")]
        [SerializeField] private Image healthFillImage;
        [SerializeField] private Image staminaFillImage;

        [Tooltip("Barra de XP (Filled). Alimenta pela PlayerProgression.OnXpChanged.")]
        [SerializeField] private Image xpFillImage;

        [Tooltip("Nome do objeto da barra de XP — usado no auto-vínculo se o campo acima estiver vazio.")]
        [SerializeField] private string xpFillObjectName = "XP_Fill";

        [Header("Barras of energy")]
        [Tooltip("the Image (Filled) by layer of the Heal, by order of the layers (1.ª, 2.ª, 3.ª).")]
        [SerializeField] private Image[] healLayerFillImages;

        [Tooltip("bar of the Container of Molimo (Filled).")]
        [SerializeField] private Image containerFillImage;

        [Header("animation of the Barras")]
        [Tooltip("speed of fill/esvaziamento (0–1 per second). Ex: 2 = 50% per second.")]
        [SerializeField, Min(0f)] private float barChangeSpeed = 2f;

        [Tooltip("if checked, the drain (loss) is instant — only the regeneration is suave.")]
        [SerializeField] private bool instantDrain = true;

        [Header("alerts of health")]
        [Tooltip("Activa the logs of alerta in the console when the health baixa.")]
        [SerializeField] private bool enableHealthAlerts = true;

        [SerializeField] private float alertThreshold = 30f;
        [SerializeField] private float criticalThreshold = 25f;
        [SerializeField] private float severThreshold = 10f;
        [SerializeField] private float terminalThreshold = 5f;

        private enum HealthAlertLevel { None, Alert, Critical, Severe, Terminal, Dead }
        private HealthAlertLevel currentAlertLevel = HealthAlertLevel.None;

        private float targetHealth = 1f;
        private float targetStamina = 1f;
        private float targetXp = 0f;
        private float[] targetHealLayers;
        private float targetContainer;

        private void Awake()
        {
            if (health == null) health = FindPlayerHealth();
            if (health == null)
            {
                enabled = false;
                return;
            }

            if (healthContainer == null)
                healthContainer = FindAnyObjectByType<MolimoHealthContainer>();

            // Auto-vínculo da barra de XP: se o campo não foi arrastado no Inspector,
            // procura o objeto 'XP_Fill' sob o mesmo canvas — a barra nunca fica "morta".
            if (xpFillImage == null)
                xpFillImage = FindXpFillImage();

            if (progression == null)
            {
                progression = health.GetComponentInParent<PlayerProgression>();
                if (progression == null) progression = FindFirstObjectByType<PlayerProgression>(FindObjectsInactive.Include);
            }

            // Auto-bootstrap: se NINGUÉM adicionou o PlayerProgression em cena, criámos
            // nós próprios no root do Player — o XP (e a barra) funcionam sem vínculo manual.
            if (progression == null)
            {
                progression = health.gameObject.AddComponent<PlayerProgression>();
                Debug.Log("[HUD] PlayerProgression não existia em cena — auto-criado no Player.", progression);
            }

            targetHealLayers = new float[healLayerFillImages != null ? healLayerFillImages.Length : 0];

            health.OnHealthChanged += HandleHealthChanged;
            health.OnStaminaChanged += HandleStaminaChanged;
            health.OnHealReserveChanged += HandleHealReserveChanged;

            if (progression != null)
            {
                progression.OnXpChanged += HandleXpChanged;

                // Sincroniza JÁ com o estado inicial (currentXp=0) — a barra começa
                // vazia mesmo que o OnEnable da Progression tenha corrido antes
                // desta subscrição (ordem de Awake não é garantida).
                HandleXpChanged(progression.CurrentXp, progression.MaxXp);
                if (xpFillImage != null) xpFillImage.fillAmount = targetXp;
            }
        }

        private void OnDestroy()
        {
            if (health != null)
            {
                health.OnHealthChanged -= HandleHealthChanged;
                health.OnStaminaChanged -= HandleStaminaChanged;
                health.OnHealReserveChanged -= HandleHealReserveChanged;
            }

            if (progression != null)
                progression.OnXpChanged -= HandleXpChanged;
        }

        private void Start() => SnapBars();

        private void Update()
        {
            if (healthFillImage != null)
                healthFillImage.fillAmount = Smooth(healthFillImage.fillAmount, targetHealth);

            if (staminaFillImage != null)
                staminaFillImage.fillAmount = Smooth(staminaFillImage.fillAmount, targetStamina);

            if (xpFillImage != null)
                xpFillImage.fillAmount = Smooth(xpFillImage.fillAmount, targetXp);

            if (healLayerFillImages != null)
            {
                for (int i = 0; i < healLayerFillImages.Length; i++)
                {
                    Image img = healLayerFillImages[i];
                    if (img == null) continue;
                    img.fillAmount = targetHealLayers[i];
                }
            }

            if (containerFillImage != null && healthContainer != null)
            {
                targetContainer = ContainerNormalized();
                containerFillImage.fillAmount = Smooth(containerFillImage.fillAmount, targetContainer);
            }
        }

        private void HandleHealthChanged(float current, float max)
        {
            targetHealth = max > 0f ? Mathf.Clamp01(current / max) : 0f;

            if (enableHealthAlerts)
                EvaluateHealthAlert(current);
        }

        private void HandleStaminaChanged(float current, float max)
            => targetStamina = max > 0f ? Mathf.Clamp01(current / max) : 0f;

        private void HandleXpChanged(float current, float max)
            => targetXp = max > 0f ? Mathf.Clamp01(current / max) : 0f;

        /// <summary>Procura a barra de XP por nome (filho direto do canvas; fallback: descendentes).</summary>
        private Image FindXpFillImage()
        {
            if (string.IsNullOrEmpty(xpFillObjectName)) return null;

            Transform rootT = transform.root;
            Transform t = rootT.Find(xpFillObjectName);

            if (t == null)
            {
                foreach (Transform child in rootT.GetComponentsInChildren<Transform>(true))
                {
                    if (child.name == xpFillObjectName) { t = child; break; }
                }
            }

            Image img = t != null ? t.GetComponent<Image>() : null;
            if (img != null)
                Debug.Log($"[HUD] Barra de XP auto-vinculada ao objeto '{xpFillObjectName}'.", img);
            return img;
        }

        private void HandleHealReserveChanged(float current, float max)
            => RefreshHealLayerTargets();

        private void RefreshHealLayerTargets()
        {
            if (health == null || targetHealLayers == null) return;

            int fullLayerCount = Mathf.Min(health.FullHealLayers, targetHealLayers.Length);
            for (int i = 0; i < targetHealLayers.Length; i++)
            {

                targetHealLayers[i] = i < fullLayerCount ? 1f : 0f;
            }
        }

        private float ContainerNormalized()
        {
            if (healthContainer == null || healthContainer.MaxHP <= 0) return 0f;
            return Mathf.Clamp01(healthContainer.ExactEnergy / healthContainer.MaxHP);
        }

        private void EvaluateHealthAlert(float current)
        {
            HealthAlertLevel newLevel;

            if (current <= 0f)
                newLevel = HealthAlertLevel.Dead;
            else if (current <= terminalThreshold)
                newLevel = HealthAlertLevel.Terminal;
            else if (current <= severThreshold)
                newLevel = HealthAlertLevel.Severe;
            else if (current <= criticalThreshold)
                newLevel = HealthAlertLevel.Critical;
            else if (current <= alertThreshold)
                newLevel = HealthAlertLevel.Alert;
            else
                newLevel = HealthAlertLevel.None;

            if (newLevel == HealthAlertLevel.None)
            {
                currentAlertLevel = HealthAlertLevel.None;
                return;
            }

            if (newLevel <= currentAlertLevel) return;

            for (HealthAlertLevel level = currentAlertLevel + 1; level <= newLevel; level++)
                FireAlert(level, current);

            currentAlertLevel = newLevel;
        }

        private void FireAlert(HealthAlertLevel level, float current)
        {
            switch (level)
            {
                case HealthAlertLevel.Alert:
                    break;

                case HealthAlertLevel.Critical:
                    break;

                case HealthAlertLevel.Severe:
                    break;

                case HealthAlertLevel.Terminal:
                    break;

                case HealthAlertLevel.Dead:
                    break;
            }
        }

        private float Smooth(float current, float target)
        {
            if (instantDrain && target < current) return target;
            return Mathf.MoveTowards(current, target, barChangeSpeed * Time.deltaTime);
        }

        private static PlayerHealth FindPlayerHealth()
        {
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player != null)
            {
                PlayerHealth h = player.GetComponentInParent<PlayerHealth>();
                if (h == null) h = player.GetComponentInChildren<PlayerHealth>();
                if (h != null) return h;
            }

            return FindAnyObjectByType<PlayerHealth>();
        }

        public void SnapBars()
        {
            // XP é independente do health: snap SEMPRE (mesmo sem health ligado),
            // senão a barra ficava com o fillAmount residual (1) da cena.
            targetXp = progression != null && progression.MaxXp > 0f
                ? Mathf.Clamp01(progression.CurrentXp / progression.MaxXp)
                : 0f;
            if (xpFillImage != null) xpFillImage.fillAmount = targetXp;

            if (health == null) return;

            targetHealth = health.MaxHealth > 0f ? Mathf.Clamp01(health.CurrentHealth / health.MaxHealth) : 0f;
            targetStamina = health.MaxStamina > 0f ? Mathf.Clamp01(health.CurrentStamina / health.MaxStamina) : 0f;
            RefreshHealLayerTargets();
            targetContainer = ContainerNormalized();

            if (healthFillImage != null) healthFillImage.fillAmount = targetHealth;
            if (staminaFillImage != null) staminaFillImage.fillAmount = targetStamina;

            if (healLayerFillImages != null && targetHealLayers != null)
            {
                for (int i = 0; i < healLayerFillImages.Length; i++)
                {
                    if (healLayerFillImages[i] != null)
                        healLayerFillImages[i].fillAmount = targetHealLayers[i];
                }
            }

            if (containerFillImage != null) containerFillImage.fillAmount = targetContainer;
        }
    }
}
